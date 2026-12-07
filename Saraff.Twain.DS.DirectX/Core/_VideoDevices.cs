/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 *
 *  The Saraff DirectX DS is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 *  GNU General Public License for more details.
 *
 *  You should have received a copy of the GNU General Public License
 *  along with the Saraff DirectX DS.  If not, see <https://www.gnu.org/licenses/>.
 *
 * Этот файл — часть Saraff DirectX DS.
 *
 * Saraff DirectX DS - свободная программа: вы можете перераспространять ее и/или
 * изменять ее на условиях Стандартной общественной лицензии GNU в том виде,
 * в каком она была опубликована Фондом свободного программного обеспечения;
 * либо версии 3 лицензии, либо (по вашему выбору) любой более поздней
 * версии.
 *
 * Saraff DirectX DS распространяется в надежде, что она будет полезной,
 * но БЕЗО ВСЯКИХ ГАРАНТИЙ; даже без неявной гарантии ТОВАРНОГО ВИДА
 * или ПРИГОДНОСТИ ДЛЯ ОПРЕДЕЛЕННЫХ ЦЕЛЕЙ. Подробнее см. в Стандартной
 * общественной лицензии GNU.
 *
 * Вы должны были получить копию Стандартной общественной лицензии GNU
 * вместе с этой программой. Если это не так, см. <https://www.gnu.org/licenses/>.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Text;
using Saraff.Twain.DS.DirectShow;
using Saraff.Twain.DS.DirectX.ComponentModel;

namespace Saraff.Twain.DS.DirectX.Core {

    internal sealed class _VideoDevices : Component, IVideoDevices {
        private List<VideoDevice> _devices = null;
        private int _current = -1;
        private bool _newFrameRequired = false;

        #region IVideoDevices

        public VideoDevice Current => this.Get()?.ElementAtOrDefault(this.Position);

        public int Position {
            get { 
                return this._current;
            }
            set {
                var _prev=this.Current;
                if(_prev!=null) {
                    _prev.SnapshotFrame-=this._SnapshotFrameHandler;
                    _prev.NewFrame-=this._NewFrameHandler;
                    _prev.VideoSourceError-=this._VideoSourceErrorHandler;
                }

                this._current=value;

                var _val=this.Current;
                if(_val==null) {
                    throw new ArgumentOutOfRangeException(nameof(value));
                }
                _val.ProvideSnapshots=this.PersistentServise?.UseSnapshot ?? false;
                _val.SnapshotFrame+=this._SnapshotFrameHandler;
                _val.NewFrame+=this._NewFrameHandler;
                _val.VideoSourceError+=this._VideoSourceErrorHandler;

                if(this.PersistentServise!=null) {
                    this.PersistentServise.SourceMonikerString=_val.Source;
                }
            }
        }

        public List<VideoDevice> Get() {
            if(this._devices == null) {
                this._devices = VideoDeviceInfo.Enumerate()
                    .Select(x => new VideoDevice(x))
                    .ToList();
                if(this._devices.Count > 0) {
                    var _source = this.PersistentServise?.SourceMonikerString;
                    if(_source != null) {
                        this.Position = this._devices
                            .Select((x, i) => new { Element = x, Index = i })
                            .FirstOrDefault(x => x.Element.Source == _source)?.Index ?? 0;
                    } else {
                        this.Position = 0;
                    }
                }
            }
            return this._devices;
        }

        public void SimulateTrigger() {
            var _device=this.Current;
            if(_device==null) {
                return;
            }
            if(this.IsSnapshotSupported) {
                _device.SimulateTrigger();
            } else {
                this._newFrameRequired=true;
            }
        }

        public VideoCapabilities SnapshotResolution {
            get {
                var _device=this.Current;
                if(_device==null) {
                    return null;
                }
                return this.IsSnapshotSupported ? _device.SnapshotResolution : _device.VideoResolution;
            }
            set {
                var _device=this.Current;
                if(_device==null) {
                    return;
                }
                if(this.IsSnapshotSupported) {
                    _device.SnapshotResolution=value;
                } else {
                    _device.VideoResolution=value;
                }
            }
        }

        public VideoCapabilities[] SnapshotCapabilities {
            get {
                var _device=this.Current;
                if(_device==null) {
                    return new VideoCapabilities[0];
                }
                return this.IsSnapshotSupported ? _device.SnapshotCapabilities : _device.VideoCapabilities;
            }
        }

        public VideoCapabilities VideoResolution {
            get => this.Current?.VideoResolution;
            set {
                var _device=this.Current;
                if(_device!=null) {
                    _device.VideoResolution=value;
                }
            }
        }

        public VideoCapabilities[] VideoCapabilities => this.Current?.VideoCapabilities ?? new VideoCapabilities[0];

        public event EventHandler<VideoFrameEventArgs> NewFrame;

        public event EventHandler<VideoFrameEventArgs> SnapshotFrame;

        #endregion

        private bool IsSnapshotSupported =>
            (this.Current?.ProvideSnapshots ?? false) &&
            (this.Current?.SnapshotCapabilities?.Length ?? 0)>0;

        [IoC.ServiceRequired]
        public IPersistent PersistentServise { get; set; }

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }

        protected override void Dispose(bool disposing) {
            base.Dispose(disposing);

            if(this.Current?.IsRunning ?? false) {
                this.Current.SignalToStop();
            }
        }

        private void _NewFrameHandler(object sender, VideoFrameEventArgs e) {
            if(this._newFrameRequired) {
                try {
                    this.SnapshotFrame?.Invoke(this, e);
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                } finally {
                    this._newFrameRequired=false;
                }
            }
            try {
                this.NewFrame?.Invoke(this, e);
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _SnapshotFrameHandler(object sender, VideoFrameEventArgs e) {
            try {
                this.SnapshotFrame?.Invoke(this, e);
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
        }

        private void _VideoSourceErrorHandler(object sender, VideoSourceErrorEventArgs e) {
            this.Log?.Write(new InvalidOperationException(e.Description));
        }
    }
}
