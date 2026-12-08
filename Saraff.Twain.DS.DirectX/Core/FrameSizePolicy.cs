/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using Saraff.Twain.DS.DirectShow;

namespace Saraff.Twain.DS.DirectX.Core {

    internal static class FrameSizePolicy {

        private static readonly VideoCapabilities[] _empty = new VideoCapabilities[0];

        public static bool IsSnapshotActive(bool useSnapshot, bool snapshotSupported) =>
            useSnapshot && snapshotSupported;

        public static VideoCapabilities[] SelectActive(
            bool useSnapshot,
            bool snapshotSupported,
            VideoCapabilities[] snapshotCapabilities,
            VideoCapabilities[] videoCapabilities) =>
            IsSnapshotActive(useSnapshot, snapshotSupported)
                ? snapshotCapabilities ?? _empty
                : videoCapabilities ?? _empty;

        public static IReadOnlyList<int> GetWidths(VideoCapabilities[] capabilities) =>
            (capabilities ?? _empty)
                .Select(x => x.FrameSize.Width)
                .Distinct()
                .OrderByDescending(x => x)
                .ToList();

        public static IReadOnlyList<int> GetHeights(VideoCapabilities[] capabilities, int width) =>
            (capabilities ?? _empty)
                .Where(x => x.FrameSize.Width == width)
                .Select(x => x.FrameSize.Height)
                .Distinct()
                .OrderByDescending(x => x)
                .ToList();

        public static IReadOnlyList<int> GetBitCounts(VideoCapabilities[] capabilities, int width, int height) =>
            (capabilities ?? _empty)
                .Where(x => x.FrameSize.Width == width && x.FrameSize.Height == height)
                .Select(x => x.BitCount)
                .Distinct()
                .OrderByDescending(x => x)
                .ToList();

        public static VideoCapabilities Find(
            VideoCapabilities[] capabilities,
            int? width,
            int? height,
            int? bitCount) {
            var _values = (capabilities ?? _empty).AsEnumerable();

            if(width.HasValue) {
                _values = _values.Where(x => x.FrameSize.Width == width.Value);
            }
            if(height.HasValue) {
                var _withHeight = _values.Where(x => x.FrameSize.Height == height.Value).ToList();
                if(_withHeight.Count > 0) {
                    _values = _withHeight;
                }
            }
            if(bitCount.HasValue) {
                var _withBitCount = _values.Where(x => x.BitCount == bitCount.Value).ToList();
                if(_withBitCount.Count > 0) {
                    _values = _withBitCount;
                }
            }

            return _values.FirstOrDefault();
        }

        public static int IndexOf(IReadOnlyList<int> values, int value) {
            if(values == null) {
                return 0;
            }
            for(var _index = 0; _index < values.Count; _index++) {
                if(values[_index] == value) {
                    return _index;
                }
            }
            return 0;
        }

        public static VideoCapabilities MatchSize(VideoCapabilities[] capabilities, Size size) =>
            (capabilities ?? _empty).FirstOrDefault(x => x.FrameSize == size);
    }
}
