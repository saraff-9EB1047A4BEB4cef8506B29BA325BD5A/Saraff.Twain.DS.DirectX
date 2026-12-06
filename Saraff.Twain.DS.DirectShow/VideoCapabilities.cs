using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using DirectShowLib;

namespace Saraff.Twain.DS.DirectShow {

    public sealed class VideoCapabilities : IEquatable<VideoCapabilities> {

        public VideoCapabilities(Size frameSize, int bitCount, int averageFrameRate, int maximumFrameRate) {
            this.FrameSize=frameSize;
            this.BitCount=bitCount;
            this.AverageFrameRate=averageFrameRate;
            this.MaximumFrameRate=maximumFrameRate;
        }

        public Size FrameSize { get; }

        public int BitCount { get; }

        public int AverageFrameRate { get; }

        public int MaximumFrameRate { get; }

        internal static VideoCapabilities[] FromStreamConfig(IAMStreamConfig streamConfig) {
            if(streamConfig==null) {
                return new VideoCapabilities[0];
            }

            if(streamConfig.GetNumberOfCapabilities(out var _count, out var _size)!=0 || _count<=0) {
                return new VideoCapabilities[0];
            }

            if(!TryGetCapsBufferSize(_size, out var _bufferSize)) {
                return new VideoCapabilities[0];
            }

            var _capsPtr=Marshal.AllocCoTaskMem(_bufferSize);
            try {
                var _result=new Dictionary<long, VideoCapabilities>();
                for(var _index=0; _index<_count; _index++) {
                    AMMediaType _mediaType=null;
                    try {
                        if(streamConfig.GetStreamCaps(_index, out _mediaType, _capsPtr)!=0 || _mediaType==null) {
                            continue;
                        }

                        var _caps=Marshal.PtrToStructure(_capsPtr, typeof(VideoStreamConfigCaps)) as VideoStreamConfigCaps;
                        if(TryParse(_mediaType, _caps, out var _frameSize, out var _bitCount, out var _averageFrameRate, out var _maximumFrameRate)) {
                            var _key=((long)_frameSize.Width<<32) | (uint)_frameSize.Height;
                            if(!_result.TryGetValue(_key, out var _existing) || _bitCount>_existing.BitCount) {
                                _result[_key]=new VideoCapabilities(_frameSize, _bitCount, _averageFrameRate, _maximumFrameRate);
                            }
                        }
                    } catch {
                    } finally {
                        if(_mediaType!=null) {
                            DsUtils.FreeAMMediaType(_mediaType);
                        }
                    }
                }

                var _values=new VideoCapabilities[_result.Count];
                _result.Values.CopyTo(_values, 0);
                Array.Sort(_values, (x, y) => {
                    var _result1=y.FrameSize.Width.CompareTo(x.FrameSize.Width);
                    return _result1!=0 ? _result1 : y.FrameSize.Height.CompareTo(x.FrameSize.Height);
                });
                return _values;
            } finally {
                Marshal.FreeCoTaskMem(_capsPtr);
            }
        }

        internal static bool TryGetCapsBufferSize(int reportedSize, out int bufferSize) {
            var _structSize=Marshal.SizeOf(typeof(VideoStreamConfigCaps));

            if(reportedSize<0 || reportedSize>_structSize) {
                bufferSize=0;
                return false;
            }

            bufferSize=Math.Max(reportedSize, _structSize);
            return true;
        }

        internal static bool TryParse(AMMediaType mediaType, VideoStreamConfigCaps caps, out Size frameSize, out int bitCount, out int averageFrameRate, out int maximumFrameRate) {
            frameSize=Size.Empty;
            bitCount=0;
            averageFrameRate=0;
            maximumFrameRate=0;

            if(mediaType==null || mediaType.formatPtr==IntPtr.Zero) {
                return false;
            }

            long _averageTimePerFrame;
            if(mediaType.formatType==FormatType.VideoInfo) {
                var _videoInfo=(VideoInfoHeader)Marshal.PtrToStructure(mediaType.formatPtr, typeof(VideoInfoHeader));
                if(_videoInfo.BmiHeader.Height==int.MinValue) {
                    return false;
                }
                frameSize=new Size(_videoInfo.BmiHeader.Width, Math.Abs(_videoInfo.BmiHeader.Height));
                bitCount=_videoInfo.BmiHeader.BitCount;
                _averageTimePerFrame=_videoInfo.AvgTimePerFrame;
            } else if(mediaType.formatType==FormatType.VideoInfo2) {
                var _videoInfo=(VideoInfoHeader2)Marshal.PtrToStructure(mediaType.formatPtr, typeof(VideoInfoHeader2));
                if(_videoInfo.BmiHeader.Height==int.MinValue) {
                    return false;
                }
                frameSize=new Size(_videoInfo.BmiHeader.Width, Math.Abs(_videoInfo.BmiHeader.Height));
                bitCount=_videoInfo.BmiHeader.BitCount;
                _averageTimePerFrame=_videoInfo.AvgTimePerFrame;
            } else {
                return false;
            }

            if(frameSize.Width<=0 || frameSize.Height<=0 || bitCount<=12) {
                return false;
            }

            if(_averageTimePerFrame>0) {
                averageFrameRate=(int)(10000000L/_averageTimePerFrame);
            }
            if(caps!=null && caps.MinFrameInterval>0) {
                maximumFrameRate=(int)(10000000L/caps.MinFrameInterval);
            }
            return true;
        }

        public bool Equals(VideoCapabilities other) {
            return other is object && this.FrameSize==other.FrameSize && this.BitCount==other.BitCount;
        }

        public override bool Equals(object obj) {
            return this.Equals(obj as VideoCapabilities);
        }

        public override int GetHashCode() {
            return this.FrameSize.GetHashCode() ^ this.BitCount;
        }

        public override string ToString() {
            return $"{this.FrameSize.Width}x{this.FrameSize.Height}, {this.BitCount}bpp";
        }

        public static bool operator ==(VideoCapabilities left, VideoCapabilities right) {
            return object.ReferenceEquals(left, right) || (left is object && left.Equals(right));
        }

        public static bool operator !=(VideoCapabilities left, VideoCapabilities right) {
            return !(left==right);
        }
    }
}
