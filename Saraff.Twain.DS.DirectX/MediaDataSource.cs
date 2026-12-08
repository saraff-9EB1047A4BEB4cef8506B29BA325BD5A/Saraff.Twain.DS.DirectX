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
using System.Threading;
using Saraff.Twain.DS.BitmapSource;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.DirectX.ComponentModel;
using Saraff.Twain.DS.DirectX.Core;
using Saraff.Twain.DS.DirectX.FileSystem;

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
    [SupportedDataCodes(TwDAT.FileSystem)]
    public sealed class MediaDataSource:BitmapDataSource {
        private readonly float _resolution=96f;
        private UI.DataSourceForm _form;
        private System.Windows.Forms.FormClosedEventHandler _formClosedHandler;
        private bool _capturePaused;
        private bool _xferPending;
        private System.Threading.Timer _autoCaptureTimer;
        private SynchronizationContext _syncContext;
        private int _diagnosticFrameCount;
        private int _diagnosticXferCount;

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
                this._syncContext=SynchronizationContext.Current;
                base.OnEnableDS(showUI, modalUI, hwnd);
                this.VideoDevices.SnapshotFrame+=this._FrameHandler;
                this.Log?.Write(
                    $"Enable; showUI={showUI}; video={!(this.VideoDevices.UseSnapshot)}; devices={this.VideoDevices.GetHashCode():X}; provide={this.VideoDevices.Current?.ProvideSnapshots}",
                    Extensions.LogLevel.Info);

                if(showUI) {
                    this._form=this.Factory.CreateInstance<UI.DataSourceForm>();
                    this._formClosedHandler=(sender, e) => this.OnCloseDSReq();
                    this._form.FormClosed+=this._formClosedHandler;
                    this._form.DoneCallback+=(sender, e) => this.OnXferReady();
                    this._form.Show();
                } else {
                    this.VideoDevices.Current?.Start();
                    this._ScheduleAutoCapture();
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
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
                this._syncContext=null;

                var _device=this.VideoDevices?.Current;
                if(_device?.IsRunning ?? false) {
                    _device.SignalToStop();
                    _device.WaitForStop();
                }

                this._autoCaptureTimer?.Dispose();
                this._autoCaptureTimer=null;
                this.ResetTransferState();
                this.AcquiredImages?.ClearAll();
                this.FileSystem?.Reset();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }

            base.OnDisableDS(hwnd);
        }

        protected override TwRC OnProcessRequest(TwDG dg, TwDAT dat, TwMSG msg, IntPtr data) {
            if(dg==TwDG.Control && dat==TwDAT.FileSystem) {
                try {
                    var _fileSystem=Marshal.PtrToStructure<TwFileSystem>(data);
                    var _rc=this.FileSystem.Process(msg, _fileSystem, this.State);
                    Marshal.StructureToPtr(_fileSystem, data, false);
                    return _rc;
                } catch(DataSourceException) {
                    throw;
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                    throw new DataSourceException(TwRC.Failure, TwCC.OperationError);
                }
            }

            return base.OnProcessRequest(dg, dat, msg, data);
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
                // A negative XferCount means continuous transfer. Preview mode is
                // always continuous and queues at most one frame.
                var _preview=!(this.VideoDevices?.UseSnapshot ?? true);
                if(this._diagnosticXferCount++<5) {
                    this.Log?.Write(
                        $"XferReady; video={_preview}; xferCount={_xferCount}; available={_available}; paused={this._capturePaused}",
                        Extensions.LogLevel.Info);
                }
                this._capturePaused=_xferCount>=0 && !_preview;

                if(_xferCount<0 || _preview) {
                    this.XferEnvironment.PendingXfersIndeterminate=false;
                    this.XferEnvironment.PendingXfers=(ushort)Math.Min(Math.Max(_available,1), ushort.MaxValue);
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
                this._autoCaptureTimer?.Dispose();
                this._autoCaptureTimer=null;
                this.ResetTransferState();
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
            base.OnEndXfer();
        }

        protected override void OnResetXfer() {
            try {
                this._autoCaptureTimer?.Dispose();
                this._autoCaptureTimer=null;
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

        private void _ScheduleAutoCapture() {
            if(!(this.VideoDevices?.UseSnapshot ?? true)) {
                return;
            }

            var _dev=this.VideoDevices?.Current;
            if(_dev==null) {
                return;
            }
            var _target=this.Expr;
            if(_target<=0) {
                return;
            }
            this._autoCaptureTimer?.Dispose();
            System.Threading.Timer _timer=null;
            _timer=new System.Threading.Timer(_ => {
                try {
                    if((this.AcquiredImages?.AvailableCount ?? 0)>=_target) {
                        _timer?.Dispose();
                        return;
                    }
                    if(!_dev.IsRunning) {
                        return;
                    }
                    this.VideoDevices.SimulateTrigger();
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                }
            }, null, 1000, 1000);
            this._autoCaptureTimer=_timer;
        }

        private void _FrameHandler(object sender, Saraff.Twain.DS.DirectShow.VideoFrameEventArgs e) {
            if(this._capturePaused) {
                return;
            }

            var _preview=!(this.VideoDevices?.UseSnapshot ?? true);
            var _available=this.AcquiredImages?.AvailableCount ?? 0;
            var _accept=PreviewFramePolicy.AcceptPreviewFrame(_preview, this._xferPending, _available);
            if(this._diagnosticFrameCount++<5) {
                this.Log?.Write(
                    $"FrameHandler; video={_preview}; paused={this._capturePaused}; pending={this._xferPending}; available={_available}; accept={_accept}",
                    Extensions.LogLevel.Info);
            }
            if(!_accept) {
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

                this._PostToContext(this.MaybeStartXfer);
            } catch(Exception ex) {
                this.Log?.Write(ex);
            } finally {
                _image?.Dispose();
            }
        }

        private void _PostToContext(Action action) {
            var _context=this._syncContext;
            if(_context!=null && SynchronizationContext.Current!=_context) {
                try {
                    _context.Post(_ => action(), null);
                    return;
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                }
            }
            action();
        }

        private void MaybeStartXfer() {
            if(this._xferPending || this.AcquiredImages==null) {
                return;
            }

            var _immediately=this.PersistentService?.IsTransferImmediately ?? false;
            if(this._form!=null) {
                // In UI mode the transfer starts immediately only when the option is enabled;
                // otherwise it starts from the Done button.
                if(_immediately && this.AcquiredImages.AvailableCount>0) {
                    this.OnXferReady();
                }
                return;
            }

            if(_immediately) {
                if(this.AcquiredImages.AvailableCount>0) {
                    this.OnXferReady();
                }
                return;
            }

            var _target=this.Expr;
            if(_target<=0) {
                return;
            }
            if(this.AcquiredImages.AvailableCount>=_target) {
                this.OnXferReady();
            }
        }

        private int Expr {
            get {
                var _preview=!(this.VideoDevices?.UseSnapshot ?? true);
                if(_preview) {
                    return PreviewFramePolicy.GetTarget(-1, false, true);
                }

                var _xferCount=this.GetXferCount();
                if(_xferCount<0) {
                    try {
                        return PreviewFramePolicy.GetTarget(
                            _xferCount,
                            Convert.ToBoolean(this[TwCap.FeederEnabled].Value),
                            false);
                    } catch(Exception ex) {
                        this.Log?.Write(ex);
                        return PreviewFramePolicy.GetTarget(_xferCount, false, false);
                    }
                }
                return _xferCount;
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

        [IoC.ServiceRequired]
        public ICameraFileSystem FileSystem { get; set; }
    }
}
