using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using DirectShowLib;

namespace Saraff.Twain.DS.DirectShow {

    public sealed class VideoDeviceInfo {

        public VideoDeviceInfo(string name, string monikerString) {
            this.Name=name ?? string.Empty;
            this.MonikerString=monikerString ?? string.Empty;
        }

        public string Name { get; }

        public string MonikerString { get; }

        public static IReadOnlyList<VideoDeviceInfo> Enumerate() {
            var _result=new List<VideoDeviceInfo>();
            try {
                foreach(var _device in DsDevice.GetDevicesOfCat(FilterCategory.VideoInputDevice)) {
                    try {
                        _result.Add(new VideoDeviceInfo(_device.Name, GetMonikerString(_device.Mon)));
                    } finally {
                        _device.Dispose();
                    }
                }
            } catch {
            }

            _result.Sort((x, y) => {
                var _result1=string.Compare(x.Name, y.Name, StringComparison.CurrentCulture);
                return _result1!=0 ? _result1 : string.Compare(x.MonikerString, y.MonikerString, StringComparison.Ordinal);
            });

            return _result.AsReadOnly();
        }

        internal static object CreateFilter(string monikerString) {
            if(string.IsNullOrEmpty(monikerString)) {
                throw new ArgumentException("Video source is not specified.", nameof(monikerString));
            }

            IBindCtx _bindCtx=null;
            IMoniker _moniker=null;
            try {
                var _hr=CreateBindCtx(0, out _bindCtx);
                if(_hr!=0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }

                _hr=MkParseDisplayName(_bindCtx, monikerString, out _, out _moniker);
                if(_hr!=0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }

                var _iid=typeof(IBaseFilter).GUID;
                _moniker.BindToObject(null, null, ref _iid, out var _filter);
                return _filter;
            } finally {
                ReleaseComObject(_moniker);
                ReleaseComObject(_bindCtx);
            }
        }

        private static string GetMonikerString(IMoniker moniker) {
            if(moniker==null) {
                return string.Empty;
            }
            try {
                moniker.GetDisplayName(null, null, out var _name);
                return _name ?? string.Empty;
            } catch {
                return string.Empty;
            }
        }

        private static void ReleaseComObject(object value) {
            if(value!=null && Marshal.IsComObject(value)) {
                try {
                    Marshal.ReleaseComObject(value);
                } catch {
                }
            }
        }

        [DllImport("ole32.dll")]
        private static extern int CreateBindCtx(int reserved, out IBindCtx bindCtx);

        [DllImport("ole32.dll", CharSet=CharSet.Unicode)]
        private static extern int MkParseDisplayName(IBindCtx bindCtx, string userName, out int eaten, out IMoniker moniker);
    }
}
