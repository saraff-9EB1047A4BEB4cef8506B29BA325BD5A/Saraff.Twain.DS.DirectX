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
using Saraff.Twain.DS;

namespace Saraff.Twain.DS.DirectX.FileSystem {

    internal sealed class CameraFileSystem : Component, ICameraFileSystem {

        private readonly ICameraCatalog _catalog;
        private bool _atRoot;
        private bool _contextActive;
        private CameraDescriptor[] _contextOrder = new CameraDescriptor[0];
        private int _contextPosition;
        private int _contextToken;

        [IoC.ServiceRequired]
        public CameraFileSystem(ICameraCatalog catalog) {
            this._catalog=catalog ?? throw new ArgumentNullException(nameof(catalog));
            this._catalog.ApplyDefaultMode();
            this.Reset();
        }

        public void Reset() {
            this._contextActive=false;
            this._contextOrder=new CameraDescriptor[0];
            this._contextPosition=0;
            this._atRoot=this._catalog.Current==null;
        }

        public TwRC Process(TwMSG msg, TwFileSystem data, DataSourceState state) {
            if(data==null) {
                throw new ArgumentNullException(nameof(data));
            }

            switch(msg) {
                case TwMSG.ChangeDirectory:
                    if(state!=(DataSourceState)0) {
                        throw Fail(TwCC.SeqError);
                    }
                    return this.ChangeDirectory(data);
                case TwMSG.GetFirstFile:
                    EnsureNotTransferring(state);
                    return this.GetFirstFile(data);
                case TwMSG.GetNextFile:
                    EnsureNotTransferring(state);
                    return this.GetNextFile(data);
                case TwMSG.GetClose:
                    EnsureNotTransferring(state);
                    return this.GetClose(data);
                case TwMSG.GetInfo:
                    return this.GetInfo(data);
                default:
                    throw Fail(TwCC.BadProtocol);
            }
        }

        private TwRC ChangeDirectory(TwFileSystem data) {
            if(string.IsNullOrEmpty(data.InputName)) {
                throw Fail(TwCC.BadValue);
            }

            var _path=this.Resolve(data.InputName);
            if(_path=="/") {
                this._atRoot=true;
                data.OutputName="/";
                return TwRC.Success;
            }

            var _entry=this.FindEntry(_path);
            if(_entry==null) {
                throw Fail(TwCC.FileNotFound);
            }

            try {
                this._catalog.Select(_entry);
            } catch(Exception) {
                throw Fail(TwCC.OperationError);
            }

            this._atRoot=false;
            data.OutputName=_entry.Path;
            return TwRC.Success;
        }

        private TwRC GetFirstFile(TwFileSystem data) {
            if(this._contextActive) {
                throw Fail(TwCC.SeqError);
            }
            if(!this.IsAtRoot) {
                throw Fail(TwCC.FileNotFound);
            }

            var _entries=this._catalog.Entries;
            if(_entries.Count==0) {
                throw Fail(TwCC.FileNotFound);
            }

            var _current=this._catalog.Current;
            CameraDescriptor _currentCamera=null;
            if(_current!=null) {
                foreach(var _entry in _entries) {
                    if(_entry.UseSnapshot && _entry.Index==_current.Index) {
                        _currentCamera=_entry;
                        break;
                    }
                }
            }
            if(_currentCamera==null) {
                foreach(var _entry in _entries) {
                    if(_entry.UseSnapshot) {
                        _currentCamera=_entry;
                        break;
                    }
                }
            }

            var _order=new List<CameraDescriptor>(_entries.Count);
            if(_currentCamera!=null) {
                _order.Add(_currentCamera);
            }
            foreach(var _entry in _entries) {
                if(_entry.UseSnapshot && !ReferenceEquals(_entry, _currentCamera)) {
                    _order.Add(_entry);
                }
            }
            foreach(var _entry in _entries) {
                if(!_entry.UseSnapshot) {
                    _order.Add(_entry);
                }
            }

            this._contextOrder=_order.ToArray();
            this._contextPosition=0;
            this._contextActive=true;
            this._contextToken++;
            if(this._contextToken==0) {
                this._contextToken=1;
            }

            data.Context=new IntPtr(this._contextToken);
            FillEntry(data, this._contextOrder[0]);
            return TwRC.Success;
        }

        private TwRC GetNextFile(TwFileSystem data) {
            this.EnsureContext(data);

            if(this._contextPosition+1>=this._contextOrder.Length) {
                throw Fail(TwCC.FileNotFound);
            }

            this._contextPosition++;
            FillEntry(data, this._contextOrder[this._contextPosition]);
            return TwRC.Success;
        }

        private TwRC GetInfo(TwFileSystem data) {
            if(string.IsNullOrEmpty(data.InputName)) {
                this.EnsureContext(data);
                FillEntry(data, this._contextOrder[this._contextPosition]);
                return TwRC.Success;
            }

            var _path=this.Resolve(data.InputName);
            if(_path=="/") {
                FillRoot(data);
                return TwRC.Success;
            }

            var _entry=this.FindEntry(_path);
            if(_entry==null) {
                throw Fail(TwCC.FileNotFound);
            }

            FillEntry(data, _entry);
            return TwRC.Success;
        }

        private TwRC GetClose(TwFileSystem data) {
            if(!this._contextActive) {
                if(data.Context==IntPtr.Zero) {
                    return TwRC.Success;
                }
                throw Fail(TwCC.BadValue);
            }
            if(data.Context!=this.Context) {
                throw Fail(TwCC.BadValue);
            }

            this._contextActive=false;
            this._contextOrder=new CameraDescriptor[0];
            this._contextPosition=0;
            data.Context=IntPtr.Zero;
            return TwRC.Success;
        }

        private IntPtr Context => new IntPtr(this._contextToken);

        private bool IsAtRoot => this._atRoot || this._catalog.Current==null;

        private string CurrentPath => this.IsAtRoot ? "/" : this._catalog.Current.Path;

        private string Resolve(string input) {
            var _input=input.Replace('\\', '/');
            string _combined;
            if(_input.StartsWith("/", StringComparison.Ordinal)) {
                _combined=_input;
            } else {
                var _base=this.CurrentPath;
                _combined=_base=="/" ? "/"+_input : _base+"/"+_input;
            }

            var _parts=_combined.Split('/');
            var _stack=new List<string>();
            foreach(var _part in _parts) {
                if(_part.Length==0 || _part==".") {
                    continue;
                }
                if(_part=="..") {
                    if(_stack.Count>0) {
                        _stack.RemoveAt(_stack.Count-1);
                    }
                    continue;
                }
                _stack.Add(_part);
            }

            return "/"+string.Join("/", _stack);
        }

        private CameraDescriptor FindEntry(string path) {
            foreach(var _entry in this._catalog.Entries) {
                if(string.Equals(_entry.Path, path, StringComparison.OrdinalIgnoreCase)) {
                    return _entry;
                }
            }
            return null;
        }

        private void EnsureContext(TwFileSystem data) {
            if(!this._contextActive) {
                throw Fail(TwCC.SeqError);
            }
            if(data.Context!=this.Context) {
                throw Fail(TwCC.BadValue);
            }
        }

        private static void EnsureNotTransferring(DataSourceState state) {
            if((state&DataSourceState.Transferring)!=0) {
                throw Fail(TwCC.SeqError);
            }
        }

        private static void FillEntry(TwFileSystem data, CameraDescriptor entry) {
            data.OutputName=entry.Path;
            data.FileType=(int)(entry.UseSnapshot ? TwFileType.Camera : TwFileType.CameraPreview);
            data.Size=0;
            data.CreateTimeDate=string.Empty;
            data.ModifiedTimeDate=string.Empty;
            data.FreeSpace=0;
            data.NewImageSize=0;
            data.NumberOfFiles=0;
            data.NumberOfSnippets=0;
            data.DeviceGroupMask=entry.GroupMask;
        }

        private static void FillRoot(TwFileSystem data) {
            data.OutputName="/";
            data.FileType=(int)TwFileType.Directory;
            data.Size=0;
            data.CreateTimeDate=string.Empty;
            data.ModifiedTimeDate=string.Empty;
            data.FreeSpace=0;
            data.NewImageSize=0;
            data.NumberOfFiles=0;
            data.NumberOfSnippets=0;
            data.DeviceGroupMask=0;
        }

        private static DataSourceException Fail(TwCC conditionCode) {
            return new DataSourceException(TwRC.Failure, conditionCode);
        }
    }
}
