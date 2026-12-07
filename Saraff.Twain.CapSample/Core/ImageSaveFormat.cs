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
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace Saraff.Twain.CapSample.Core {

    internal sealed class ImageSaveFormat {

        private static readonly ImageSaveFormat _jpeg = new ImageSaveFormat(
            "JPEG image",
            ".jpg",
            "*.jpg;*.jpeg",
            ImageFormat.Jpeg,
            ".jpg",
            ".jpeg");

        private static readonly ImageSaveFormat _png = new ImageSaveFormat(
            "PNG image",
            ".png",
            "*.png",
            ImageFormat.Png,
            ".png");

        private static readonly ImageSaveFormat _bmp = new ImageSaveFormat(
            "BMP image",
            ".bmp",
            "*.bmp",
            ImageFormat.Bmp,
            ".bmp");

        private static readonly ImageSaveFormat _tiff = new ImageSaveFormat(
            "TIFF image",
            ".tif",
            "*.tif;*.tiff",
            ImageFormat.Tiff,
            ".tif",
            ".tiff");

        private ImageSaveFormat(
            string description,
            string extension,
            string filterPattern,
            ImageFormat format,
            params string[] extensions) {
            this.Description = description;
            this.Extension = extension;
            this.FilterPattern = filterPattern;
            this.Format = format;
            this.Extensions = extensions;
        }

        public string Description { get; }

        public string Extension { get; }

        public string FilterPattern { get; }

        public ImageFormat Format { get; }

        public IReadOnlyList<string> Extensions { get; }

        public static IReadOnlyList<ImageSaveFormat> All { get; } =
            new[] { _jpeg, _png, _bmp, _tiff };

        public static string CreateFilter() =>
            string.Join("|", All.Select(_format => $"{_format.Description} ({_format.FilterPattern})|{_format.FilterPattern}"))
            + "|All files (*.*)|*.*";

        public static bool TryFromFileName(string fileName, out ImageSaveFormat format) {
            var _extension = Path.GetExtension(fileName);
            if(!string.IsNullOrEmpty(_extension)) {
                foreach(var _candidate in All) {
                    if(_candidate.Extensions.Contains(_extension, StringComparer.OrdinalIgnoreCase)) {
                        format = _candidate;
                        return true;
                    }
                }
            }

            format = null;
            return false;
        }

        public static ImageSaveFormat FromFilterIndex(int filterIndex) {
            if(filterIndex >= 1 && filterIndex <= All.Count) {
                return All[filterIndex - 1];
            }
            return _jpeg;
        }
    }
}
