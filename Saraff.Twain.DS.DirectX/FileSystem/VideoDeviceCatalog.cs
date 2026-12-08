/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using Saraff.Twain.DS.DirectShow;
using Saraff.Twain.DS.DirectX.ComponentModel;

namespace Saraff.Twain.DS.DirectX.FileSystem {

    internal sealed class VideoDeviceCatalog : Component, ICameraCatalog {

        private readonly IVideoDevices _devices;

        [IoC.ServiceRequired]
        public VideoDeviceCatalog(IVideoDevices devices) {
            if(devices==null) {
                throw new ArgumentNullException(nameof(devices));
            }

            this._devices=devices;

            var _items=devices.Get() ?? new List<VideoDevice>();
            var _names=_items.Select(x => x.Name).ToList();
            var _allNames=new List<string>(_names.Count*2);
            _allNames.AddRange(_names);
            _allNames.AddRange(_names.Select(x => x+" Preview"));
            var _paths=CameraPathBuilder.BuildPaths(_allNames);

            var _entries=new List<CameraDescriptor>(_items.Count*2);
            var _cameras=new List<CameraDescriptor>(_items.Count);
            for(var _index=0; _index<_items.Count; _index++) {
                var _mask=_index<8 ? 1u << _index : 0u;
                var _camera=new CameraDescriptor(
                    _index,
                    _items[_index].Name,
                    _items[_index].Source,
                    _paths[_index],
                    _mask,
                    true);
                _entries.Add(_camera);
                _cameras.Add(_camera);
                _entries.Add(new CameraDescriptor(
                    _index,
                    _items[_index].Name+" Preview",
                    _items[_index].Source,
                    _paths[_names.Count+_index],
                    _mask,
                    false));
            }

            this.Entries=_entries.AsReadOnly();
            this.Cameras=_cameras.AsReadOnly();
        }

        public IReadOnlyList<CameraDescriptor> Entries { get; }

        public IReadOnlyList<CameraDescriptor> Cameras { get; }

        public bool UseSnapshot => this._devices.UseSnapshot;

        public int CurrentIndex {
            get => this._devices.Position;
            set => this._devices.Position=value;
        }

        public CameraDescriptor Current {
            get {
                var _index=this.CurrentIndex;
                var _useSnapshot=this.UseSnapshot;
                foreach(var _entry in this.Entries) {
                    if(_entry.Index==_index && _entry.UseSnapshot==_useSnapshot) {
                        return _entry;
                    }
                }
                foreach(var _entry in this.Cameras) {
                    if(_entry.Index==_index) {
                        return _entry;
                    }
                }
                return this.Cameras.Count>0 ? this.Cameras[0] : (this.Entries.Count>0 ? this.Entries[0] : null);
            }
        }

        public void Select(CameraDescriptor entry) {
            if(entry==null) {
                throw new ArgumentNullException(nameof(entry));
            }
            if(this._devices.Position!=entry.Index) {
                this._devices.Position=entry.Index;
            }
            this._devices.SetSnapshotMode(entry.UseSnapshot);
        }

        public void ApplyDefaultMode() {
            if(this._devices.Current!=null) {
                this._devices.SetSnapshotMode(true);
            }
        }
    }
}
