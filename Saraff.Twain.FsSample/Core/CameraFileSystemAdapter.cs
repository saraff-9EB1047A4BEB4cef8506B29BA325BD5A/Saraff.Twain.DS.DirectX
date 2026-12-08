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
using Saraff.Twain;

namespace Saraff.Twain.FsSample.Core {

    internal sealed class CameraFileSystemAdapter : ICameraFileSystem {

        private readonly Twain32 _twain;

        public CameraFileSystemAdapter(Twain32 twain) {
            this._twain = twain ?? throw new ArgumentNullException(nameof(twain));
        }

        public bool IsSupported => this._twain.FileSystem.IsSupported;

        public string ChangeDirectory(string path) {
            try {
                return this._twain.FileSystem.ChangeDirectory(path);
            } catch(TwainException _ex) {
                throw new CameraFileSystemException(_ex.Message, _ex, _ex.ConditionCode, _ex.ReturnCode);
            }
        }

        public IReadOnlyList<CameraItem> GetCameras() {
            try {
                var _entries = this._twain.FileSystem.GetCameras();
                var _cameras = new List<CameraItem>(_entries.Count);
                foreach(var _entry in _entries) {
                    _cameras.Add(CameraFileSystemAdapter._ToCameraItem(_entry));
                }
                return _cameras.AsReadOnly();
            } catch(TwainException _ex) {
                throw new CameraFileSystemException(_ex.Message, _ex, _ex.ConditionCode, _ex.ReturnCode);
            }
        }

        public IReadOnlyList<CameraItem> GetEntries() {
            try {
                var _entries = this._twain.FileSystem.GetEntries();
                var _items = new List<CameraItem>(_entries.Count);
                foreach(var _entry in _entries) {
                    _items.Add(CameraFileSystemAdapter._ToCameraItem(_entry));
                }
                return _items.AsReadOnly();
            } catch(TwainException _ex) {
                throw new CameraFileSystemException(_ex.Message, _ex, _ex.ConditionCode, _ex.ReturnCode);
            }
        }

        public CameraItem GetInfo(string path) {
            try {
                return CameraFileSystemAdapter._ToCameraItem(this._twain.FileSystem.GetInfo(path));
            } catch(TwainException _ex) {
                throw new CameraFileSystemException(_ex.Message, _ex, _ex.ConditionCode, _ex.ReturnCode);
            }
        }

        private static CameraItem _ToCameraItem(TwainFileSystemEntry entry) => new CameraItem(
            entry.Path,
            entry.FileType,
            entry.DeviceGroupMask,
            entry.NumberOfFiles,
            entry.NewImageSize,
            entry.FreeSpace);
    }
}
