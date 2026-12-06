using System;
using System.Drawing;
using System.Windows.Forms;
using Saraff.Twain.DS.DirectShow;

namespace Saraff.Twain.DS.DirectX.UI {

    internal sealed class VideoPreviewControl : PictureBox {
        private readonly object _frameSync = new object();
        private VideoDevice _device;
        private RotateFlipType _rotateFlipType = RotateFlipType.RotateNoneFlipNone;
        private Bitmap _pendingFrame;
        private bool _updateScheduled;
        private bool _disposedPreview;

        public VideoPreviewControl() {
            this.DoubleBuffered=true;
            this.SizeMode=PictureBoxSizeMode.Zoom;
            this.BackColor=Color.Black;
        }

        public VideoDevice Device {
            get => this._device;
            set {
                if(this._device==value) {
                    return;
                }
                if(this._device!=null) {
                    this._device.NewFrame-=this._DeviceNewFrame;
                }
                this._device=value;
                if(this._device!=null) {
                    this._device.NewFrame+=this._DeviceNewFrame;
                }
            }
        }

        public RotateFlipType RotateFlipType {
            get => this._rotateFlipType;
            set => this._rotateFlipType=value;
        }

        public void Start() {
            this._device?.Start();
        }

        public void SignalToStop() {
            this._device?.SignalToStop();
        }

        public void WaitForStop() {
            this._device?.WaitForStop();
        }

        protected override void Dispose(bool disposing) {
            if(disposing) {
                this._disposedPreview=true;
                this.Device=null;

                Bitmap _pending;
                lock(this._frameSync) {
                    _pending=this._pendingFrame;
                    this._pendingFrame=null;
                    this._updateScheduled=false;
                }
                _pending?.Dispose();

                var _image=this.Image;
                this.Image=null;
                _image?.Dispose();
            }
            base.Dispose(disposing);
        }

        private void _DeviceNewFrame(object sender, VideoFrameEventArgs e) {
            if(this._disposedPreview || this.IsDisposed || this.Disposing || !this.IsHandleCreated) {
                return;
            }

            lock(this._frameSync) {
                if(this._pendingFrame!=null) {
                    return;
                }
            }

            Bitmap _image=null;
            try {
                _image=(Bitmap)e.Frame.Clone();
                if(this._rotateFlipType!=RotateFlipType.RotateNoneFlipNone) {
                    _image.RotateFlip(this._rotateFlipType);
                }

                bool _schedule;
                lock(this._frameSync) {
                    if(this._disposedPreview || this._pendingFrame!=null) {
                        _image.Dispose();
                        return;
                    }
                    this._pendingFrame=_image;
                    _schedule=!this._updateScheduled;
                    this._updateScheduled=true;
                }

                if(_schedule) {
                    try {
                        this.BeginInvoke(new Action(this._ApplyPendingFrame));
                    } catch {
                        this._ClearPendingFrame();
                    }
                }
                _image=null;
            } catch {
                _image?.Dispose();
            }
        }

        private void _ApplyPendingFrame() {
            Bitmap _image;
            lock(this._frameSync) {
                _image=this._pendingFrame;
                this._pendingFrame=null;
                this._updateScheduled=false;
            }

            if(_image!=null) {
                this._SetImage(_image);
            }
        }

        private void _ClearPendingFrame() {
            Bitmap _pending;
            lock(this._frameSync) {
                _pending=this._pendingFrame;
                this._pendingFrame=null;
                this._updateScheduled=false;
            }
            _pending?.Dispose();
        }

        private void _SetImage(Bitmap image) {
            if(this._disposedPreview || this.IsDisposed || this.Disposing) {
                image.Dispose();
                return;
            }

            var _old=this.Image;
            this.Image=image;
            _old?.Dispose();
            this.Invalidate();
        }
    }
}
