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

namespace Saraff.Twain.CapSample.Capabilities {

    internal static class CustomCapabilities {

        public const TwCap VideoDevices = (TwCap)0x9001;
        public const TwCap FrameWidth = (TwCap)0x9002;
        public const TwCap FrameHeight = (TwCap)0x9003;
        public const TwCap FrameBpp = (TwCap)0x9004;
        public const TwCap IsRunning = (TwCap)0x9005;

        public const string DataSourceGuid = "e44c2dc8-363d-4dcb-8ef1-0ffd72b54673";

        public static string NormalizeGuid(string value) {
            if(string.IsNullOrWhiteSpace(value)) {
                return string.Empty;
            }
            return value.Trim().Trim('{', '}').ToLowerInvariant();
        }
    }
}
