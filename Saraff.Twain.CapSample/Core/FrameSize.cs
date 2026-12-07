/*  This file is part of the Saraff DirectX DS.
 *
 *  The Saraff DirectX DS is free software: you can redistribute it and/or modify
 *  it under the terms of the GNU General Public License as published by
 *  the Free Software Foundation, either version 3 of the License, or
 *  (at your option) any later version.
 *
 *  The Saraff DirectX DS is distributed in the hope that it will be useful,
 *  but WITHOUT ANY WARRANTY; without even the implied warranty of
 *  MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 *  GNU General Public License for more details.
 *
 *  You should have received a copy of the GNU General Public License
 *  along with the Saraff DirectX DS.  If not, see <https://www.gnu.org/licenses/>.
 *
 * Этот файл — часть Saraff DirectX DS.
 *
 * Saraff DirectX DS - свободная программа: вы можете перераспространять ее и/или
 * изменять ее на условиях Стандартной общественной лицензии GNU в том виде,
 * в каком она была опубликована Фондом свободного программного обеспечения;
 * либо версии 3 лицензии, либо (по вашему выбору) любой более поздней
 * версии.
 *
 * Saraff DirectX DS распространяется в надежде, что она будет полезной,
 * но БЕЗО ВСЯКИХ ГАРАНТИЙ; даже без неявной гарантии ТОВАРНОГО ВИДА
 * или ПРИГОДНОСТИ ДЛЯ ОПРЕДЕЛЕННЫХ ЦЕЛЕЙ. Подробнее см. в Стандартной
 * общественной лицензии GNU.
 *
 * Вы должны были получить копию Стандартной общественной лицензии GNU
 * вместе с этой программой. Если это не так, см. <https://www.gnu.org/licenses/>.
 */
using System;

namespace Saraff.Twain.CapSample.Core {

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
