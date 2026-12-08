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
 * Р­С‚РѕС‚ С„Р°Р№Р» вЂ” С‡Р°СЃС‚СЊ Saraff DirectX DS.
 *
 * Saraff DirectX DS - СЃРІРѕР±РѕРґРЅР°СЏ РїСЂРѕРіСЂР°РјРјР°: РІС‹ РјРѕР¶РµС‚Рµ РїРµСЂРµСЂР°СЃРїСЂРѕСЃС‚СЂР°РЅСЏС‚СЊ РµРµ Рё/РёР»Рё
 * РёР·РјРµРЅСЏС‚СЊ РµРµ РЅР° СѓСЃР»РѕРІРёСЏС… РЎС‚Р°РЅРґР°СЂС‚РЅРѕР№ РѕР±С‰РµСЃС‚РІРµРЅРЅРѕР№ Р»РёС†РµРЅР·РёРё GNU РІ С‚РѕРј РІРёРґРµ,
 * РІ РєР°РєРѕРј РѕРЅР° Р±С‹Р»Р° РѕРїСѓР±Р»РёРєРѕРІР°РЅР° Р¤РѕРЅРґРѕРј СЃРІРѕР±РѕРґРЅРѕРіРѕ РїСЂРѕРіСЂР°РјРјРЅРѕРіРѕ РѕР±РµСЃРїРµС‡РµРЅРёСЏ;
 * Р»РёР±Рѕ РІРµСЂСЃРёРё 3 Р»РёС†РµРЅР·РёРё, Р»РёР±Рѕ (РїРѕ РІР°С€РµРјСѓ РІС‹Р±РѕСЂСѓ) Р»СЋР±РѕР№ Р±РѕР»РµРµ РїРѕР·РґРЅРµР№
 * РІРµСЂСЃРёРё.
 *
 * Saraff DirectX DS СЂР°СЃРїСЂРѕСЃС‚СЂР°РЅСЏРµС‚СЃСЏ РІ РЅР°РґРµР¶РґРµ, С‡С‚Рѕ РѕРЅР° Р±СѓРґРµС‚ РїРѕР»РµР·РЅРѕР№,
 * РЅРѕ Р‘Р•Р—Рћ Р’РЎРЇРљРРҐ Р“РђР РђРќРўРР™; РґР°Р¶Рµ Р±РµР· РЅРµСЏРІРЅРѕР№ РіР°СЂР°РЅС‚РёРё РўРћР’РђР РќРћР“Рћ Р’РР”Рђ
 * РёР»Рё РџР РР“РћР”РќРћРЎРўР Р”Р›РЇ РћРџР Р•Р”Р•Р›Р•РќРќР«РҐ Р¦Р•Р›Р•Р™. РџРѕРґСЂРѕР±РЅРµРµ СЃРј. РІ РЎС‚Р°РЅРґР°СЂС‚РЅРѕР№
 * РѕР±С‰РµСЃС‚РІРµРЅРЅРѕР№ Р»РёС†РµРЅР·РёРё GNU.
 *
 * Р’С‹ РґРѕР»Р¶РЅС‹ Р±С‹Р»Рё РїРѕР»СѓС‡РёС‚СЊ РєРѕРїРёСЋ РЎС‚Р°РЅРґР°СЂС‚РЅРѕР№ РѕР±С‰РµСЃС‚РІРµРЅРЅРѕР№ Р»РёС†РµРЅР·РёРё GNU
 * РІРјРµСЃС‚Рµ СЃ СЌС‚РѕР№ РїСЂРѕРіСЂР°РјРјРѕР№. Р•СЃР»Рё СЌС‚Рѕ РЅРµ С‚Р°Рє, СЃРј. <https://www.gnu.org/licenses/>.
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
        private bool? _useSnapshotOverride;
        private int _diagnosticFrameCount;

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
                _val.ProvideSnapshots=this._useSnapshotOverride ?? (this.PersistentServise?.UseSnapshot ?? false);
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

        public bool UseSnapshot => this._useSnapshotOverride ?? (this.Current?.ProvideSnapshots ?? true);

        public void SetSnapshotMode(bool useSnapshot) {
            this._useSnapshotOverride=useSnapshot;
            var _device=this.Current;
            if(_device!=null) {
                _device.ProvideSnapshots=useSnapshot;
            }
            this.Log?.Write(
                $"SetSnapshotMode({useSnapshot}); devices={this.GetHashCode():X}; provide={_device?.ProvideSnapshots}",
                Extensions.LogLevel.Info);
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

        public VideoCapabilities[] ActiveCapabilities {
            get {
                var _device=this.Current;
                if(_device==null) {
                    return new VideoCapabilities[0];
                }
                return FrameSizePolicy.SelectActive(
                    this.UseSnapshot,
                    this.IsSnapshotSupported,
                    _device.SnapshotCapabilities,
                    _device.VideoCapabilities);
            }
        }

        public VideoCapabilities ActiveResolution {
            get {
                var _device=this.Current;
                if(_device==null) {
                    return null;
                }
                this._EnsureActiveResolutionRestored(_device);
                var _value=this.IsSnapshotActive
                    ? _device.SnapshotResolution
                    : _device.VideoResolution;
                return _value ?? this.ActiveCapabilities.FirstOrDefault();
            }
            set {
                var _device=this.Current;
                if(_device==null || value==null) {
                    return;
                }

                if(this.IsSnapshotActive) {
                    if(_device.SnapshotResolution==value) {
                        return;
                    }
                    _device.SnapshotResolution=value;
                    if(this.PersistentServise!=null) {
                        this.PersistentServise.SourceSnapshotResolution=value.FrameSize;
                    }
                } else {
                    if(_device.VideoResolution==value) {
                        return;
                    }
                    _device.VideoResolution=value;
                    if(this.PersistentServise!=null) {
                        this.PersistentServise.SourceVideoResolution=value.FrameSize;
                    }
                }

                this._ApplyIfRunning(_device);
            }
        }

        public void RestoreActiveResolution() {
            var _device=this.Current;
            if(_device!=null) {
                this._EnsureActiveResolutionRestored(_device);
            }
        }

        private void _EnsureActiveResolutionRestored(VideoDevice device) {
            if(this.IsSnapshotActive) {
                if(device.SnapshotResolution==null) {
                    var _size=this.PersistentServise?.SourceSnapshotResolution ?? Size.Empty;
                    if(!_size.IsEmpty) {
                        device.SnapshotResolution=FrameSizePolicy.MatchSize(device.SnapshotCapabilities, _size);
                    }
                }
            } else if(device.VideoResolution==null) {
                var _size=this.PersistentServise?.SourceVideoResolution ?? Size.Empty;
                if(!_size.IsEmpty) {
                    device.VideoResolution=FrameSizePolicy.MatchSize(device.VideoCapabilities, _size);
                }
            }
        }

        public event EventHandler<VideoFrameEventArgs> NewFrame;

        public event EventHandler<VideoFrameEventArgs> SnapshotFrame;

        #endregion

        private bool IsSnapshotSupported =>
            (this.Current?.ProvideSnapshots ?? false) &&
            (this.Current?.SnapshotCapabilities?.Length ?? 0)>0;

        private bool IsSnapshotActive =>
            FrameSizePolicy.IsSnapshotActive(this.UseSnapshot, this.IsSnapshotSupported);

        private void _ApplyIfRunning(VideoDevice device) {
            if(!(device?.IsRunning ?? false)) {
                return;
            }
            device.SignalToStop();
            device.WaitForStop();
            device.Start();
        }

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
            if(this._diagnosticFrameCount++<5) {
                this.Log?.Write(
                    $"NewFrame; devices={this.GetHashCode():X}; provide={this.Current?.ProvideSnapshots}; forward={PreviewFramePolicy.ForwardToSnapshot(this._newFrameRequired, this.Current?.ProvideSnapshots ?? true)}",
                    Extensions.LogLevel.Info);
            }
            if(PreviewFramePolicy.ForwardToSnapshot(this._newFrameRequired, this.Current?.ProvideSnapshots ?? true)) {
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

