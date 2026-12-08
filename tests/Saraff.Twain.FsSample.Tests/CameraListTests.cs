using System;
using System.Collections.Generic;
using System.Linq;
using Saraff.Twain;
using Saraff.Twain.FsSample.Core;
using Xunit;

namespace Saraff.Twain.FsSample.Tests {

    public sealed class CameraListTests {

        [Fact]
        public void Refresh_WhenSupported_ChangesToRootAndKeepsOnlyCameras() {
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] {
                    _Camera("cam-a", 1),
                    _Item("dir", TwainFileType.Directory),
                    _Camera("cam-b", 2)
                }
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.True(_list.SupportsFileSystem);
            Assert.Equal(new[] { "/" }, _fileSystem.ChangeDirectoryCalls);
            Assert.Equal(1, _fileSystem.GetEntriesCallCount);
            Assert.Equal(2, _list.Cameras.Count);
            Assert.All(_list.Cameras, _camera => Assert.Equal(TwainFileType.Camera, _camera.FileType));
            Assert.Null(_list.Current);
        }

        [Fact]
        public void Refresh_WhenNotSupportedButChangeDirectoryWorks_FallsBackToTrue() {
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = false,
                Entries = new[] { _Camera("cam-a", 1) }
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.True(_list.SupportsFileSystem);
            Assert.Equal(new[] { "/" }, _fileSystem.ChangeDirectoryCalls);
            Assert.Equal(1, _fileSystem.GetEntriesCallCount);
            Assert.Single(_list.Cameras);
        }

        [Fact]
        public void Refresh_WhenNotSupportedAndBadProtocol_StopsWithoutEnumerating() {
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = false,
                ChangeDirectoryHandler = path => throw new CameraFileSystemException(TwCC.BadProtocol, TwRC.Failure)
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.False(_list.SupportsFileSystem);
            Assert.Empty(_list.Cameras);
            Assert.Null(_list.Current);
            Assert.Equal(0, _fileSystem.GetEntriesCallCount);
        }

        [Fact]
        public void Refresh_WhenChangeDirectoryFailsWithOperationError_ReportsUnsupported() {
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                ChangeDirectoryHandler = path => throw new CameraFileSystemException(TwCC.OperationError, TwRC.Failure)
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.False(_list.SupportsFileSystem);
            Assert.Empty(_list.Cameras);
            Assert.Null(_list.Current);
            Assert.Equal(0, _fileSystem.GetEntriesCallCount);
        }

        [Fact]
        public void Refresh_WhenSourceStopsSupportingFileSystem_ClearsPreviousCameras() {
            var _camera = _Camera("cam-a", 1);
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _camera }
            };
            var _list = new CameraList(_fileSystem);
            _list.Refresh();
            Assert.Single(_list.Cameras);

            _fileSystem.ChangeDirectoryHandler = path => throw new CameraFileSystemException(TwCC.OperationError, TwRC.Failure);
            _list.Refresh();

            Assert.False(_list.SupportsFileSystem);
            Assert.Empty(_list.Cameras);
            Assert.Null(_list.Current);
        }

        [Fact]
        public void Refresh_PairsCameraAndPreviewByGroupMask() {
            var _cameraA = _Camera("cam-a", 1);
            var _cameraB = _Camera("cam-b", 2);
            var _previewB = _Preview("preview-b", 2);
            var _previewA = _Preview("preview-a", 1);
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _cameraA, _cameraB, _previewB, _previewA }
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.Equal(2, _list.Devices.Count);
            Assert.Same(_previewA, _list.Devices[0].Preview);
            Assert.Same(_previewB, _list.Devices[1].Preview);
        }

        [Fact]
        public void Refresh_PairsByOrderWhenMaskIsZero() {
            var _cameraA = _Camera("cam-a");
            var _cameraB = _Camera("cam-b");
            var _previewA = _Preview("preview-a");
            var _previewB = _Preview("preview-b");
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _cameraA, _cameraB, _previewA, _previewB }
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.Same(_previewA, _list.Devices[0].Preview);
            Assert.Same(_previewB, _list.Devices[1].Preview);
        }

        [Fact]
        public void Refresh_PairsByPreviewPathWhenMaskIsZeroAndOrderDiffers() {
            var _cameraA = _Camera("cam-a");
            var _cameraB = _Camera("cam-b");
            var _previewB = _Preview("cam-b Preview");
            var _previewA = _Preview("cam-a Preview");
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _cameraA, _cameraB, _previewB, _previewA }
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.Same(_previewA, _list.Devices[0].Preview);
            Assert.Same(_previewB, _list.Devices[1].Preview);
        }

        [Fact]
        public void Select_ChangesDirectoryAndSetsCurrent() {
            var _fileSystem = new FakeCameraFileSystem { IsSupported = true };
            var _list = new CameraList(_fileSystem);
            var _camera = _Camera("cam-b");

            var _current = _list.Select(_camera);

            Assert.Same(_camera, _current);
            Assert.Same(_camera, _list.Current);
            Assert.True(_list.UseSnapshot);
            Assert.Equal(new[] { "cam-b" }, _fileSystem.ChangeDirectoryCalls);
        }

        [Fact]
        public void Select_UsesCanonicalPathFromDataSource() {
            var _canonical = _Camera("/canonical", 1);
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _canonical },
                ChangeDirectoryHandler = path => "/canonical"
            };
            var _list = new CameraList(_fileSystem);
            _list.Refresh();

            var _current = _list.Select(_Camera("/alias"));

            Assert.Same(_canonical, _current);
            Assert.Same(_canonical, _list.Current);
        }

        [Fact]
        public void SelectMode_VideoUsesPreviewPath() {
            var _camera = _Camera("cam-a", 1);
            var _preview = _Preview("preview-a", 1);
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _camera, _preview }
            };
            var _list = new CameraList(_fileSystem);
            _list.Refresh();

            var _selected = _list.SelectMode(_camera, false);

            Assert.Same(_preview, _selected);
            Assert.Same(_camera, _list.Current);
            Assert.False(_list.UseSnapshot);
            Assert.Equal(new[] { "/", "preview-a" }, _fileSystem.ChangeDirectoryCalls);
        }

        [Fact]
        public void SelectMode_VideoWithoutPreview_Throws() {
            var _camera = _Camera("cam-a", 1);
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _camera }
            };
            var _list = new CameraList(_fileSystem);
            _list.Refresh();

            Assert.Throws<InvalidOperationException>(() => _list.SelectMode(_camera, false));
        }

        [Fact]
        public void Refresh_PreservesCurrentCameraAndVideoMode() {
            var _camera = _Camera("cam-a", 1);
            var _preview = _Preview("preview-a", 1);
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                Entries = new[] { _camera, _preview }
            };
            var _list = new CameraList(_fileSystem);
            _list.Refresh();
            _list.SelectMode(_camera, false);

            _fileSystem.Entries = new[] { _Camera("cam-a", 1), _Preview("preview-a", 1) };
            _list.Refresh();

            Assert.NotNull(_list.Current);
            Assert.Equal("cam-a", _list.Current.Path);
            Assert.False(_list.UseSnapshot);
        }

        [Fact]
        public void Refresh_WhenGetEntriesThrowsBadProtocol_ReportsUnsupported() {
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                GetEntriesHandler = () => throw new CameraFileSystemException(TwCC.BadProtocol, TwRC.Failure)
            };
            var _list = new CameraList(_fileSystem);

            _list.Refresh();

            Assert.False(_list.SupportsFileSystem);
            Assert.Empty(_list.Cameras);
            Assert.Null(_list.Current);
        }

        [Fact]
        public void Refresh_PropagatesOtherErrors() {
            var _fileSystem = new FakeCameraFileSystem {
                IsSupported = true,
                GetEntriesHandler = () => throw new InvalidOperationException("boom")
            };
            var _list = new CameraList(_fileSystem);

            Assert.Throws<InvalidOperationException>(() => _list.Refresh());
        }

        [Fact]
        public void Select_Null_ThrowsArgumentNullException() {
            var _list = new CameraList(new FakeCameraFileSystem { IsSupported = true });

            Assert.Throws<ArgumentNullException>(() => _list.Select(null));
        }

        private static CameraItem _Camera(string path, uint mask = 0) =>
            _Item(path, TwainFileType.Camera, mask);

        private static CameraItem _Preview(string path, uint mask = 0) =>
            _Item(path, TwainFileType.CameraPreview, mask);

        private static CameraItem _Item(string path, TwainFileType fileType, uint mask = 0) =>
            new CameraItem(path, fileType, mask, 0, 0, 0);

        private sealed class FakeCameraFileSystem : ICameraFileSystem {

            public bool IsSupported { get; set; }

            public IReadOnlyList<CameraItem> Entries { get; set; } = Array.Empty<CameraItem>();

            public Func<string, string> ChangeDirectoryHandler { get; set; }

            public Func<IReadOnlyList<CameraItem>> GetEntriesHandler { get; set; }

            public List<string> ChangeDirectoryCalls { get; } = new List<string>();

            public int GetEntriesCallCount { get; private set; }

            public string ChangeDirectory(string path) {
                this.ChangeDirectoryCalls.Add(path);
                if(this.ChangeDirectoryHandler != null) {
                    return this.ChangeDirectoryHandler(path);
                }
                return path;
            }

            public IReadOnlyList<CameraItem> GetCameras() => this.Entries
                .Where(x => x.FileType == TwainFileType.Camera)
                .ToList()
                .AsReadOnly();

            public IReadOnlyList<CameraItem> GetEntries() {
                this.GetEntriesCallCount++;
                if(this.GetEntriesHandler != null) {
                    return this.GetEntriesHandler();
                }
                return this.Entries;
            }

            public CameraItem GetInfo(string path) => null;
        }
    }
}
