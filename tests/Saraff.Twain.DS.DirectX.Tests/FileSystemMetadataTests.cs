using System;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Saraff.Twain.DS;
using Saraff.Twain.DS.DirectX.ComponentModel;
using Saraff.Twain.DS.DirectX.FileSystem;
using Xunit;

namespace Saraff.Twain.DS.DirectX.Tests {

    public sealed class FileSystemMetadataTests {

        [Fact]
        public void TwFileSystemLayoutMatchesTwain() {
            var _expectedSize=IntPtr.Size==8 ? 1128 : 1124;
            Assert.Equal(_expectedSize, Marshal.SizeOf(typeof(TwFileSystem)));

            if(IntPtr.Size==8) {
                AssertOffset("InputName", 0);
                AssertOffset("OutputName", 256);
                AssertOffset("Context", 512);
                AssertOffset("Recursive", 520);
                AssertOffset("FileType", 524);
                AssertOffset("Size", 528);
                AssertOffset("CreateTimeDate", 532);
                AssertOffset("ModifiedTimeDate", 566);
                AssertOffset("FreeSpace", 600);
                AssertOffset("NewImageSize", 604);
                AssertOffset("NumberOfFiles", 608);
                AssertOffset("NumberOfSnippets", 612);
                AssertOffset("DeviceGroupMask", 616);
                AssertOffset("Reserved", 620);
            } else {
                AssertOffset("InputName", 0);
                AssertOffset("OutputName", 256);
                AssertOffset("Context", 512);
                AssertOffset("Recursive", 516);
                AssertOffset("FileType", 520);
                AssertOffset("Size", 524);
                AssertOffset("CreateTimeDate", 528);
                AssertOffset("ModifiedTimeDate", 562);
                AssertOffset("FreeSpace", 596);
                AssertOffset("NewImageSize", 600);
                AssertOffset("NumberOfFiles", 604);
                AssertOffset("NumberOfSnippets", 608);
                AssertOffset("DeviceGroupMask", 612);
                AssertOffset("Reserved", 616);
            }
        }

        [Fact]
        public void TwFileSystemRoundTripsThroughUnmanagedMemory() {
            var _source=new TwFileSystem {
                InputName="/Camera B",
                OutputName="/Camera A",
                Context=new IntPtr(12345),
                FileType=0,
                Size=0,
                DeviceGroupMask=4,
            };
            var _size=Marshal.SizeOf(typeof(TwFileSystem));
            var _memory=Marshal.AllocHGlobal(_size);
            try {
                Marshal.StructureToPtr(_source, _memory, false);
                var _result=Marshal.PtrToStructure<TwFileSystem>(_memory);

                Assert.Equal(_source.InputName, _result.InputName);
                Assert.Equal(_source.OutputName, _result.OutputName);
                Assert.Equal(_source.Context, _result.Context);
                Assert.Equal(_source.FileType, _result.FileType);
                Assert.Equal(_source.DeviceGroupMask, _result.DeviceGroupMask);
            } finally {
                Marshal.FreeHGlobal(_memory);
            }
        }

        [Fact]
        public void FileTypeValuesMatchTwain() {
            Assert.Equal(0, (int)TwFileType.Camera);
            Assert.Equal(1, (int)TwFileType.CameraTop);
            Assert.Equal(2, (int)TwFileType.CameraBottom);
            Assert.Equal(3, (int)TwFileType.CameraPreview);
            Assert.Equal(4, (int)TwFileType.Domain);
            Assert.Equal(5, (int)TwFileType.Host);
            Assert.Equal(6, (int)TwFileType.Directory);
            Assert.Equal(7, (int)TwFileType.Image);
            Assert.Equal(8, (int)TwFileType.Unknown);
        }

        [Fact]
        public void DataSourceDeclaresFileSystemSupport() {
            var _attributes=typeof(MediaDataSource)
                .GetCustomAttributes(typeof(SupportedDataCodesAttribute), false)
                .Cast<SupportedDataCodesAttribute>();

            Assert.Contains(_attributes.SelectMany(x => x.DataCodes), x => x==TwDAT.FileSystem);
        }

        [Fact]
        public void DataSourceInjectsCameraFileSystem() {
            var _property=typeof(MediaDataSource).GetProperty("FileSystem");

            Assert.NotNull(_property);
            Assert.Equal(typeof(ICameraFileSystem), _property.PropertyType);
            Assert.NotNull(_property.GetCustomAttribute<Saraff.Twain.DS.IoC.ServiceRequiredAttribute>());
        }

        [Fact]
        public void CameraServicesAreConstructibleByIoC() {
            var _catalogConstructor=Assert.Single(typeof(VideoDeviceCatalog).GetConstructors());
            Assert.NotNull(_catalogConstructor.GetCustomAttribute<Saraff.Twain.DS.IoC.ServiceRequiredAttribute>());
            Assert.Equal(typeof(IVideoDevices), Assert.Single(_catalogConstructor.GetParameters()).ParameterType);

            var _fileSystemConstructor=Assert.Single(typeof(CameraFileSystem).GetConstructors());
            Assert.NotNull(_fileSystemConstructor.GetCustomAttribute<Saraff.Twain.DS.IoC.ServiceRequiredAttribute>());
            Assert.Equal(typeof(ICameraCatalog), Assert.Single(_fileSystemConstructor.GetParameters()).ParameterType);

            Assert.NotNull(typeof(VideoDeviceCatalog).GetInterface("System.ComponentModel.IComponent"));
            Assert.NotNull(typeof(CameraFileSystem).GetInterface("System.ComponentModel.IComponent"));
        }

        [Fact]
        public void AssemblyRegistersCameraServices() {
            var _bindings=typeof(MediaDataSource)
                .Assembly
                .GetCustomAttributes(typeof(Saraff.Twain.DS.IoC.BindServiceAttribute), false)
                .Cast<Saraff.Twain.DS.IoC.BindServiceAttribute>()
                .ToList();

            Assert.Contains(_bindings, x => x.Service==typeof(ICameraCatalog) && x.ObjectType==typeof(VideoDeviceCatalog));
            Assert.Contains(_bindings, x => x.Service==typeof(ICameraFileSystem) && x.ObjectType==typeof(CameraFileSystem));
        }

        private static void AssertOffset(string field, long expected) {
            Assert.Equal(expected, Marshal.OffsetOf(typeof(TwFileSystem), field).ToInt64());
        }
    }
}
