/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 */
using System;

namespace Saraff.Twain.FsSample.Core {

    internal readonly struct FrameSize : IEquatable<FrameSize> {

        public FrameSize(int width, int height, int bpp) {
            this.Width = width;
            this.Height = height;
            this.Bpp = bpp;
        }

        public int Width { get; }

        public int Height { get; }

        public int Bpp { get; }

        public bool Equals(FrameSize other) =>
            this.Width == other.Width && this.Height == other.Height && this.Bpp == other.Bpp;

        public override bool Equals(object obj) => obj is FrameSize _other && this.Equals(_other);

        public override int GetHashCode() {
            unchecked {
                return ((this.Width * 397) ^ this.Height) * 397 ^ this.Bpp;
            }
        }

        public static bool operator ==(FrameSize left, FrameSize right) => left.Equals(right);

        public static bool operator !=(FrameSize left, FrameSize right) => !left.Equals(right);

        public override string ToString() => $"{this.Width} x {this.Height} @ {this.Bpp}";
    }
}
