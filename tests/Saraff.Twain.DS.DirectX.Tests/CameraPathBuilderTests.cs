using System;
using System.Collections.Generic;
using System.Linq;
using Saraff.Twain.DS.DirectX.FileSystem;
using Xunit;

namespace Saraff.Twain.DS.DirectX.Tests {

    public sealed class CameraPathBuilderTests {

        [Fact]
        public void BuildPathsKeepsReadableNames() {
            Assert.Equal(new[] { "/HD Webcam" }, CameraPathBuilder.BuildPaths(new[] { "HD Webcam" }));
            Assert.Equal(new[] { "/HD Webcam" }, CameraPathBuilder.BuildPaths(new[] { "  HD   Webcam  " }));
        }

        [Fact]
        public void BuildPathsReplacesInvalidCharacters() {
            Assert.Equal(new[] { "/a_b_c_d" }, CameraPathBuilder.BuildPaths(new[] { "a/b\\c:d" }));
            Assert.Equal(new[] { "/Cam_ra" }, CameraPathBuilder.BuildPaths(new[] { "Cam\u0001\u00e9ra" }));
        }

        [Fact]
        public void BuildPathsMakesDuplicateNamesUnique() {
            var _paths=CameraPathBuilder.BuildPaths(new[] { "Camera", "Camera", "camera" });

            Assert.Equal(new[] { "/Camera", "/Camera (2)", "/camera (3)" }, _paths);
            Assert.Equal(_paths.Count, new HashSet<string>(_paths, StringComparer.OrdinalIgnoreCase).Count);
        }

        [Fact]
        public void BuildPathsUsesFallbackForEmptyAndDotNames() {
            var _paths=CameraPathBuilder.BuildPaths(new[] { "", ".", "..", "   " });

            Assert.Equal(new[] { "/Camera", "/Camera (2)", "/Camera (3)", "/Camera (4)" }, _paths);
        }

        [Fact]
        public void BuildPathsUsesFallbackForNonAsciiOnlyNames() {
            Assert.Equal(new[] { "/Camera" }, CameraPathBuilder.BuildPaths(new[] { "Камера" }));
        }

        [Fact]
        public void BuildPathsKeepsLongPathsWithinTwainLimit() {
            var _name=new string('a', 300);
            var _paths=CameraPathBuilder.BuildPaths(new[] { _name, _name });

            Assert.All(_paths, x => Assert.True(x.Length<=255));
            Assert.NotEqual(_paths[0], _paths[1]);
        }

        [Fact]
        public void BuildPathsReturnsOneUniquePathPerDevice() {
            var _names=Enumerable.Range(0, 20).Select(x => "Camera "+x).ToArray();
            var _paths=CameraPathBuilder.BuildPaths(_names);

            Assert.Equal(_names.Length, _paths.Count);
            Assert.Equal(_paths.Count, new HashSet<string>(_paths, StringComparer.OrdinalIgnoreCase).Count);
        }
    }
}
