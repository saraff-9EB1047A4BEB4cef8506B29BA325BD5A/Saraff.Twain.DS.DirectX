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
using System.Linq;
using Saraff.Twain;

namespace Saraff.Twain.CapSample.Core {

    internal sealed class Twain32CapabilityAccessor : ICapabilityAccessor {

        private readonly Twain32 _twain;

        public Twain32CapabilityAccessor(Twain32 twain) {
            this._twain = twain ?? throw new ArgumentNullException(nameof(twain));
        }

        public IReadOnlyList<int> GetEnum(TwCap capability) {
            var _value = this._twain.GetCap(capability);
            if(_value is Twain32.Enumeration _enumeration) {
                var _items = new int[_enumeration.Count];
                for(var i = 0; i < _enumeration.Count; i++) {
                    _items[i] = Convert.ToInt32(_enumeration[i]);
                }
                return _items;
            }
            if(_value is object[] _array) {
                return _array.Select(Convert.ToInt32).ToArray();
            }
            if(_value is Twain32.Range _range) {
                var _min = Convert.ToInt32(_range.MinValue);
                var _max = Convert.ToInt32(_range.MaxValue);
                var _step = Math.Max(1, Convert.ToInt32(_range.StepSize));
                var _items = new List<int>();
                for(var _item = _min; _item <= _max; _item += _step) {
                    _items.Add(_item);
                }
                return _items;
            }
            if(_value == null) {
                return Array.Empty<int>();
            }
            if(_value is string) {
                return new[] { Convert.ToInt32(_value) };
            }
            if(_value is System.Collections.IEnumerable _enumerable) {
                return _enumerable.Cast<object>().Select(Convert.ToInt32).ToArray();
            }
            return new[] { Convert.ToInt32(_value) };
        }

        public int GetCurrent(TwCap capability) => Convert.ToInt32(this._twain.GetCurrentCap(capability));

        public void Set(TwCap capability, int value) => this._twain.SetCap(capability, value);
    }
}
