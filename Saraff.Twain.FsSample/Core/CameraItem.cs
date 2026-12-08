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
using Saraff.Twain;

namespace Saraff.Twain.FsSample.Core {

    internal sealed class CameraItem {

        public CameraItem(
            string path,
            TwainFileType fileType,
            uint deviceGroupMask,
            uint numberOfFiles,
            int newImageSize,
            uint freeSpace) {
            this.Path = path ?? throw new ArgumentNullException(nameof(path));
            this.FileType = fileType;
            this.DeviceGroupMask = deviceGroupMask;
            this.NumberOfFiles = numberOfFiles;
            this.NewImageSize = newImageSize;
            this.FreeSpace = freeSpace;
        }

        public string Path { get; }

        public TwainFileType FileType { get; }

        public bool UseSnapshot => this.FileType == TwainFileType.Camera;

        public uint DeviceGroupMask { get; }

        public uint NumberOfFiles { get; }

        public int NewImageSize { get; }

        public uint FreeSpace { get; }

        public override string ToString() => this.Path;
    }
}
