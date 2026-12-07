using Saraff.Twain;
using Saraff.Twain.CapSample.Capabilities;
using Xunit;

namespace Saraff.Twain.CapSample.Tests {

    public sealed class CustomCapabilitiesTests {

        [Fact]
        public void CustomCapabilityValues_AreStable() {
            Assert.Equal((TwCap)0x9001, CustomCapabilities.VideoDevices);
            Assert.Equal((TwCap)0x9002, CustomCapabilities.FrameWidth);
            Assert.Equal((TwCap)0x9003, CustomCapabilities.FrameHeight);
            Assert.Equal((TwCap)0x9004, CustomCapabilities.FrameBpp);
            Assert.Equal((TwCap)0x9005, CustomCapabilities.IsRunning);
        }

        [Theory]
        [InlineData("{E44C2DC8-363D-4DCB-8EF1-0FFD72B54673}")]
        [InlineData("E44C2DC8-363D-4DCB-8EF1-0FFD72B54673")]
        [InlineData("  e44c2dc8-363d-4dcb-8ef1-0ffd72b54673  ")]
        public void NormalizeGuid_RemovesBracesAndNormalizesCase(string value) {
            Assert.Equal(CustomCapabilities.DataSourceGuid, CustomCapabilities.NormalizeGuid(value));
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        public void NormalizeGuid_ReturnsEmptyForMissingValue(string value) {
            Assert.Equal(string.Empty, CustomCapabilities.NormalizeGuid(value));
        }
    }
}
