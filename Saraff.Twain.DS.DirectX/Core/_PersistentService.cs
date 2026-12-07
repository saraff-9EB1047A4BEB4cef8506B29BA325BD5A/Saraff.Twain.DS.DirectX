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
 */
using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Xml.Linq;
using Saraff.Twain.DS.DirectX.ComponentModel;

#if NETFRAMEWORK
using Microsoft.Win32;
#endif

namespace Saraff.Twain.DS.DirectX.Core {

    internal sealed class _PersistentService : Component, IPersistent {
        private const string _legacyKeyName = "Software\\SARAFF\\E44C2DC8-363D-4DCB-8EF1-0FFD72B54673";
        private static readonly object _sync = new object();
        private readonly string _settingsPath;
        private bool _loaded;
        private bool _isTransferImmediately;
        private bool _useSnapshot=true;
        private string _sourceMonikerString;
        private Size _sourceSnapshotResolution;
        private Size _sourceVideoResolution;
        private RotateFlipType _rotateFlipType=RotateFlipType.RotateNoneFlipNone;

        public _PersistentService() {
            var _dir=Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SARAFF",
                typeof(MediaDataSource).GUID.ToString("D"));
            this._settingsPath=Path.Combine(_dir, "settings.xml");
        }

        #region IPersistent

        public bool IsTransferImmediately {
            get {
                this.EnsureLoaded();
                return this._isTransferImmediately;
            }
            set {
                this.EnsureLoaded();
                this._isTransferImmediately=value;
                this.Save();
            }
        }

        public bool UseSnapshot {
            get {
                this.EnsureLoaded();
                return this._useSnapshot;
            }
            set {
                this.EnsureLoaded();
                this._useSnapshot=value;
                this.Save();
            }
        }

        public string SourceMonikerString {
            get {
                this.EnsureLoaded();
                return this._sourceMonikerString;
            }
            set {
                this.EnsureLoaded();
                this._sourceMonikerString=value;
                this.Save();
            }
        }

        public Size SourceSnapshotResolution {
            get {
                this.EnsureLoaded();
                return this._sourceSnapshotResolution;
            }
            set {
                this.EnsureLoaded();
                this._sourceSnapshotResolution=value;
                this.Save();
            }
        }

        public Size SourceVideoResolution {
            get {
                this.EnsureLoaded();
                return this._sourceVideoResolution;
            }
            set {
                this.EnsureLoaded();
                this._sourceVideoResolution=value;
                this.Save();
            }
        }

        public RotateFlipType RotateFlipType {
            get {
                this.EnsureLoaded();
                return this._rotateFlipType;
            }
            set {
                this.EnsureLoaded();
                this._rotateFlipType=value;
                this.Save();
            }
        }

        #endregion

        [IoC.ServiceRequired]
        public Extensions.ILog Log { get; set; }

        protected override void Dispose(bool disposing) {
            if(disposing) {
                this.Save();
            }
            base.Dispose(disposing);
        }

        private void EnsureLoaded() {
            if(this._loaded) {
                return;
            }
            lock(_sync) {
                if(this._loaded) {
                    return;
                }
                try {
                    if(File.Exists(this._settingsPath)) {
                        this.Load(File.ReadAllText(this._settingsPath));
                    } else {
                        this.MigrateLegacySettings();
                    }
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                } finally {
                    this._loaded=true;
                }
            }
        }

        private void Load(string text) {
            var _root=XElement.Parse(text);
            this._isTransferImmediately=ReadBool(_root, "IsTransferImmediately");
            this._useSnapshot=ReadBool(_root, "UseSnapshot", true);
            this._sourceMonikerString=ReadString(_root, "SourceMonikerString");
            this._sourceSnapshotResolution=ReadSize(_root, "SourceSnapshotResolution");
            this._sourceVideoResolution=ReadSize(_root, "SourceVideoResolution");
            this._rotateFlipType=(RotateFlipType)ReadInt(_root, "RotateFlipType");
        }

        private void Save() {
            if(!this._loaded) {
                return;
            }
            lock(_sync) {
                try {
                    var _dir=Path.GetDirectoryName(this._settingsPath);
                    Directory.CreateDirectory(_dir);
                    var _root=new XElement(
                        "Settings",
                        new XAttribute("IsTransferImmediately", this._isTransferImmediately ? "true" : "false"),
                        new XAttribute("UseSnapshot", this._useSnapshot ? "true" : "false"),
                        new XAttribute("SourceMonikerString", this._sourceMonikerString ?? string.Empty),
                        new XAttribute("SourceSnapshotResolution", FormatSize(this._sourceSnapshotResolution)),
                        new XAttribute("SourceVideoResolution", FormatSize(this._sourceVideoResolution)),
                        new XAttribute("RotateFlipType", (int)this._rotateFlipType));
                    _root.Save(this._settingsPath);
                } catch(Exception ex) {
                    this.Log?.Write(ex);
                }
            }
        }

        private void MigrateLegacySettings() {
#if NETFRAMEWORK
            try {
                using(var _key=Registry.CurrentUser.OpenSubKey(_legacyKeyName, false)) {
                    if(_key==null) {
                        return;
                    }
                    this._isTransferImmediately=((int)_key.GetValue(nameof(IPersistent.IsTransferImmediately), 0))==1;
                    this._sourceMonikerString=_key.GetValue(nameof(IPersistent.SourceMonikerString)) as string;
                    this._rotateFlipType=(RotateFlipType)(int)_key.GetValue(nameof(IPersistent.RotateFlipType), (int)RotateFlipType.RotateNoneFlipNone);
                }
            } catch(Exception ex) {
                this.Log?.Write(ex);
            }
#endif
        }

        private static string FormatSize(Size value) => value.IsEmpty ? string.Empty : $"{value.Width}x{value.Height}";

        private static bool ReadBool(XElement root, string name, bool defaultValue=false) {
            var _attr=root.Attribute(name);
            return _attr!=null && bool.TryParse(_attr.Value, out var _value) ? _value : defaultValue;
        }

        private static int ReadInt(XElement root, string name) {
            var _attr=root.Attribute(name);
            return _attr!=null && int.TryParse(_attr.Value, out var _value) ? _value : 0;
        }

        private static string ReadString(XElement root, string name) => root.Attribute(name)?.Value;

        private static Size ReadSize(XElement root, string name) {
            var _value=ReadString(root, name);
            if(string.IsNullOrEmpty(_value)) {
                return Size.Empty;
            }
            var _parts=_value.Split('x');
            if(_parts.Length!=2 || !int.TryParse(_parts[0], out var _width) || !int.TryParse(_parts[1], out var _height)) {
                return Size.Empty;
            }
            return new Size(_width, _height);
        }
    }
}
