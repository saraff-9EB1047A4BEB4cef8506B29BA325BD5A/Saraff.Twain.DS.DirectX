using System;
using System.Collections.Generic;
using Saraff.Twain;
using Saraff.Twain.FsSample.Capabilities;
using Saraff.Twain.FsSample.Core;
using Saraff.Twain.FsSample.Logging;
using Xunit;

namespace Saraff.Twain.FsSample.Tests {

    public sealed class FrameSizeCatalogTests {

        [Fact]
        public void Build_EnumeratesCartesianProduct_AndRestoresOriginal() {
            var _capabilities = new FakeCapabilityAccessor {
                Width = 1920,
                Height = 1080,
                Bpp = 24,
                Widths = new[] { 1920, 1280, 640 }
            };
            _capabilities.Heights[1920] = new[] { 1080, 720 };
            _capabilities.Heights[1280] = new[] { 720 };
            _capabilities.Heights[640] = new[] { 480 };
            _capabilities.Bpps["1920x1080"] = new[] { 24 };
            _capabilities.Bpps["1920x720"] = new[] { 24 };
            _capabilities.Bpps["1280x720"] = new[] { 24 };
            _capabilities.Bpps["640x480"] = new[] { 24 };

            var _catalog = FrameSizeCatalog.Build(_capabilities, new SampleLog(null));

            Assert.Equal(4, _catalog.Items.Count);
            Assert.Contains(new FrameSize(1920, 1080, 24), _catalog.Items);
            Assert.Contains(new FrameSize(1920, 720, 24), _catalog.Items);
            Assert.Contains(new FrameSize(1280, 720, 24), _catalog.Items);
            Assert.Contains(new FrameSize(640, 480, 24), _catalog.Items);
            Assert.Equal(new FrameSize(1920, 1080, 24), _catalog.Selected);

            Assert.Equal(1920, _capabilities.Width);
            Assert.Equal(1080, _capabilities.Height);
            Assert.Equal(24, _capabilities.Bpp);
        }

        [Fact]
        public void Build_WithNoWidths_ReturnsEmptyCatalog_WithoutThrowing() {
            var _capabilities = new FakeCapabilityAccessor {
                Width = 640,
                Height = 480,
                Bpp = 24,
                Widths = Array.Empty<int>()
            };

            var _catalog = FrameSizeCatalog.Build(_capabilities, new SampleLog(null));

            Assert.True(_catalog.IsEmpty);
            Assert.Null(_catalog.Selected);
            Assert.Equal(640, _capabilities.Width);
            Assert.Equal(480, _capabilities.Height);
            Assert.Equal(24, _capabilities.Bpp);
        }

        [Fact]
        public void Build_WhenOriginalIsNotAvailable_SelectsFirstItem() {
            var _capabilities = new FakeCapabilityAccessor {
                Width = 1920,
                Height = 1080,
                Bpp = 24,
                Widths = new[] { 1280 }
            };
            _capabilities.Heights[1280] = new[] { 720 };
            _capabilities.Bpps["1280x720"] = new[] { 24 };

            var _catalog = FrameSizeCatalog.Build(_capabilities, new SampleLog(null));

            Assert.Single(_catalog.Items);
            Assert.Equal(new FrameSize(1280, 720, 24), _catalog.Selected);
            Assert.Equal(1280, _capabilities.Width);
            Assert.Equal(720, _capabilities.Height);
            Assert.Equal(24, _capabilities.Bpp);
        }

        [Fact]
        public void Apply_SetsWidthHeightAndBpp() {
            var _capabilities = new FakeCapabilityAccessor {
                Width = 1920,
                Height = 1080,
                Bpp = 24,
                Widths = new[] { 1920, 1280 }
            };
            _capabilities.Heights[1280] = new[] { 720 };
            _capabilities.Bpps["1280x720"] = new[] { 24 };

            FrameSizeCatalog.Apply(_capabilities, new FrameSize(1280, 720, 24), new SampleLog(null));

            Assert.Equal(1280, _capabilities.Width);
            Assert.Equal(720, _capabilities.Height);
            Assert.Equal(24, _capabilities.Bpp);
        }

        private sealed class FakeCapabilityAccessor : ICapabilityAccessor {

            public int Width { get; set; }

            public int Height { get; set; }

            public int Bpp { get; set; }

            public int[] Widths { get; set; } = Array.Empty<int>();

            public Dictionary<int, int[]> Heights { get; } = new Dictionary<int, int[]>();

            public Dictionary<string, int[]> Bpps { get; } = new Dictionary<string, int[]>();

            public IReadOnlyList<int> GetEnum(TwCap capability) {
                if(capability == CustomCapabilities.FrameWidth) {
                    return this.Widths;
                }
                if(capability == CustomCapabilities.FrameHeight) {
                    return this.Heights.TryGetValue(this.Width, out var _heights)
                        ? _heights
                        : Array.Empty<int>();
                }
                if(capability == CustomCapabilities.FrameBpp) {
                    return this.Bpps.TryGetValue($"{this.Width}x{this.Height}", out var _bpps)
                        ? _bpps
                        : Array.Empty<int>();
                }
                throw new NotSupportedException(capability.ToString());
            }

            public int GetCurrent(TwCap capability) {
                if(capability == CustomCapabilities.FrameWidth) {
                    return this.Width;
                }
                if(capability == CustomCapabilities.FrameHeight) {
                    return this.Height;
                }
                if(capability == CustomCapabilities.FrameBpp) {
                    return this.Bpp;
                }
                throw new NotSupportedException(capability.ToString());
            }

            public void Set(TwCap capability, int value) {
                if(capability == CustomCapabilities.FrameWidth) {
                    this.Width = value;
                } else if(capability == CustomCapabilities.FrameHeight) {
                    this.Height = value;
                } else if(capability == CustomCapabilities.FrameBpp) {
                    this.Bpp = value;
                } else {
                    throw new NotSupportedException(capability.ToString());
                }
            }
        }
    }
}
