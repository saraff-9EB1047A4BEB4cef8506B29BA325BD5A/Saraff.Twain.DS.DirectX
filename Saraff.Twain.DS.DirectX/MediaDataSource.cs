/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using Saraff.Twain.DS.BitmapSource;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.DirectX.ComponentModel;

namespace Saraff.Twain.DS.DirectX {

    [SupportedGroups(TwDG.DS2|TwDG.Image, "2.4.0.0")]
    [Guid("E44C2DC8-363D-4DCB-8EF1-0FFD72B54673")]
    [DeviceProperties(1280f, 1024f, 96f, 96f)]
    [PlanarChunky(TwPC.Chunky, DefaultValue=TwPC.Chunky)]
    [PixelFlavor(TwPF.Chocolate)]
    [PixelType(TwPixelType.RGB, DefaultValue=TwPixelType.RGB)]
    [XferMech(File=true), MemXferBufferSize(64*1024U)]
    [ImageFileFormat(TwFF.Bmp, TwFF.Tiff, TwFF.Jfif)]
    [Capability(typeof(Capabilities.BitDepthDataSourceCapability))]
    [Capability(typeof(Capabilities.XResolutionDataSourceCapability))]
    [Capability(typeof(Capabilities.YResolutionDataSourceCapability))]
    [Capability(typeof(Capabilities.DeviceOnlineDataSourceCapability))]
    [Capability(typeof(Capabilities.VideoDevicesDataSourceCapability))]
    [Capability(typeof(Capabilities.FrameWidthDataSourceCapability))]
    [Capability(typeof(Capabilities.FrameHeightDataSourceCapability))]
    [Capability(typeof(Capabilities.FrameBppDataSourceCapability))]
    [Capability(typeof(Capabilities.IsRunningDataSourceCapability))]
    [Capability(typeof(Capabilities.CustomInterfaceGuidDataSourceCapability))]
    public sealed class MediaDataSource:BitmapDataSource {
        private readonly float _resolution=96f;
        private UI.DataSourceForm _form;
        private System.Windows.Forms.FormClosedEventHandler _formClosedHandler;
        private bool _capturePaused;
        private bool _xferPending;

        protected override RectangleF CurrentImageLayout {
            get {
                if(base.CurrentImageLayout==RectangleF.Empty) {
                    base.CurrentImageLayout=this.DefaultImageLayout;
                }
                return base.CurrentImageLayout;
            }
            set {
                if(value.Right>this.DefaultImageLayout.Right || value.Bottom>this.DefaultImageLayout.Bottom) {
                    throw new ArgumentException();
                }
                base.CurrentImageLayout=value;
            }
        }

        protected override RectangleF DefaultImageLayout {
            get {
                var _device=this.VideoDevices?.Current;
                var _capabilities=_device?.SnapshotCapabilities;
                var _size=(this.VideoDevices?.SnapshotResolution ?? (_capabilities!=null && _capabilities.Length>0 ? _capabilities[0] : null))?.FrameSize
                    ?? new Size(640, 480);
                return new RectangleF(PointF.Empty, new SizeF(_size.Width/this._resolution, _size.Height/this._resolution));
            }
        }

        protected override void OnEnableDS(bool showUI, bool modalUI, IntPtr hwnd) {
            try {
                this.VideoDevices.SnapshotFrame+=this._FrameHandler;

                if(showUI) {
                    this._form=this.Factory.CreateInstance<UI.DataSourceForm>();
                    this._formClosedHandler=(sender, e) => this.OnCloseDSReq();
                    this._form.FormClosed+=this._formClosedHandler;
                    this._form.DoneCallback+=(sender, e) => this.OnXferReady();
                    this._form.Show();
                } else {
                    this.VideoDevices.Current?.Start();
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }

            base.OnEnableDS(showUI, modalUI, hwnd);
        }

        protected override void OnDisableDS(IntPtr hwnd) {
            try {
                if(this._form!=null && this._formClosedHandler!=null) {
                    this._form.FormClosed-=this._formClosedHandler;
                    this._formClosedHandler=null;
                }
                this._form?.Close();
                this._form?.Dispose();
                this._form=null;

                this.VideoDevices.SnapshotFrame-=this._FrameHandler;

                var _device=this.VideoDevices?.Current;
                if(_device?.IsRunning ?? false) {
                    _device.SignalToStop();
                    _device.WaitForStop();
                }

                this._capturePaused=false;
                this._xferPending=false;
                this.AcquiredImages?.ClearAll();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }

            base.OnDisableDS(hwnd);
        }

        protected override void OnXferReady() {
            try {
                if(this._xferPending || this.AcquiredImages==null) {
                    return;
                }

                var _xferCount=this.GetXferCount();
                var _available=this.AcquiredImages.AvailableCount;
                if(_available<=0) {
                    return;
                }

                this._xferPending=true;
                // A negative XferCount means continuous transfer: keep producing
                // frames while the client is consuming them.
                this._capturePaused=_xferCount>=0;

                if(_xferCount<0) {
                    this.XferEnvironment.PendingXfersIndeterminate=true;
                } else {
                    var _pending=_xferCount>0 ? Math.Min(_xferCount, _available) : _available;
                    if(_pending<=0) {
                        this.ResetTransferState();
                        return;
                    }
                    this.XferEnvironment.PendingXfers=(ushort)Math.Min(_pending, ushort.MaxValue);
                }

                base.OnXferReady();
            } catch(Exception ex) {
                this.Log?.Write(ex);
                this.ResetTransferState();
            }
        }

        protected override void OnEndXfer() {
            try {
                this.ResetTransferState();
                this.AcquiredImages?.ClearAll();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
            base.OnEndXfer();
        }

        protected override void OnResetXfer() {
            try {
                this.ResetTransferState();
                this.AcquiredImages?.ClearAll();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
            base.OnResetXfer();
        }

        protected override Bitmap Acquire() {
            if(this.AcquiredImages==null) {
                return null;
            }
            return this.AcquiredImages.TryTake(5000, out var _image) ? _image : null;
        }

        private void _FrameHandler(object sender, AForge.Video.NewFrameEventArgs e) {
            if(this._capturePaused) {
                return;
            }

            Bitmap _image=null;
            try {
                _image=e.Frame?.Clone() as Bitmap;
                if(_image==null) {
                    return;
                }

                var _rotateFlip=this.PersistentService?.RotateFlipType ?? RotateFlipType.RotateNoneFlipNone;
                _image.RotateFlip(_rotateFlip);
                this.AcquiredImages.Add(_image);
                _image=null;

                this.MaybeStartXfer();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            } finally {
                _image?.Dispose();
            }
        }

        private void MaybeStartXfer() {
            if(this._xferPending || this.AcquiredImages==null) {
                return;
            }

            var _xferCount=this.GetXferCount();
            if(this.PersistentService?.IsTransferImmediately ?? false) {
                if(this.AcquiredImages.AvailableCount>0) {
                    this.OnXferReady();
                }
                return;
            }

            if(_xferCount<0 || this.AcquiredImages.AvailableCount>=Math.Max(_xferCount, 1)) {
                this.OnXferReady();
            }
        }

        private int GetXferCount() {
            try {
                return Convert.ToInt32(this[TwCap.XferCount].Value, CultureInfo.InvariantCulture);
            } catch(Exception ex) {
                this.Log?.Write(ex);
                return 1;
            }
        }

        private void ResetTransferState() {
            this._xferPending=false;
            this._capturePaused=false;
        }

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }

        [IoC.ServiceRequired]
        public IVideoDevices VideoDevices { get; set; }

        [IoC.ServiceRequired]
        public IAcquiredImages AcquiredImages { get; set; }

        [IoC.ServiceRequired]
        public IPersistent PersistentService { get; set; }
    }
}
