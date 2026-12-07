using System.Drawing.Imaging;
using Saraff.Twain.CapSample.Core;
using Xunit;

namespace Saraff.Twain.CapSample.Tests {

    public sealed class ImageSaveFormatTests {

        [Theory]
        [InlineData("snapshot.jpg", "Jpeg", ".jpg")]
        [InlineData("snapshot.JPEG", "Jpeg", ".jpg")]
        [InlineData("snapshot.png", "Png", ".png")]
        [InlineData("snapshot.bmp", "Bmp", ".bmp")]
        [InlineData("snapshot.tif", "Tiff", ".tif")]
        [InlineData("snapshot.tiff", "Tiff", ".tif")]
        public void TryFromFileName_ResolvesSupportedFormats(string fileName, string formatName, string extension) {
            Assert.True(ImageSaveFormat.TryFromFileName(fileName, out var _format));

            Assert.Equal(extension, _format.Extension);
            Assert.Equal(_ExpectedFormat(formatName).Guid, _format.Format.Guid);
        }

        [Theory]
        [InlineData("snapshot.unknown")]
        [InlineData("snapshot")]
        [InlineData("snapshot.")]
        public void TryFromFileName_RejectsUnsupportedOrMissingExtension(string fileName) {
            Assert.False(ImageSaveFormat.TryFromFileName(fileName, out _));
        }

        [Theory]
        [InlineData(1, ".jpg")]
        [InlineData(2, ".png")]
        [InlineData(3, ".bmp")]
        [InlineData(4, ".tif")]
        [InlineData(5, ".jpg")]
        public void FromFilterIndex_MapsFilterSelectionToDefaultExtension(int filterIndex, string extension) {
            Assert.Equal(extension, ImageSaveFormat.FromFilterIndex(filterIndex).Extension);
        }

        [Fact]
        public void CreateFilter_ContainsAllSupportedFormatsAndAllFiles() {
            var _filter = ImageSaveFormat.CreateFilter();

            Assert.Contains("*.jpg;*.jpeg", _filter);
            Assert.Contains("*.png", _filter);
            Assert.Contains("*.bmp", _filter);
            Assert.Contains("*.tif;*.tiff", _filter);
            Assert.Contains("All files (*.*)|*.*", _filter);
        }

        private static ImageFormat _ExpectedFormat(string formatName) {
            switch(formatName) {
                case "Png":
                    return ImageFormat.Png;
                case "Bmp":
                    return ImageFormat.Bmp;
                case "Tiff":
                    return ImageFormat.Tiff;
                default:
                    return ImageFormat.Jpeg;
            }
        }
    }
}
