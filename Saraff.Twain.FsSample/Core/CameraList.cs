/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Collections.Generic;
using Saraff.Twain;

namespace Saraff.Twain.FsSample.Core {

    internal sealed class CameraList {

        private readonly ICameraFileSystem _fileSystem;
        private IReadOnlyList<CameraItem> _cameras = Array.Empty<CameraItem>();
        private IReadOnlyList<CameraDevice> _devices = Array.Empty<CameraDevice>();
        private readonly Dictionary<CameraItem, CameraItem> _previews = new Dictionary<CameraItem, CameraItem>();

        public CameraList(ICameraFileSystem fileSystem) {
            this._fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));
        }

        public bool SupportsFileSystem { get; private set; }

        public IReadOnlyList<CameraItem> Cameras => this._cameras;

        public IReadOnlyList<CameraDevice> Devices => this._devices;

        public CameraItem Current { get; private set; }

        public bool UseSnapshot { get; private set; } = true;

        public CameraItem CurrentPreview {
            get {
                return this.Current != null && this._previews.TryGetValue(this.Current, out var _preview)
                    ? _preview
                    : null;
            }
        }

        public void Refresh() {
            var _currentPath = this.Current == null
                ? null
                : (this.UseSnapshot ? this.Current.Path : (this.CurrentPreview?.Path ?? this.Current.Path));
            this._cameras = Array.Empty<CameraItem>();
            this._devices = Array.Empty<CameraDevice>();
            this._previews.Clear();
            this.Current = null;

            var _directoryChanged = false;
            if(!this._fileSystem.IsSupported) {
                try {
                    this._fileSystem.ChangeDirectory("/");
                    _directoryChanged = true;
                    this.SupportsFileSystem = true;
                } catch(CameraFileSystemException _ex) when(_ex.ConditionCode == TwCC.BadProtocol) {
                    this.SupportsFileSystem = false;
                    return;
                }
            } else {
                this.SupportsFileSystem = true;
            }

            if(!_directoryChanged) {
                try {
                    this._fileSystem.ChangeDirectory("/");
                } catch(CameraFileSystemException _ex) when(_ex.ConditionCode == TwCC.BadProtocol) {
                    this.SupportsFileSystem = false;
                    return;
                }
            }

            IReadOnlyList<CameraItem> _entries;
            try {
                _entries = this._fileSystem.GetEntries();
            } catch(CameraFileSystemException _ex) when(_ex.ConditionCode == TwCC.BadProtocol) {
                this.SupportsFileSystem = false;
                this._cameras = Array.Empty<CameraItem>();
                this._devices = Array.Empty<CameraDevice>();
                this._previews.Clear();
                return;
            }

            var _cameras = new List<CameraItem>();
            var _previews = new List<CameraItem>();
            if(_entries != null) {
                foreach(var _entry in _entries) {
                    if(_entry == null) {
                        continue;
                    }
                    if(_entry.FileType == TwainFileType.Camera) {
                        _cameras.Add(_entry);
                    } else if(_entry.FileType == TwainFileType.CameraPreview) {
                        _previews.Add(_entry);
                    }
                }
            }

            var _devices = new List<CameraDevice>(_cameras.Count);
            var _usedPreviews = new HashSet<CameraItem>();
            for(var _index=0; _index<_cameras.Count; _index++) {
                var _camera = _cameras[_index];
                var _preview = this._FindPreview(_camera, _previews, _usedPreviews, _index);
                if(_preview != null) {
                    _usedPreviews.Add(_preview);
                    this._previews[_camera] = _preview;
                }
                _devices.Add(new CameraDevice(_camera, _preview));
            }

            this._cameras = _cameras.AsReadOnly();
            this._devices = _devices.AsReadOnly();
            if(_currentPath != null) {
                this._RestoreCurrent(_currentPath);
            }
            this.SupportsFileSystem = true;
        }

        public CameraItem Select(CameraItem camera) => this.SelectMode(camera, true);

        public CameraItem SelectMode(CameraItem camera, bool useSnapshot) {
            if(camera == null) {
                throw new ArgumentNullException(nameof(camera));
            }

            CameraItem _target = camera;
            if(!useSnapshot) {
                if(!this._previews.TryGetValue(camera, out _target)) {
                    throw new InvalidOperationException("Video mode is not available for this camera.");
                }
            }

            var _path = this._fileSystem.ChangeDirectory(_target.Path);
            if(useSnapshot) {
                this.Current = this._FindCameraByPath(_path) ?? camera;
            } else {
                var _preview = this._FindPreviewByPath(_path);
                this.Current = _preview != null
                    ? (this._FindCameraByPreview(_preview) ?? camera)
                    : camera;
            }
            this.UseSnapshot = useSnapshot;
            return useSnapshot ? this.Current : (this.CurrentPreview ?? _target);
        }

        private CameraItem _FindCameraByPath(string path) {
            foreach(var _device in this._devices) {
                if(string.Equals(_device.Camera.Path, path, StringComparison.OrdinalIgnoreCase)) {
                    return _device.Camera;
                }
            }
            return null;
        }

        private CameraItem _FindPreviewByPath(string path) {
            foreach(var _device in this._devices) {
                if(_device.Preview != null
                    && string.Equals(_device.Preview.Path, path, StringComparison.OrdinalIgnoreCase)) {
                    return _device.Preview;
                }
            }
            return null;
        }

        private CameraItem _FindCameraByPreview(CameraItem preview) {
            foreach(var _device in this._devices) {
                if(ReferenceEquals(_device.Preview, preview)) {
                    return _device.Camera;
                }
            }
            return null;
        }

        private CameraItem _FindPreview(
            CameraItem camera,
            IReadOnlyList<CameraItem> previews,
            ISet<CameraItem> used,
            int index) {
            if(camera.DeviceGroupMask != 0) {
                foreach(var _preview in previews) {
                    if(!used.Contains(_preview)
                        && _preview.DeviceGroupMask == camera.DeviceGroupMask) {
                        return _preview;
                    }
                }
            }

            var _prefix=camera.Path+" Preview";
            foreach(var _preview in previews) {
                if(!used.Contains(_preview)
                    && _preview.Path.StartsWith(_prefix, StringComparison.OrdinalIgnoreCase)) {
                    return _preview;
                }
            }

            return index < previews.Count && !used.Contains(previews[index])
                ? previews[index]
                : null;
        }

        private void _RestoreCurrent(string path) {
            foreach(var _device in this._devices) {
                if(_device.Preview != null
                    && string.Equals(_device.Preview.Path, path, StringComparison.OrdinalIgnoreCase)) {
                    this.Current = _device.Camera;
                    this.UseSnapshot = false;
                    return;
                }
                if(string.Equals(_device.Camera.Path, path, StringComparison.OrdinalIgnoreCase)) {
                    this.Current = _device.Camera;
                    this.UseSnapshot = true;
                    return;
                }
            }
        }
    }
}
