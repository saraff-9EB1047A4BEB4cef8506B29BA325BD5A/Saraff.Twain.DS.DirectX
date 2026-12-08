using Saraff.Twain.DS.DirectX.Core;
using Xunit;

namespace Saraff.Twain.DS.DirectX.Tests {

    public sealed class PreviewFramePolicyTests {

        [Theory]
        [InlineData(true, true, true)]
        [InlineData(true, false, true)]
        [InlineData(false, true, false)]
        [InlineData(false, false, true)]
        public void ForwardToSnapshotOnlyForTriggerOrVideoMode(bool newFrameRequired, bool provideSnapshots, bool expected) {
            Assert.Equal(expected, PreviewFramePolicy.ForwardToSnapshot(newFrameRequired, provideSnapshots));
        }

        [Theory]
        [InlineData(false, false, 0, true)]
        [InlineData(false, true, 1, true)]
        [InlineData(true, false, 0, true)]
        [InlineData(true, true, 0, false)]
        [InlineData(true, false, 1, false)]
        public void PreviewAcceptsOnlyOneQueuedFrame(bool previewMode, bool xferPending, int available, bool expected) {
            Assert.Equal(expected, PreviewFramePolicy.AcceptPreviewFrame(previewMode, xferPending, available));
        }

        [Theory]
        [InlineData(-1, true, true, 1)]
        [InlineData(-1, false, true, 1)]
        [InlineData(-1, true, false, 2)]
        [InlineData(-1, false, false, 1)]
        [InlineData(1, true, true, 1)]
        [InlineData(5, true, false, 5)]
        public void PreviewNeverWaitsForTwoFrames(int xferCount, bool feederEnabled, bool previewMode, int expected) {
            Assert.Equal(expected, PreviewFramePolicy.GetTarget(xferCount, feederEnabled, previewMode));
        }
    }
}
