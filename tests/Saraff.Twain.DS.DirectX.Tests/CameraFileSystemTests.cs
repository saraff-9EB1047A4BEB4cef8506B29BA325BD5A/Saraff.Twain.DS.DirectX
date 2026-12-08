using System;
using System.Collections.Generic;
using System.Linq;
using Saraff.Twain.DS;
using Saraff.Twain.DS.DirectX.FileSystem;
using Xunit;

namespace Saraff.Twain.DS.DirectX.Tests {

    public sealed class CameraFileSystemTests {

        private static readonly DataSourceState State4=(DataSourceState)0;
        private static readonly DataSourceState State5=DataSourceState.Enabled;
        private static readonly DataSourceState State6=DataSourceState.Enabled|DataSourceState.Ready;
        private static readonly DataSourceState State7=DataSourceState.Enabled|DataSourceState.Ready|DataSourceState.Transferring;

        [Fact]
        public void RootEnumeratesEveryCameraAndCurrentCameraIsFirst() {
            var _catalog=new FakeCatalog("Camera A", "Camera B", "Camera C") {
                CurrentIndex=1,
            };
            var _fs=new CameraFileSystem(_catalog);

            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);

            var _first=Fs();
            AssertSuccess(_fs, TwMSG.GetFirstFile, _first, State4);
            Assert.Equal("/Camera B", _first.OutputName);
            Assert.Equal(0, _first.FileType);
            Assert.Equal(2u, _first.DeviceGroupMask);
            Assert.NotEqual(IntPtr.Zero, _first.Context);
            Assert.Equal(0u, _first.Size);
            Assert.Equal(0u, _first.NumberOfFiles);

            var _second=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetNextFile, _second, State4);
            Assert.Equal("/Camera A", _second.OutputName);
            Assert.Equal(1u, _second.DeviceGroupMask);
            Assert.Equal(0, _second.FileType);

            var _third=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetNextFile, _third, State4);
            Assert.Equal("/Camera C", _third.OutputName);
            Assert.Equal(4u, _third.DeviceGroupMask);
            Assert.Equal(0, _third.FileType);

            var _previewA=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetNextFile, _previewA, State4);
            Assert.Equal("/Camera A Preview", _previewA.OutputName);
            Assert.Equal((int)TwFileType.CameraPreview, _previewA.FileType);
            Assert.Equal(1u, _previewA.DeviceGroupMask);

            var _previewB=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetNextFile, _previewB, State4);
            Assert.Equal("/Camera B Preview", _previewB.OutputName);
            Assert.Equal(2u, _previewB.DeviceGroupMask);

            var _previewC=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetNextFile, _previewC, State4);
            Assert.Equal("/Camera C Preview", _previewC.OutputName);
            Assert.Equal(4u, _previewC.DeviceGroupMask);

            var _end=Fs(null, 0, _first.Context);
            AssertFailure(TwCC.FileNotFound, () => _fs.Process(TwMSG.GetNextFile, _end, State4));

            var _close=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetClose, _close, State4);
            Assert.Equal(IntPtr.Zero, _close.Context);
        }

        [Fact]
        public void GetFirstFileWithoutCloseIsSequenceError() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);
            AssertSuccess(_fs, TwMSG.GetFirstFile, Fs(), State4);

            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.GetFirstFile, Fs(), State4));
        }

        [Fact]
        public void GetNextFileWithoutContextIsSequenceError() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);

            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.GetNextFile, Fs(), State4));
        }

        [Fact]
        public void ChangeDirectorySelectsVideoDevice() {
            var _catalog=new FakeCatalog("Camera A", "Camera B");
            var _fs=new CameraFileSystem(_catalog);

            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);

            var _target=Fs("/Camera B");
            AssertSuccess(_fs, TwMSG.ChangeDirectory, _target, State4);
            Assert.Equal(1, _catalog.CurrentIndex);
            Assert.Equal("/Camera B", _target.OutputName);

            var _dot=Fs(".");
            AssertSuccess(_fs, TwMSG.ChangeDirectory, _dot, State4);
            Assert.Equal("/Camera B", _dot.OutputName);

            var _preview=Fs("/Camera B Preview");
            AssertSuccess(_fs, TwMSG.ChangeDirectory, _preview, State4);
            Assert.Equal(1, _catalog.CurrentIndex);
            Assert.False(_catalog.UseSnapshot);
            Assert.Equal("/Camera B Preview", _preview.OutputName);

            var _previewDot=Fs(".");
            AssertSuccess(_fs, TwMSG.ChangeDirectory, _previewDot, State4);
            Assert.Equal("/Camera B Preview", _previewDot.OutputName);

            var _snapshot=Fs("/Camera B");
            AssertSuccess(_fs, TwMSG.ChangeDirectory, _snapshot, State4);
            Assert.True(_catalog.UseSnapshot);
            Assert.Equal("/Camera B", _snapshot.OutputName);
        }

        [Fact]
        public void ChangeDirectoryNormalizesPaths() {
            var _catalog=new FakeCatalog("Camera A", "Camera B");
            var _fs=new CameraFileSystem(_catalog);

            foreach(var _path in new[] { "/Camera B", "\\Camera B", "//Camera B", "/./Camera B", "/Camera A/../Camera B", "/camera b" }) {
                AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);
                var _data=Fs(_path);
                AssertSuccess(_fs, TwMSG.ChangeDirectory, _data, State4);
                Assert.Equal("/Camera B", _data.OutputName);
            }
        }

        [Fact]
        public void ChangeDirectoryRejectsEmptyAndUnknownPaths() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));

            AssertFailure(TwCC.BadValue, () => _fs.Process(TwMSG.ChangeDirectory, Fs(""), State4));
            AssertFailure(TwCC.FileNotFound, () => _fs.Process(TwMSG.ChangeDirectory, Fs("/Missing"), State4));

            var _uniqueName=Fs("/Camera", (int)TwFileType.Directory);
            AssertSuccess(_fs, TwMSG.ChangeDirectory, _uniqueName, State4);
            Assert.Equal("/Camera", _uniqueName.OutputName);
        }

        [Fact]
        public void ChangeDirectoryRequiresStateFour() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));

            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.ChangeDirectory, Fs("/"), State5));
        }

        [Fact]
        public void GetInfoSupportsPathsDotAndContext() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera A", "Camera B"));

            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);
            var _first=Fs();
            AssertSuccess(_fs, TwMSG.GetFirstFile, _first, State4);

            var _fromContext=Fs(null, 0, _first.Context);
            AssertSuccess(_fs, TwMSG.GetInfo, _fromContext, State4);
            Assert.Equal(_first.OutputName, _fromContext.OutputName);
            Assert.Equal(0, _fromContext.FileType);

            AssertSuccess(_fs, TwMSG.GetClose, Fs(null, 0, _first.Context), State4);

            var _root=Fs(".");
            AssertSuccess(_fs, TwMSG.GetInfo, _root, State4);
            Assert.Equal("/", _root.OutputName);
            Assert.Equal((int)TwFileType.Directory, _root.FileType);

            var _camera=Fs("/Camera B");
            AssertSuccess(_fs, TwMSG.GetInfo, _camera, State4);
            Assert.Equal("/Camera B", _camera.OutputName);
            Assert.Equal(0, _camera.FileType);
            Assert.Equal(2u, _camera.DeviceGroupMask);

            var _preview=Fs("/Camera B Preview");
            AssertSuccess(_fs, TwMSG.GetInfo, _preview, State4);
            Assert.Equal("/Camera B Preview", _preview.OutputName);
            Assert.Equal((int)TwFileType.CameraPreview, _preview.FileType);
            Assert.Equal(2u, _preview.DeviceGroupMask);

            AssertFailure(TwCC.FileNotFound, () => _fs.Process(TwMSG.GetInfo, Fs("/Missing"), State4));
            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.GetInfo, Fs(), State4));
        }

        [Fact]
        public void GetInfoFromCameraParentIsRoot() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera A", "Camera B"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/Camera B"), State4);

            var _data=Fs("..");
            AssertSuccess(_fs, TwMSG.GetInfo, _data, State4);
            Assert.Equal("/", _data.OutputName);
            Assert.Equal((int)TwFileType.Directory, _data.FileType);
        }

        [Fact]
        public void ContextSurvivesEnableAndTransferStates() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera A", "Camera B"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);
            var _first=Fs();
            AssertSuccess(_fs, TwMSG.GetFirstFile, _first, State4);

            foreach(var _state in new[] { State5, State6, State7 }) {
                var _data=Fs(null, 0, _first.Context);
                AssertSuccess(_fs, TwMSG.GetInfo, _data, _state);
                Assert.Equal("/Camera A", _data.OutputName);
            }
        }

        [Fact]
        public void GetFirstFileInCameraIsNotFound() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/Camera"), State4);

            AssertFailure(TwCC.FileNotFound, () => _fs.Process(TwMSG.GetFirstFile, Fs(), State4));
        }

        [Fact]
        public void GetFirstFileAndGetCloseRequireStatesBeforeTransferring() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);

            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.GetFirstFile, Fs(), State7));
            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.GetClose, Fs(), State7));
        }

        [Fact]
        public void ResetClosesContextAndReturnsToDefaultCamera() {
            var _catalog=new FakeCatalog("Camera A", "Camera B");
            var _fs=new CameraFileSystem(_catalog);
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);
            var _first=Fs();
            AssertSuccess(_fs, TwMSG.GetFirstFile, _first, State4);

            _fs.Reset();

            AssertFailure(TwCC.SeqError, () => _fs.Process(TwMSG.GetInfo, Fs(null, 0, _first.Context), State4));
            var _dot=Fs(".");
            AssertSuccess(_fs, TwMSG.GetInfo, _dot, State4);
            Assert.Equal("/Camera A", _dot.OutputName);
        }

        [Fact]
        public void UnknownContextIsBadValue() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);
            AssertSuccess(_fs, TwMSG.GetFirstFile, Fs(), State4);

            AssertFailure(TwCC.BadValue, () => _fs.Process(TwMSG.GetInfo, Fs(null, 0, new IntPtr(123456)), State4));
        }

        [Fact]
        public void GetCloseWithoutContextIsTolerant() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));

            var _data=Fs();
            AssertSuccess(_fs, TwMSG.GetClose, _data, State4);
            Assert.Equal(IntPtr.Zero, _data.Context);

            AssertFailure(TwCC.BadValue, () => _fs.Process(TwMSG.GetClose, Fs(null, 0, new IntPtr(42)), State4));
        }

        [Fact]
        public void UnsupportedFileSystemMessageIsBadProtocol() {
            var _fs=new CameraFileSystem(new FakeCatalog("Camera"));

            AssertFailure(TwCC.BadProtocol, () => _fs.Process(TwMSG.Delete, Fs("/Camera"), State4));
        }

        [Fact]
        public void NoCamerasReturnsEmptyRoot() {
            var _fs=new CameraFileSystem(new FakeCatalog());

            AssertFailure(TwCC.FileNotFound, () => _fs.Process(TwMSG.GetFirstFile, Fs(), State4));

            var _dot=Fs(".");
            AssertSuccess(_fs, TwMSG.GetInfo, _dot, State4);
            Assert.Equal("/", _dot.OutputName);
            Assert.Equal((int)TwFileType.Directory, _dot.FileType);
        }

        [Fact]
        public void DeviceGroupMaskIsUniqueForFirstEightCameras() {
            var _names=new string[10];
            for(var _index=0; _index<_names.Length; _index++) {
                _names[_index]="Camera "+_index;
            }
            var _catalog=new FakeCatalog(_names);
            var _fs=new CameraFileSystem(_catalog);
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/"), State4);

            var _first=Fs();
            AssertSuccess(_fs, TwMSG.GetFirstFile, _first, State4);
            Assert.Equal(1u, _first.DeviceGroupMask);

            for(var _index=1; _index<10; _index++) {
                var _data=Fs(null, 0, _first.Context);
                AssertSuccess(_fs, TwMSG.GetNextFile, _data, State4);
                var _expected=_index<8 ? 1u << _index : 0u;
                Assert.Equal(_expected, _data.DeviceGroupMask);
            }
        }

        [Fact]
        public void EntriesContainCameraAndPreviewWithSameGroupMask() {
            var _catalog=new FakeCatalog("Camera A", "Camera B");

            Assert.Equal(4, _catalog.Entries.Count);
            Assert.Equal(2, _catalog.Cameras.Count);
            Assert.Equal(1u, _catalog.Entries[0].GroupMask);
            Assert.Equal(1u, _catalog.Entries[1].GroupMask);
            Assert.True(_catalog.Entries[0].UseSnapshot);
            Assert.False(_catalog.Entries[1].UseSnapshot);
            Assert.Equal(2u, _catalog.Entries[2].GroupMask);
            Assert.Equal(2u, _catalog.Entries[3].GroupMask);
        }

        [Fact]
        public void ResetPreservesSessionMode() {
            var _catalog=new FakeCatalog("Camera A", "Camera B");
            var _fs=new CameraFileSystem(_catalog);
            AssertSuccess(_fs, TwMSG.ChangeDirectory, Fs("/Camera B Preview"), State4);

            _fs.Reset();

            Assert.False(_catalog.UseSnapshot);
            var _dot=Fs(".");
            AssertSuccess(_fs, TwMSG.GetInfo, _dot, State4);
            Assert.Equal("/Camera B Preview", _dot.OutputName);
            Assert.Equal((int)TwFileType.CameraPreview, _dot.FileType);
        }

        [Fact]
        public void NewFileSystemStartsInSnapshotMode() {
            var _catalog=new FakeCatalog("Camera A");
            var _preview=_catalog.Entries.First(x => !x.UseSnapshot);
            _catalog.Select(_preview);
            Assert.False(_catalog.UseSnapshot);

            var _fs=new CameraFileSystem(_catalog);

            Assert.True(_catalog.UseSnapshot);
            var _dot=Fs(".");
            AssertSuccess(_fs, TwMSG.GetInfo, _dot, State4);
            Assert.Equal("/Camera A", _dot.OutputName);
        }

        private static TwFileSystem Fs(string input = null, int fileType = 0, IntPtr? context = null) {
            return new TwFileSystem {
                InputName=input,
                FileType=fileType,
                Context=context ?? IntPtr.Zero,
            };
        }

        private static void AssertSuccess(CameraFileSystem fs, TwMSG msg, TwFileSystem data, DataSourceState state) {
            Assert.Equal(TwRC.Success, fs.Process(msg, data, state));
        }

        private static void AssertFailure(TwCC conditionCode, Action action) {
            var _exception=Assert.Throws<DataSourceException>(action);
            Assert.Equal(TwRC.Failure, _exception.ReturnCode);
            Assert.Equal(conditionCode, _exception.ConditionCode);
        }

        private sealed class FakeCatalog : ICameraCatalog {

            public FakeCatalog(params string[] names) {
                var _names=names.ToList();
                var _allNames=new List<string>(names.Length*2);
                _allNames.AddRange(_names);
                _allNames.AddRange(_names.Select(x => x+" Preview"));
                var _paths=CameraPathBuilder.BuildPaths(_allNames);

                var _entries=new List<CameraDescriptor>(names.Length*2);
                var _cameras=new List<CameraDescriptor>(names.Length);
                for(var _index=0; _index<names.Length; _index++) {
                    var _mask=_index<8 ? 1u << _index : 0u;
                    var _camera=new CameraDescriptor(
                        _index,
                        names[_index],
                        "moniker:"+_index,
                        _paths[_index],
                        _mask,
                        true);
                    _entries.Add(_camera);
                    _cameras.Add(_camera);
                    _entries.Add(new CameraDescriptor(
                        _index,
                        names[_index]+" Preview",
                        "moniker:"+_index,
                        _paths[names.Length+_index],
                        _mask,
                        false));
                }
                this.Entries=_entries.AsReadOnly();
                this.Cameras=_cameras.AsReadOnly();
            }

            public IReadOnlyList<CameraDescriptor> Entries { get; }

            public IReadOnlyList<CameraDescriptor> Cameras { get; }

            public bool UseSnapshot { get; private set; } = true;

            public int CurrentIndex { get; set; }

            public CameraDescriptor Current {
                get {
                    foreach(var _entry in this.Entries) {
                        if(_entry.Index==this.CurrentIndex && _entry.UseSnapshot==this.UseSnapshot) {
                            return _entry;
                        }
                    }
                    if(this.CurrentIndex>=0 && this.CurrentIndex<this.Cameras.Count) {
                        return this.Cameras[this.CurrentIndex];
                    }
                    return this.Cameras.Count>0 ? this.Cameras[0] : null;
                }
            }

            public void Select(CameraDescriptor entry) {
                this.CurrentIndex=entry.Index;
                this.UseSnapshot=entry.UseSnapshot;
            }

            public void ApplyDefaultMode() => this.UseSnapshot=true;
        }
    }
}
