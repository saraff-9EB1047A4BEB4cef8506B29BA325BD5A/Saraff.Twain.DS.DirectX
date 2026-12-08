using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using DirectShowLib;

namespace Saraff.Twain.DS.DirectShow {

    public sealed class VideoDevice : IDisposable {
        private static readonly object _videoCacheSync = new object();
        private static readonly object _snapshotCacheSync = new object();
        private static readonly Dictionary<string, VideoCapabilities[]> _videoCache = new Dictionary<string, VideoCapabilities[]>();
        private static readonly Dictionary<string, VideoCapabilities[]> _snapshotCache = new Dictionary<string, VideoCapabilities[]>();

        private readonly object _sync = new object();
        private readonly object _capabilitiesLock = new object();
        private readonly ManualResetEventSlim _capabilitiesReady = new ManualResetEventSlim(false);
        private string _source;
        private int _needToSimulateTrigger;
        private bool _provideSnapshots;
        private VideoCapabilities _videoResolution;
        private VideoCapabilities _snapshotResolution;
        private VideoCapabilities[] _videoCapabilities;
        private VideoCapabilities[] _snapshotCapabilities;
        private bool _capabilitiesLoaded;
        private bool _capabilitiesProbing;
        private Thread _thread;
        private ManualResetEvent _stopEvent;
        private GraphSession _session;
        private bool _disposed;

        public VideoDevice(VideoDeviceInfo info) {
            this.Info=info ?? throw new ArgumentNullException(nameof(info));
            this._source=info.MonikerString;
        }

        public VideoDeviceInfo Info { get; }

        public string Name => this.Info.Name;

        public string Source {
            get => this._source;
            set {
                this._source=value;
                lock(this._capabilitiesLock) {
                    this._videoCapabilities=null;
                    this._snapshotCapabilities=null;
                    this._capabilitiesLoaded=false;
                    this._capabilitiesReady.Reset();
                }
            }
        }

        public bool IsRunning {
            get {
                var _thread=this._thread;
                if(_thread==null) {
                    return false;
                }
                if(_thread.IsAlive) {
                    return true;
                }
                lock(this._sync) {
                    if(this._thread==_thread) {
                        this._thread=null;
                        this._stopEvent?.Dispose();
                        this._stopEvent=null;
                    }
                }
                return false;
            }
        }

        public bool ProvideSnapshots {
            get => this._provideSnapshots;
            set => this._provideSnapshots=value;
        }

        public VideoCapabilities VideoResolution {
            get => this._videoResolution;
            set => this._videoResolution=value;
        }

        public VideoCapabilities SnapshotResolution {
            get => this._snapshotResolution;
            set => this._snapshotResolution=value;
        }

        public VideoCapabilities[] VideoCapabilities {
            get {
                this.EnsureCapabilities();
                lock(this._capabilitiesLock) {
                    return this._videoCapabilities ?? new VideoCapabilities[0];
                }
            }
        }

        public VideoCapabilities[] SnapshotCapabilities {
            get {
                this.EnsureCapabilities();
                lock(this._capabilitiesLock) {
                    return this._snapshotCapabilities ?? new VideoCapabilities[0];
                }
            }
        }

        public event EventHandler<VideoFrameEventArgs> NewFrame;

        public event EventHandler<VideoFrameEventArgs> SnapshotFrame;

        public event EventHandler<VideoSourceErrorEventArgs> VideoSourceError;

        public void Start() {
            lock(this._sync) {
                if(this.IsRunning) {
                    return;
                }
                if(string.IsNullOrEmpty(this._source)) {
                    throw new ArgumentException("Video source is not specified.", nameof(this.Source));
                }

                this._capabilitiesReady.Reset();
                this._stopEvent=new ManualResetEvent(false);
                this._thread=new Thread(this.WorkerThread) {
                    IsBackground=true,
                    Name=this._source
                };
                this._thread.SetApartmentState(ApartmentState.MTA);
                this._thread.Start();
            }
        }

        public void SignalToStop() {
            this._stopEvent?.Set();
        }

        public void WaitForStop() {
            var _thread=this._thread;
            if(_thread!=null) {
                if(!_thread.Join(5000)) {
                    this.OnError(new TimeoutException("Video device did not stop within 5 seconds."));
                    return;
                }
            }

            lock(this._sync) {
                this._thread=null;
                this._stopEvent?.Dispose();
                this._stopEvent=null;
            }
        }
        public void Stop() {
            this.SignalToStop();
            this.WaitForStop();
        }

        public void SimulateTrigger() {
            Interlocked.Exchange(ref this._needToSimulateTrigger, 1);
        }

        public void Dispose() {
            if(this._disposed) {
                return;
            }
            this._disposed=true;
            this.Stop();
        }

        private void WorkerThread() {
            GraphSession _session=null;
            try {
                try {
                    _session=new GraphSession(this, MediaSubType.RGB24);
                    _session.Build(true);
                } catch(Exception _first) {
                    _session?.Dispose();
                    _session=null;

                    try {
                        _session=new GraphSession(this, MediaSubType.MJPG);
                        _session.Build(true);
                    } catch(Exception _second) {
                        throw new AggregateException(_first, _second);
                    }
                }

                lock(this._sync) {
                    this._session=_session;
                }
                this.ApplyCapabilities(_session);

                _session.RunLoop(this._stopEvent);
            } catch(Exception ex) {
                this.OnError(ex);
            } finally {
                _session?.Dispose();
                lock(this._sync) {
                    if(this._session==_session) {
                        this._session=null;
                    }
                }
                lock(this._capabilitiesLock) {
                    if(!this._capabilitiesLoaded) {
                        this._videoCapabilities=this._videoCapabilities ?? new VideoCapabilities[0];
                        this._snapshotCapabilities=this._snapshotCapabilities ?? new VideoCapabilities[0];
                    }
                }
                this._capabilitiesReady.Set();
            }
        }

        private void EnsureCapabilities() {
            lock(this._capabilitiesLock) {
                if(this._capabilitiesLoaded) {
                    return;
                }
            }

            bool _startingOrRunning;
            lock(this._sync) {
                _startingOrRunning=this._thread!=null;
            }
            if(_startingOrRunning) {
                this._capabilitiesReady.Wait(10000);
                return;
            }

            if(this.TryGetCachedCapabilities()) {
                return;
            }

            lock(this._capabilitiesLock) {
                while(this._capabilitiesProbing) {
                    Monitor.Wait(this._capabilitiesLock);
                }
                if(this._capabilitiesLoaded) {
                    return;
                }
                this._capabilitiesProbing=true;
            }

            try {
                try {
                    using(var _session=new GraphSession(this, MediaSubType.RGB24)) {
                        _session.Build(false);
                        this.ApplyCapabilities(_session);
                    }
                } catch(Exception _first) {
                    try {
                        using(var _session=new GraphSession(this, MediaSubType.MJPG)) {
                            _session.Build(false);
                            this.ApplyCapabilities(_session);
                        }
                    } catch(Exception _second) {
                        throw new AggregateException(_first, _second);
                    }
                }
            } catch(Exception ex) {
                lock(this._capabilitiesLock) {
                    if(!this._capabilitiesLoaded) {
                        this._videoCapabilities=new VideoCapabilities[0];
                        this._snapshotCapabilities=new VideoCapabilities[0];
                    }
                }
                this.OnError(ex);
            } finally {
                lock(this._capabilitiesLock) {
                    this._capabilitiesProbing=false;
                    Monitor.PulseAll(this._capabilitiesLock);
                }
            }
        }

        private bool TryGetCachedCapabilities() {
            if(string.IsNullOrEmpty(this._source)) {
                return false;
            }

            VideoCapabilities[] _video;
            VideoCapabilities[] _snapshot;
            lock(_videoCacheSync) {
                _videoCache.TryGetValue(this._source, out _video);
            }
            lock(_snapshotCacheSync) {
                _snapshotCache.TryGetValue(this._source, out _snapshot);
            }

            if(_video==null || _snapshot==null) {
                return false;
            }

            lock(this._capabilitiesLock) {
                this._videoCapabilities=_video;
                this._snapshotCapabilities=_snapshot;
                this._capabilitiesLoaded=true;
            }
            this._capabilitiesReady.Set();
            return true;
        }

        private void CacheCapabilities(VideoCapabilities[] video, VideoCapabilities[] snapshot) {
            if(string.IsNullOrEmpty(this._source)) {
                return;
            }

            if(video!=null) {
                lock(_videoCacheSync) {
                    _videoCache[this._source]=video;
                }
            }
            if(snapshot!=null) {
                lock(_snapshotCacheSync) {
                    _snapshotCache[this._source]=snapshot;
                }
            }
        }

        private void ApplyCapabilities(GraphSession session) {
            var _video=session.VideoCaps ?? new VideoCapabilities[0];
            var _snapshot=session.SnapshotCaps ?? new VideoCapabilities[0];

            lock(this._capabilitiesLock) {
                this._videoCapabilities=_video;
                this._snapshotCapabilities=_snapshot;
                this._capabilitiesLoaded=true;
            }
            this.CacheCapabilities(_video, _snapshot);
            this._capabilitiesReady.Set();
        }

        private void OnError(Exception ex) {
            var _handler=this.VideoSourceError;
            if(_handler!=null) {
                try {
                    _handler(this, new VideoSourceErrorEventArgs(ex.ToString()));
                } catch {
                }
            }
        }

        internal bool HasNewFrameHandler => this.NewFrame!=null;

        internal bool HasSnapshotFrameHandler => this.SnapshotFrame!=null;

        internal void OnNewFrame(Bitmap frame) {
            var _handler=this.NewFrame;
            if(_handler!=null) {
                try {
                    _handler(this, new VideoFrameEventArgs(frame));
                } catch(Exception ex) {
                    this.OnError(ex);
                }
            }
        }

        internal void OnSnapshotFrame(Bitmap frame) {
            var _handler=this.SnapshotFrame;
            if(_handler!=null) {
                try {
                    _handler(this, new VideoFrameEventArgs(frame));
                } catch(Exception ex) {
                    this.OnError(ex);
                }
            }
        }

        internal static int CalculateRgbStride(int width, int bitCount) {
            if(width<=0 || bitCount<=0) {
                return 0;
            }

            var _stride=((long)width*bitCount+31)/32*4;
            return _stride>0 && _stride<=int.MaxValue ? (int)_stride : 0;
        }

        private static void ReleaseComObject(object value) {
            if(value!=null && Marshal.IsComObject(value)) {
                try {
                    Marshal.ReleaseComObject(value);
                } catch {
                }
            }
        }

        private sealed class GraphSession : IDisposable {
            private readonly VideoDevice _owner;

            private object _graphObject;
            private object _captureGraphObject;
            private object _sourceObject;
            private object _videoGrabberObject;
            private object _snapshotGrabberObject;

            private IFilterGraph2 _graph;
            private ICaptureGraphBuilder2 _captureGraph;
            private IBaseFilter _sourceBase;
            private IBaseFilter _videoGrabberBase;
            private IBaseFilter _snapshotGrabberBase;
            private ISampleGrabber _videoSampleGrabber;
            private ISampleGrabber _snapshotSampleGrabber;
            private IAMVideoControl _videoControl;
            private IPin _stillPin;
            private IMediaControl _mediaControl;
            private IMediaEventEx _mediaEvent;
            private SampleGrabberCallback _videoCallback;
            private SampleGrabberCallback _snapshotCallback;

            private Guid _videoSubType;
            private Guid _snapshotSubType=MediaSubType.RGB24;
            private bool _supportsExternalTrigger;
            private bool _supportsTrigger;
            private int _videoWidth;
            private int _videoHeight;
            private int _videoStride;
            private bool _videoTopDown;
            private int _snapshotWidth;
            private int _snapshotHeight;
            private int _snapshotStride;
            private bool _snapshotTopDown;
            private bool _disposed;

            public GraphSession(VideoDevice owner, Guid videoSubType) {
                this._owner=owner;
                this._videoSubType=videoSubType;
                this.VideoCaps=new VideoCapabilities[0];
                this.SnapshotCaps=new VideoCapabilities[0];
            }

            public VideoCapabilities[] VideoCaps { get; private set; }

            public VideoCapabilities[] SnapshotCaps { get; private set; }

            public VideoDevice Owner => this._owner;

            public bool IsSnapshotSupported { get; private set; }

            public void Build(bool runGraph) {
                this._graphObject=new FilterGraph();
                this._graph=(IFilterGraph2)this._graphObject;

                this._captureGraphObject=new CaptureGraphBuilder2();
                this._captureGraph=(ICaptureGraphBuilder2)this._captureGraphObject;
                this._captureGraph.SetFiltergraph((IGraphBuilder)this._graph);

                this._sourceObject=VideoDeviceInfo.CreateFilter(this._owner.Source);
                this._sourceBase=(IBaseFilter)this._sourceObject;

                try {
                    this._videoControl=(IAMVideoControl)this._sourceObject;
                } catch {
                    this._videoControl=null;
                }

                this.CreateGrabbers();

                var _hr=this._graph.AddFilter(this._sourceBase, "source");
                if(_hr<0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }
                _hr=this._graph.AddFilter(this._videoGrabberBase, "grabber_video");
                if(_hr<0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }
                _hr=this._graph.AddFilter(this._snapshotGrabberBase, "grabber_snapshot");
                if(_hr<0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }

                this.FindStillPin();

                this.SetMediaType(this._videoSampleGrabber, this._videoSubType);
                this.SetMediaType(this._snapshotSampleGrabber, this._snapshotSubType);

                this._videoSampleGrabber.SetBufferSamples(false);
                this._videoSampleGrabber.SetOneShot(false);
                this._videoCallback=new SampleGrabberCallback(this, false);
                this._videoSampleGrabber.SetCallback(this._videoCallback, 1);

                this._snapshotSampleGrabber.SetBufferSamples(true);
                this._snapshotSampleGrabber.SetOneShot(false);
                this._snapshotCallback=new SampleGrabberCallback(this, true);
                this._snapshotSampleGrabber.SetCallback(this._snapshotCallback, 1);

                this.ReadVideoCapabilities();
                if(this.IsSnapshotSupported) {
                    this.ReadSnapshotCapabilities();
                }

                if(runGraph) {
                    this.RenderAndRun();
                }
            }

            public void RunLoop(ManualResetEvent stopEvent) {
                if(this._mediaControl==null || stopEvent==null) {
                    return;
                }

                try {
                    while(!stopEvent.WaitOne(20)) {
                        if(Interlocked.Exchange(ref this._owner._needToSimulateTrigger, 0)!=0) {
                            this.Trigger();
                        }

                        if(this._mediaEvent!=null) {
                            var _hr=this._mediaEvent.GetEvent(out var _code, out var _param1, out var _param2, 0);
                            if(_hr>=0) {
                                this._mediaEvent.FreeEventParams(_code, _param1, _param2);
                                if(_code==EventCode.DeviceLost) {
                                    break;
                                }
                            }
                        }
                    }
                } finally {
                    try {
                        this._mediaControl.Stop();
                    } catch {
                    }
                }
            }

            public void Dispose() {
                if(this._disposed) {
                    return;
                }
                this._disposed=true;

                try {
                    this._mediaControl?.Stop();
                } catch {
                }

                ReleaseComObject(this._stillPin);
                this._stillPin=null;

                ReleaseComObject(this._snapshotGrabberObject);
                this._snapshotGrabberObject=null;
                ReleaseComObject(this._videoGrabberObject);
                this._videoGrabberObject=null;
                ReleaseComObject(this._sourceObject);
                this._sourceObject=null;
                ReleaseComObject(this._captureGraphObject);
                this._captureGraphObject=null;
                ReleaseComObject(this._graphObject);
                this._graphObject=null;

                this._graph=null;
                this._captureGraph=null;
                this._sourceBase=null;
                this._videoGrabberBase=null;
                this._snapshotGrabberBase=null;
                this._videoSampleGrabber=null;
                this._snapshotSampleGrabber=null;
                this._videoControl=null;
                this._mediaControl=null;
                this._mediaEvent=null;
                this._videoCallback=null;
                this._snapshotCallback=null;
            }

            private void FindStillPin() {
                if(this._videoControl==null) {
                    this.IsSnapshotSupported=false;
                    return;
                }

                IPin _pin=null;
                try {
                    var _hr=this._captureGraph.FindPin(
                        this._sourceObject,
                        PinDirection.Output,
                        PinCategory.Still,
                        MediaType.Video,
                        false,
                        0,
                        out _pin);
                    if(_hr<0 || _pin==null) {
                        this.IsSnapshotSupported=false;
                        return;
                    }

                    _hr=this._videoControl.GetCaps(_pin, out var _flags);
                    if(_hr<0) {
                        this.IsSnapshotSupported=false;
                        return;
                    }

                    this._supportsExternalTrigger=(_flags & VideoControlFlags.ExternalTriggerEnable)!=0;
                    this._supportsTrigger=(_flags & VideoControlFlags.Trigger)!=0;
                    this.IsSnapshotSupported=this._supportsExternalTrigger || this._supportsTrigger;

                    if(this.IsSnapshotSupported) {
                        this._stillPin=_pin;
                        _pin=null;
                    }
                } catch {
                    this.IsSnapshotSupported=false;
                } finally {
                    ReleaseComObject(_pin);
                }
            }

            private void CreateGrabbers() {
                this._videoGrabberObject=new SampleGrabber();
                this._videoSampleGrabber=(ISampleGrabber)this._videoGrabberObject;
                this._videoGrabberBase=(IBaseFilter)this._videoGrabberObject;

                this._snapshotGrabberObject=new SampleGrabber();
                this._snapshotSampleGrabber=(ISampleGrabber)this._snapshotGrabberObject;
                this._snapshotGrabberBase=(IBaseFilter)this._snapshotGrabberObject;
            }

            private void ReadVideoCapabilities() {
                object _configObject=null;
                try {
                    var _hr=this._captureGraph.FindInterface(
                        PinCategory.Capture,
                        MediaType.Video,
                        this._sourceBase,
                        typeof(IAMStreamConfig).GUID,
                        out _configObject);
                    if(_hr>=0 && _configObject!=null) {
                        var _config=(IAMStreamConfig)_configObject;
                        this.VideoCaps=Saraff.Twain.DS.DirectShow.VideoCapabilities.FromStreamConfig(_config);
                        var _resolution=this._owner.VideoResolution ?? (this.VideoCaps.Length>0 ? this.VideoCaps[0] : null);
                        if(_resolution!=null) {
                            SetResolution(_config, _resolution, this._videoSubType);
                        }
                    }
                } catch {
                } finally {
                    ReleaseComObject(_configObject);
                }
            }

            private void ReadSnapshotCapabilities() {
                object _configObject=null;
                try {
                    var _hr=this._captureGraph.FindInterface(
                        PinCategory.Still,
                        MediaType.Video,
                        this._sourceBase,
                        typeof(IAMStreamConfig).GUID,
                        out _configObject);
                    if(_hr>=0 && _configObject!=null) {
                        var _config=(IAMStreamConfig)_configObject;
                        this.SnapshotCaps=Saraff.Twain.DS.DirectShow.VideoCapabilities.FromStreamConfig(_config);
                        // Do not touch the still-pin format in video mode: it can
                        // reconfigure the shared capture format of the camera.
                        if(this._owner.ProvideSnapshots) {
                            var _resolution=this._owner.SnapshotResolution ?? (this.SnapshotCaps.Length>0 ? this.SnapshotCaps[0] : null);
                            if(_resolution!=null) {
                                SetResolution(_config, _resolution, this._snapshotSubType);
                            }
                        }
                    }
                } catch {
                } finally {
                    ReleaseComObject(_configObject);
                }

                if(this.SnapshotCaps==null) {
                    this.SnapshotCaps=new VideoCapabilities[0];
                }
            }

            private void RenderAndRun() {
                var _hr=this._captureGraph.RenderStream(
                    PinCategory.Capture,
                    MediaType.Video,
                    this._sourceBase,
                    null,
                    this._videoGrabberBase);
                if(_hr<0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }

                this.ReadConnectedVideoType();

                if(this.IsSnapshotSupported && this._owner.ProvideSnapshots) {
                    this.RenderStill();
                }

                this._mediaControl=(IMediaControl)this._graphObject;
                this._mediaEvent=(IMediaEventEx)this._graphObject;

                _hr=this._mediaControl.Run();
                if(_hr<0) {
                    Marshal.ThrowExceptionForHR(_hr);
                }

                if(this.IsSnapshotSupported && this._owner.ProvideSnapshots && this._stillPin!=null && this._videoControl!=null) {
                    _hr=this._videoControl.SetMode(this._stillPin, VideoControlFlags.ExternalTriggerEnable);
                    if(_hr<0 && !this._supportsTrigger) {
                        this._owner.OnError(new COMException("IAMVideoControl.SetMode(ExternalTriggerEnable) failed.", _hr));
                        this.IsSnapshotSupported=false;
                        this.SnapshotCaps=new VideoCapabilities[0];
                    }
                }
            }

            private void RenderStill() {
                var _hr=this._captureGraph.RenderStream(
                    PinCategory.Still,
                    MediaType.Video,
                    this._sourceBase,
                    null,
                    this._snapshotGrabberBase);
                if(_hr>=0) {
                    this.ReadConnectedSnapshotType();
                    return;
                }

                try {
                    this._snapshotSubType=MediaSubType.MJPG;
                    this.SetMediaType(this._snapshotSampleGrabber, this._snapshotSubType);
                    _hr=this._captureGraph.RenderStream(
                        PinCategory.Still,
                        MediaType.Video,
                        this._sourceBase,
                        null,
                        this._snapshotGrabberBase);
                    if(_hr>=0) {
                        this.ReadConnectedSnapshotType();
                        return;
                    }
                } catch {
                }

                this._owner.OnError(new InvalidOperationException("The still image pin could not be rendered."));
                this.IsSnapshotSupported=false;
                this.SnapshotCaps=new VideoCapabilities[0];
            }

            private void ReadConnectedVideoType() {
                var _mediaType=new AMMediaType();
                try {
                    if(this._videoSampleGrabber.GetConnectedMediaType(_mediaType)==0 &&
                       TryGetVideoInfo(_mediaType, out var _width, out var _height, out var _stride, out var _topDown, out var _subType)) {
                        this._videoWidth=_width;
                        this._videoHeight=_height;
                        this._videoStride=_stride;
                        this._videoTopDown=_topDown;
                        this._videoSubType=_subType;
                    }
                } catch {
                } finally {
                    DsUtils.FreeAMMediaType(_mediaType);
                }

                if(this._videoWidth<=0 || this._videoHeight<=0) {
                    var _capability=this._owner.VideoResolution ?? (this.VideoCaps.Length>0 ? this.VideoCaps[0] : null);
                    if(_capability!=null) {
                        this._videoWidth=_capability.FrameSize.Width;
                        this._videoHeight=_capability.FrameSize.Height;
                        this._videoStride=CalculateRgbStride(this._videoWidth, 24);
                    }
                }
            }

            private void ReadConnectedSnapshotType() {
                var _mediaType=new AMMediaType();
                try {
                    if(this._snapshotSampleGrabber.GetConnectedMediaType(_mediaType)==0 &&
                       TryGetVideoInfo(_mediaType, out var _width, out var _height, out var _stride, out var _topDown, out var _subType)) {
                        this._snapshotWidth=_width;
                        this._snapshotHeight=_height;
                        this._snapshotStride=_stride;
                        this._snapshotTopDown=_topDown;
                        this._snapshotSubType=_subType;
                    }
                } catch {
                } finally {
                    DsUtils.FreeAMMediaType(_mediaType);
                }

                if(this._snapshotWidth<=0 || this._snapshotHeight<=0) {
                    var _capability=this._owner.SnapshotResolution ?? (this.SnapshotCaps.Length>0 ? this.SnapshotCaps[0] : null);
                    if(_capability!=null) {
                        this._snapshotWidth=_capability.FrameSize.Width;
                        this._snapshotHeight=_capability.FrameSize.Height;
                        this._snapshotStride=CalculateRgbStride(this._snapshotWidth, 24);
                    }
                }
            }

            private void Trigger() {
                if(!this.IsSnapshotSupported || this._stillPin==null || this._videoControl==null) {
                    return;
                }

                var _hr=this._videoControl.SetMode(this._stillPin, VideoControlFlags.Trigger);
                if(_hr<0 && this._supportsExternalTrigger) {
                    _hr=this._videoControl.SetMode(
                        this._stillPin,
                        VideoControlFlags.Trigger | VideoControlFlags.ExternalTriggerEnable);
                }
                if(_hr<0) {
                    this._owner.OnError(new COMException("IAMVideoControl.SetMode(Trigger) failed.", _hr));
                }
            }

            internal Bitmap CreateBitmap(IntPtr buffer, int bufferLen, bool snapshot) {
                var _width=snapshot ? this._snapshotWidth : this._videoWidth;
                var _height=snapshot ? this._snapshotHeight : this._videoHeight;
                var _stride=snapshot ? this._snapshotStride : this._videoStride;
                var _topDown=snapshot ? this._snapshotTopDown : this._videoTopDown;
                var _subType=snapshot ? this._snapshotSubType : this._videoSubType;

                if(_width<=0 || _height<=0 || bufferLen<=0) {
                    return null;
                }

                if(_subType==MediaSubType.MJPG) {
                    unsafe {
                        using(var _stream=new UnmanagedMemoryStream((byte*)buffer, bufferLen)) {
                            using(var _image=(Bitmap)Image.FromStream(_stream)) {
                                return _image.Clone(new Rectangle(0, 0, _image.Width, _image.Height), PixelFormat.Format24bppRgb);
                            }
                        }
                    }
                }

                if(_stride<=0) {
                    _stride=CalculateRgbStride(_width, 24);
                }
                if(_stride<=0) {
                    return null;
                }

                var _required=(long)_stride*_height;
                if(_required>bufferLen) {
                    return null;
                }

                var _bitmapStride=CalculateRgbStride(_width, 24);
                if(_bitmapStride<=0 || (long)_bitmapStride*_height>int.MaxValue) {
                    return null;
                }

                var _copyWidth=Math.Min(_bitmapStride, _stride);
                if(_copyWidth<=0) {
                    return null;
                }

                var _bitmap=new Bitmap(_width, _height, PixelFormat.Format24bppRgb);
                var _data=_bitmap.LockBits(new Rectangle(0, 0, _width, _height), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                var _success=false;
                try {
                    var _dstSize=(long)_data.Stride*_height;
                    if(_dstSize>int.MaxValue) {
                        throw new InvalidOperationException("The frame is too large.");
                    }

                    unsafe {
                        var _src=(byte*)buffer;
                        var _dst=(byte*)_data.Scan0;
                        for(var _y=0; _y<_height; _y++) {
                            var _srcY=_topDown ? _y : (_height-1-_y);
                            var _srcOffset=(int)((long)_srcY*_stride);
                            var _dstOffset=(int)((long)_y*_data.Stride);
                            if((long)_srcOffset+_copyWidth>bufferLen || (long)_dstOffset+_copyWidth>_dstSize) {
                                throw new InvalidOperationException("The frame layout is invalid.");
                            }

                            Buffer.MemoryCopy(
                                _src+_srcOffset,
                                _dst+_dstOffset,
                                _data.Stride,
                                _copyWidth);
                        }
                    }
                    _success=true;
                } finally {
                    _bitmap.UnlockBits(_data);
                    if(!_success) {
                        _bitmap.Dispose();
                    }
                }
                return _bitmap;
            }

            internal void RaiseFrame(Bitmap bitmap, bool snapshot) {
                if(bitmap==null) {
                    return;
                }

                try {
                    var _stopEvent=this._owner._stopEvent;
                    if(_stopEvent!=null && _stopEvent.WaitOne(0)) {
                        return;
                    }

                    if(snapshot) {
                        this._owner.OnSnapshotFrame(bitmap);
                    } else {
                        this._owner.OnNewFrame(bitmap);
                    }
                } finally {
                    bitmap.Dispose();
                }
            }

            internal bool IsAlive => !this._disposed;

            internal bool HasFrameHandler(bool snapshot) {
                return snapshot ? this._owner.HasSnapshotFrameHandler : this._owner.HasNewFrameHandler;
            }

            private void SetMediaType(ISampleGrabber grabber, Guid subType) {
                var _mediaType=new AMMediaType {
                    majorType=MediaType.Video,
                    subType=subType
                };
                try {
                    grabber.SetMediaType(_mediaType);
                } finally {
                    DsUtils.FreeAMMediaType(_mediaType);
                }
            }

            private static void SetResolution(IAMStreamConfig streamConfig, VideoCapabilities resolution, Guid preferredSubType) {
                if(streamConfig==null || resolution==null) {
                    return;
                }

                if(streamConfig.GetNumberOfCapabilities(out var _count, out var _size)!=0 || _count<=0) {
                    return;
                }

                if(!Saraff.Twain.DS.DirectShow.VideoCapabilities.TryGetCapsBufferSize(_size, out var _bufferSize)) {
                    return;
                }

                var _hasPreferredSubType=preferredSubType!=Guid.Empty;
                var _capsPtr=Marshal.AllocCoTaskMem(_bufferSize);
                try {
                    var _fallbackIndex=-1;
                    for(var _index=0; _index<_count; _index++) {
                        AMMediaType _mediaType=null;
                        try {
                            if(streamConfig.GetStreamCaps(_index, out _mediaType, _capsPtr)!=0 || _mediaType==null) {
                                continue;
                            }

                            var _caps=Marshal.PtrToStructure(_capsPtr, typeof(VideoStreamConfigCaps)) as VideoStreamConfigCaps;
                            if(Saraff.Twain.DS.DirectShow.VideoCapabilities.TryParse(_mediaType, _caps, out var _frameSize, out var _bitCount, out _, out _) &&
                               _frameSize==resolution.FrameSize && _bitCount==resolution.BitCount) {
                                if(!_hasPreferredSubType || _mediaType.subType==preferredSubType) {
                                    if(streamConfig.SetFormat(_mediaType)>=0) {
                                        return;
                                    }
                                } else if(_fallbackIndex<0) {
                                    _fallbackIndex=_index;
                                }
                            }
                        } catch {
                        } finally {
                            if(_mediaType!=null) {
                                DsUtils.FreeAMMediaType(_mediaType);
                            }
                        }
                    }

                    // Prefer a media type whose subtype matches the capture graph so that
                    // RenderStream does not have to insert a converter or fail outright.
                    if(_fallbackIndex>=0) {
                        AMMediaType _fallback=null;
                        try {
                            if(streamConfig.GetStreamCaps(_fallbackIndex, out _fallback, _capsPtr)==0 && _fallback!=null) {
                                streamConfig.SetFormat(_fallback);
                            }
                        } catch {
                        } finally {
                            if(_fallback!=null) {
                                DsUtils.FreeAMMediaType(_fallback);
                            }
                        }
                    }
                } finally {
                    Marshal.FreeCoTaskMem(_capsPtr);
                }
            }

            private static bool TryGetVideoInfo(AMMediaType mediaType, out int width, out int height, out int stride, out bool topDown, out Guid subType) {
                width=0;
                height=0;
                stride=0;
                topDown=false;
                subType=mediaType?.subType ?? Guid.Empty;

                if(mediaType==null || mediaType.formatPtr==IntPtr.Zero) {
                    return false;
                }

                BitmapInfoHeader _header;
                if(mediaType.formatType==FormatType.VideoInfo) {
                    var _videoInfo=(VideoInfoHeader)Marshal.PtrToStructure(mediaType.formatPtr, typeof(VideoInfoHeader));
                    _header=_videoInfo.BmiHeader;
                } else if(mediaType.formatType==FormatType.VideoInfo2) {
                    var _videoInfo=(VideoInfoHeader2)Marshal.PtrToStructure(mediaType.formatPtr, typeof(VideoInfoHeader2));
                    _header=_videoInfo.BmiHeader;
                } else {
                    return false;
                }

                width=_header.Width;
                height=_header.Height;
                topDown=height<0;
                if(height==int.MinValue) {
                    return false;
                }
                height=Math.Abs(height);

                if(width<=0 || height<=0) {
                    return false;
                }

                if(subType!=MediaSubType.MJPG) {
                    var _bitCount=_header.BitCount;
                    stride=CalculateRgbStride(width, _bitCount>0 ? _bitCount : 24);
                    if(stride<=0) {
                        return false;
                    }
                }
                return true;
            }
        }

        [ComVisible(true)]
        private sealed class SampleGrabberCallback : ISampleGrabberCB {
            private readonly GraphSession _session;
            private readonly bool _snapshot;

            public SampleGrabberCallback(GraphSession session, bool snapshot) {
                this._session=session;
                this._snapshot=snapshot;
            }

            public int SampleCB(double sampleTime, IMediaSample sample) {
                return 0;
            }

            public int BufferCB(double sampleTime, IntPtr buffer, int bufferLen) {
                if(this._session==null || !this._session.IsAlive) {
                    return 0;
                }
                if(!this._session.HasFrameHandler(this._snapshot)) {
                    return 0;
                }

                try {
                    var _bitmap=this._session.CreateBitmap(buffer, bufferLen, this._snapshot);
                    if(_bitmap!=null) {
                        this._session.RaiseFrame(_bitmap, this._snapshot);
                    }
                } catch(Exception ex) {
                    this._session.Owner.OnError(ex);
                }
                return 0;
            }
        }
    }
}
