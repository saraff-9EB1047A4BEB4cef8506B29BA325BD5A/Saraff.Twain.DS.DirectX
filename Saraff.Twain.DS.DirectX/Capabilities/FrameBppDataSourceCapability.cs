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
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using Saraff.Twain.DS.Capabilities;
using Saraff.Twain.DS.DirectX.ComponentModel;
using Saraff.Twain.DS.DirectX.Core;

namespace Saraff.Twain.DS.DirectX.Capabilities {

    [DataSourceCapability((TwCap)0x9004, TwType.Int32, SupportedOperations = TwQC.Get | TwQC.GetCurrent | TwQC.GetDefault | TwQC.Set | TwQC.Reset, Get = TwOn.Enum)]
    internal sealed class FrameBppDataSourceCapability : EnumDataSourceCapability<int> {

        #region EnumDataSourceCapability

        protected override Collection<int> CoreValues =>
            new Collection<int>(FrameSizePolicy.GetBitCounts(this.Devices.ActiveCapabilities, this.ActiveWidth, this.ActiveHeight).ToList());

        protected override int CurrentIndexCore {
            get {
                var _bitCount=this.Devices.ActiveResolution?.BitCount;
                return _bitCount.HasValue
                    ? FrameSizePolicy.IndexOf(FrameSizePolicy.GetBitCounts(this.Devices.ActiveCapabilities, this.ActiveWidth, this.ActiveHeight), _bitCount.Value)
                    : this.DefaultIndexCore;
            }
            set {
                var _capabilities=this.Devices.ActiveCapabilities;
                var _bitCounts=FrameSizePolicy.GetBitCounts(_capabilities, this.ActiveWidth, this.ActiveHeight);
                if(value<0 || value>=_bitCounts.Count) {
                    return;
                }
                var _resolution=FrameSizePolicy.Find(
                    _capabilities,
                    this.ActiveWidth,
                    this.ActiveHeight,
                    _bitCounts[value]);
                if(_resolution!=null) {
                    this.Devices.ActiveResolution=_resolution;
                }
            }
        }

        protected override int DefaultIndexCore => 0;

        #endregion

        [IoC.ServiceRequired]
        public IVideoDevices Devices { get; set; }

        private int ActiveWidth =>
            this.Devices.ActiveResolution?.FrameSize.Width
            ?? FrameSizePolicy.GetWidths(this.Devices.ActiveCapabilities).FirstOrDefault();

        private int ActiveHeight =>
            this.Devices.ActiveResolution?.FrameSize.Height
            ?? FrameSizePolicy.GetHeights(this.Devices.ActiveCapabilities, this.ActiveWidth).FirstOrDefault();
    }
}
