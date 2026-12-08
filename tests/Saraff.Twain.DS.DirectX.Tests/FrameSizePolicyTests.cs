using System.Drawing;
using Saraff.Twain.DS.DirectShow;
using Saraff.Twain.DS.DirectX.Core;
using Xunit;

namespace Saraff.Twain.DS.DirectX.Tests {

    public sealed class FrameSizePolicyTests {

        [Fact]
        public void GetWidthsReturnsDistinctDescending() {
            var _caps=new[] {
                Cap(640, 480),
                Cap(1920, 1080),
                Cap(640, 480, 16),
                Cap(1280, 720),
            };

            Assert.Equal(new[] { 1920, 1280, 640 }, FrameSizePolicy.GetWidths(_caps));
        }

        [Fact]
        public void GetHeightsFiltersByWidth() {
            var _caps=new[] {
                Cap(1920, 1080),
                Cap(1920, 720),
                Cap(1280, 720),
            };

            Assert.Equal(new[] { 1080, 720 }, FrameSizePolicy.GetHeights(_caps, 1920));
            Assert.Empty(FrameSizePolicy.GetHeights(_caps, 1024));
        }

        [Fact]
        public void GetBitCountsFiltersByWidthAndHeight() {
            var _caps=new[] {
                Cap(640, 480, 24),
                Cap(640, 480, 16),
                Cap(640, 480, 32),
                Cap(800, 600, 24),
            };

            Assert.Equal(new[] { 32, 24, 16 }, FrameSizePolicy.GetBitCounts(_caps, 640, 480));
            Assert.Empty(FrameSizePolicy.GetBitCounts(_caps, 640, 600));
        }

        [Fact]
        public void EmptyInputsProduceEmptyResults() {
            Assert.Empty(FrameSizePolicy.GetWidths(null));
            Assert.Empty(FrameSizePolicy.GetWidths(new VideoCapabilities[0]));
            Assert.Empty(FrameSizePolicy.GetHeights(null, 640));
            Assert.Empty(FrameSizePolicy.GetBitCounts(null, 640, 480));
            Assert.Null(FrameSizePolicy.Find(null, 640, 480, 24));
            Assert.Null(FrameSizePolicy.MatchSize(null, new Size(640, 480)));
        }

        [Fact]
        public void FindPreservesHeightAndBitCountWhenChangingWidth() {
            var _caps=new[] {
                Cap(1920, 1080, 24),
                Cap(1280, 1080, 24),
                Cap(1280, 720, 24),
            };

            var _value=FrameSizePolicy.Find(_caps, 1280, 1080, 24);

            Assert.NotNull(_value);
            Assert.Equal(new Size(1280, 1080), _value.FrameSize);
        }

        [Fact]
        public void FindFallsBackWhenCombinationIsMissing() {
            var _caps=new[] {
                Cap(1280, 720, 24),
                Cap(1280, 480, 24),
            };

            var _value=FrameSizePolicy.Find(_caps, 1280, 1080, 24);

            Assert.NotNull(_value);
            Assert.Equal(new Size(1280, 720), _value.FrameSize);
        }

        [Fact]
        public void FindReturnsNullWhenWidthIsMissing() {
            var _caps=new[] {
                Cap(1920, 1080, 24),
            };

            Assert.Null(FrameSizePolicy.Find(_caps, 640, 480, 24));
        }

        [Fact]
        public void IndexOfReturnsPositionOrZero() {
            Assert.Equal(1, FrameSizePolicy.IndexOf(new[] { 1920, 1280, 640 }, 1280));
            Assert.Equal(0, FrameSizePolicy.IndexOf(new[] { 1920, 1280 }, 100));
            Assert.Equal(0, FrameSizePolicy.IndexOf(null, 640));
        }

        [Fact]
        public void MatchSizeUsesExactFrameSize() {
            var _caps=new[] {
                Cap(1920, 1080),
                Cap(640, 480),
            };

            Assert.Equal(new Size(640, 480), FrameSizePolicy.MatchSize(_caps, new Size(640, 480)).FrameSize);
            Assert.Null(FrameSizePolicy.MatchSize(_caps, new Size(111, 222)));
        }

        [Fact]
        public void SelectActiveSwitchesOnModeAndSnapshotSupport() {
            var _snapshot=new[] { Cap(1920, 1080) };
            var _video=new[] { Cap(640, 480) };

            Assert.Same(_snapshot, FrameSizePolicy.SelectActive(true, true, _snapshot, _video));
            Assert.Same(_video, FrameSizePolicy.SelectActive(false, true, _snapshot, _video));
            Assert.Same(_video, FrameSizePolicy.SelectActive(true, false, _snapshot, _video));
            Assert.Empty(FrameSizePolicy.SelectActive(true, true, null, null));

            Assert.True(FrameSizePolicy.IsSnapshotActive(true, true));
            Assert.False(FrameSizePolicy.IsSnapshotActive(true, false));
            Assert.False(FrameSizePolicy.IsSnapshotActive(false, true));
        }

        private static VideoCapabilities Cap(int width, int height, int bitCount=24) =>
            new VideoCapabilities(new Size(width, height), bitCount, 0, 0);
    }
}
