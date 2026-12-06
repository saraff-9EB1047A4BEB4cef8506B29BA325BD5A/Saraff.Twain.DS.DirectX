using System;
using System.Drawing;
using System.Linq;
using System.Reflection;
using Saraff.Twain.DS.DirectX.Core;
using Xunit;

namespace Saraff.Twain.DS.DirectX.Tests {

    public sealed class AcquiredImagesTests {

        [Fact]
        public void Add_RaisesEvent_AndCountsAvailableImages() {
            using(var _images=new _AcquiredImages())
            using(var _bitmap=CreateBitmap()) {
                Guid _id=Guid.Empty;
                _images.ImageAdded+=(sender, e) => _id=e.Id;

                var _added=_images.Add(_bitmap);

                Assert.Equal(_added, _id);
                Assert.Equal(1, _images.AvailableCount);
                Assert.NotNull(_images.Get(_added));
            }
        }

        [Fact]
        public void HiddenImage_IsNotAvailable_AndTryTakeSkipsIt() {
            using(var _images=new _AcquiredImages())
            using(var _hidden=CreateBitmap())
            using(var _visible=CreateBitmap()) {
                var _hiddenId=_images.Add(_hidden);
                var _visibleId=_images.Add(_visible);

                _images.SetHidden(_hiddenId, true);

                Assert.Equal(1, _images.AvailableCount);
                Assert.True(_images.TryTake(0, out var _taken));
                Assert.Same(_visible, _taken);
                Assert.False(_images.TryTake(0, out _));
                Assert.Same(_hidden, _images.Get(_hiddenId));
            }
        }

        [Fact]
        public void ClearAll_RemovesVisibleAndHiddenImages() {
            using(var _images=new _AcquiredImages())
            using(var _first=CreateBitmap())
            using(var _second=CreateBitmap()) {
                var _firstId=_images.Add(_first);
                var _secondId=_images.Add(_second);
                _images.SetHidden(_secondId, true);

                _images.ClearAll();

                Assert.Equal(0, _images.AvailableCount);
                Assert.Null(_images.Get(_firstId));
                Assert.Null(_images.Get(_secondId));
            }
        }

        [Fact]
        public void SetTagInfo_UpdatesExistingTag() {
            using(var _images=new _AcquiredImages())
            using(var _bitmap=CreateBitmap()) {
                var _id=_images.Add(_bitmap);
                _images.SetTagInfo(_id, new ComponentModel.ImageTagInfo { Flags=ComponentModel.ImageFlags.Hidden });

                Assert.True(_images.GetTagInfo(_id).Flags.HasFlag(ComponentModel.ImageFlags.Hidden));
            }
        }

        [Fact]
        public void AForgeDirectShowAssembly_LoadsOnNet8() {
            Assert.NotNull(typeof(AForge.Video.DirectShow.VideoCaptureDevice));
            Assert.NotNull(typeof(AForge.Video.DirectShow.FilterInfoCollection));
        }

        [Fact]
        public void AForgeDirectShow_IsBuiltFromFork() {
            var _type=typeof(AForge.Video.DirectShow.VideoCaptureDevice);

            Assert.Equal(new Version(2, 2, 5, 0), _type.Assembly.GetName().Version);
            Assert.NotNull(_type.GetProperty("PreferJpegEncoding"));
            Assert.NotNull(_type.GetProperty("JpegEncodingEnabled"));
        }

        [Fact]
        public void AForgeDirectShow_CanEnumerateDevicesOnNet8() {
            var _devices=new AForge.Video.DirectShow.FilterInfoCollection(AForge.Video.DirectShow.FilterCategory.VideoInputDevice);
            Assert.NotNull(_devices);
        }

        [Fact]
        public void AForgeControlsPlayer_LoadsOnNet8() {
            Assert.NotNull(typeof(AForge.Controls.VideoSourcePlayer));
        }

        [Fact]
        public void Net8Assembly_KeepsDataSourceAndILogBindings() {
            var _assembly=typeof(MediaDataSource).Assembly;
            Assert.NotNull(_assembly.GetCustomAttribute<Saraff.Twain.DS.DataSourceAttribute>());
            var _bindings=_assembly.GetCustomAttributes<Saraff.Twain.DS.IoC.BindServiceAttribute>();
            Assert.Contains(_bindings, x => x.Service==typeof(Saraff.Twain.DS.Extensions.ILog));
        }

        private static Bitmap CreateBitmap() {
            return new Bitmap(2, 2);
        }
    }
}
