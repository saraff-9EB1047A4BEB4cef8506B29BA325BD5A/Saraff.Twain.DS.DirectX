/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Saraff.Twain.DS.DirectX.FileSystem {

    internal static class CameraPathBuilder {

        public static IReadOnlyList<string> BuildPaths(IReadOnlyList<string> names) {
            var _used = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var _result = new List<string>(names?.Count ?? 0);

            if(names==null) {
                return _result.AsReadOnly();
            }

            foreach(var _name in names) {
                var _baseName = Sanitize(_name);
                if(_baseName.Length>254) {
                    _baseName = _baseName.Substring(0, 254).TrimEnd();
                }
                if(_baseName.Length==0) {
                    _baseName="Camera";
                }

                var _candidate=_baseName;
                var _index=1;
                while(!_used.Add(_candidate)) {
                    _index++;
                    var _suffix=" ("+_index.ToString(CultureInfo.InvariantCulture)+")";
                    var _max=254-_suffix.Length;
                    var _trimmed=_baseName.Length>_max ? _baseName.Substring(0, Math.Max(1, _max)).TrimEnd() : _baseName;
                    if(_trimmed.Length==0) {
                        _trimmed="Camera";
                    }
                    _candidate=_trimmed+_suffix;
                }

                _result.Add("/"+_candidate);
            }

            return _result.AsReadOnly();
        }

        private static string Sanitize(string name) {
            if(string.IsNullOrEmpty(name)) {
                return "Camera";
            }

            var _builder=new StringBuilder(name.Length);
            var _space=false;
            foreach(var _ch in name) {
                if(_ch<0x20 || _ch>0x7E || _ch=='/' || _ch=='\\' || _ch==':') {
                    if(!_space) {
                        _builder.Append('_');
                        _space=true;
                    }
                    continue;
                }
                if(char.IsWhiteSpace(_ch)) {
                    if(!_space) {
                        _builder.Append(' ');
                        _space=true;
                    }
                    continue;
                }

                _builder.Append(_ch);
                _space=false;
            }

            var _result=_builder.ToString().Trim();
            var _meaningful=false;
            foreach(var _ch in _result) {
                if(_ch!='_' && _ch!=' ') {
                    _meaningful=true;
                    break;
                }
            }
            return !_meaningful || _result=="." || _result==".." ? "Camera" : _result;
        }
    }
}
