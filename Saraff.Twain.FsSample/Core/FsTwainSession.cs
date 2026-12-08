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
using Saraff.Twain.FsSample.Capabilities;
using Saraff.Twain.FsSample.Logging;

namespace Saraff.Twain.FsSample.Core {

    internal sealed class FsTwainSession : IDisposable {

        private readonly Twain32 _twain;
        private readonly ISampleLog _log;
        private bool _disposed;

        public FsTwainSession(Twain32 twain, ISampleLog log) {
            this._twain = twain ?? throw new ArgumentNullException(nameof(twain));
            this._log = log ?? throw new ArgumentNullException(nameof(log));
        }

        public int SourceCount => this._twain.SourcesCount;

        public string GetSourceName(int index) => this._twain.GetSourceProductName(index);

        public int DefaultSourceIndex {
            get {
                try {
                    return this._twain.GetDefaultSource();
                } catch(Exception _ex) {
                    this._log.Warn($"Default source is unavailable: {_ex.Message}");
                    return this.SourceCount > 0 ? 0 : -1;
                }
            }
        }

        public ICameraFileSystem CreateFileSystem() => new CameraFileSystemAdapter(this._twain);

        public ICapabilityAccessor CreateCapabilityAccessor() => new Twain32CapabilityAccessor(this._twain);

        public bool IsDirectXDataSource() {
            try {
                var _customInterfaceGuid = this._twain.Capabilities.CustomInterfaceGuid;
                if(!_customInterfaceGuid.IsSupported(TwQC.Get)) {
                    this._log.Info("CAP_CUSTOMINTERFACEGUID is not supported by the selected data source.");
                    return false;
                }

                var _guid = CustomCapabilities.NormalizeGuid(_customInterfaceGuid.GetCurrent());
                var _isDirectX = string.Equals(
                    _guid,
                    CustomCapabilities.DataSourceGuid,
                    StringComparison.OrdinalIgnoreCase);

                this._log.Info(_isDirectX
                    ? "DirectX data source detected."
                    : $"Custom interface GUID {_guid} does not belong to the DirectX data source.");
                return _isDirectX;
            } catch(Exception _ex) {
                this._log.Warn($"Cannot read CAP_CUSTOMINTERFACEGUID: {_ex.Message}");
                return false;
            }
        }

        public bool OpenDsm() {
            var _opened = this._twain.OpenDSM();
            if(_opened) {
                this._log.Info("Data Source Manager opened.");
            } else {
                this._log.Warn("Data Source Manager did not open.");
            }
            return _opened;
        }

        public bool OpenSource() {
            var _opened = this._twain.OpenDataSource();
            if(_opened) {
                this._log.Info("Data source opened.");
            } else {
                this._log.Warn("Data source did not open.");
            }
            return _opened;
        }

        public void SelectSource(int index) {
            if(index < 0 || index >= this.SourceCount) {
                throw new ArgumentOutOfRangeException(nameof(index), index, "No such data source.");
            }
            this._twain.SourceIndex = index;
        }

        public void CloseSource() {
            try {
                this._twain.CloseDataSource();
            } catch(Exception _ex) {
                this._log.Warn($"Close data source failed: {_ex.Message}");
            }
        }

        public void CloseDsm() {
            try {
                this._twain.CloseDSM();
            } catch(Exception _ex) {
                this._log.Warn($"Close Data Source Manager failed: {_ex.Message}");
            }
        }

        public void Acquire(bool videoMode) {
            this._twain.ShowUI=false;
            this._twain.DisableAfterAcquire=!videoMode;
            if(videoMode) {
                this._twain.SetCap(TwCap.XferCount, (short)-1);
            } else {
                this._twain.ResetCap(TwCap.XferCount);
            }
            this._twain.Acquire();
        }

        public void CancelAcquire() => this.CloseDsm();

        public void Dispose() {
            if(this._disposed) {
                return;
            }
            this._disposed = true;
            this.CloseDsm();
        }
    }
}
