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
using Saraff.Twain.CapSample.Capabilities;
using Saraff.Twain.CapSample.Logging;

namespace Saraff.Twain.CapSample.Core {

    internal sealed class FrameSizeCatalog {

        private FrameSizeCatalog(IReadOnlyList<FrameSize> items, FrameSize? selected) {
            this.Items = items;
            this.Selected = selected;
        }

        public IReadOnlyList<FrameSize> Items { get; }

        public FrameSize? Selected { get; }

        public bool IsEmpty => this.Items.Count == 0;

        public static FrameSizeCatalog Build(ICapabilityAccessor capabilities, ISampleLog log) {
            if(capabilities == null) {
                throw new ArgumentNullException(nameof(capabilities));
            }
            if(log == null) {
                throw new ArgumentNullException(nameof(log));
            }

            var _originalWidth = _TryGetCurrent(capabilities, CustomCapabilities.FrameWidth, log, "FrameWidth");
            var _originalHeight = _TryGetCurrent(capabilities, CustomCapabilities.FrameHeight, log, "FrameHeight");
            var _originalBpp = _TryGetCurrent(capabilities, CustomCapabilities.FrameBpp, log, "FrameBpp");

            var _items = new List<FrameSize>();
            var _seen = new HashSet<FrameSize>();

            var _widths = _ReadEnum(capabilities, CustomCapabilities.FrameWidth, log, "FrameWidth");
            foreach(var _width in _widths) {
                if(!_TrySet(capabilities, CustomCapabilities.FrameWidth, _width, log, "FrameWidth")) {
                    continue;
                }

                var _heights = _ReadEnum(capabilities, CustomCapabilities.FrameHeight, log, "FrameHeight");
                foreach(var _height in _heights) {
                    if(!_TrySet(capabilities, CustomCapabilities.FrameHeight, _height, log, "FrameHeight")) {
                        continue;
                    }

                    var _bpps = _ReadEnum(capabilities, CustomCapabilities.FrameBpp, log, "FrameBpp");
                    foreach(var _bpp in _bpps) {
                        var _frameSize = new FrameSize(_width, _height, _bpp);
                        if(_seen.Add(_frameSize)) {
                            _items.Add(_frameSize);
                        }
                    }
                }
            }

            var _restored = true;
            if(_originalWidth.HasValue) {
                _restored &= _TrySet(capabilities, CustomCapabilities.FrameWidth, _originalWidth.Value, log, "FrameWidth");
            } else {
                _restored = false;
            }
            if(_originalHeight.HasValue) {
                _restored &= _TrySet(capabilities, CustomCapabilities.FrameHeight, _originalHeight.Value, log, "FrameHeight");
            } else {
                _restored = false;
            }
            if(_originalBpp.HasValue) {
                _restored &= _TrySet(capabilities, CustomCapabilities.FrameBpp, _originalBpp.Value, log, "FrameBpp");
            } else {
                _restored = false;
            }

            FrameSize? _selected = null;
            if(_restored && _originalWidth.HasValue && _originalHeight.HasValue && _originalBpp.HasValue) {
                var _original = new FrameSize(_originalWidth.Value, _originalHeight.Value, _originalBpp.Value);
                if(_items.Contains(_original)) {
                    _selected = _original;
                }
            }

            if(_selected == null && _items.Count > 0) {
                _selected = _items[0];
                _TryApply(capabilities, _selected.Value, log);
            }

            if(_items.Count == 0) {
                log.Warn("The data source reported no frame sizes.");
            } else {
                log.Info($"Frame sizes: {_items.Count} combination(s).");
            }

            return new FrameSizeCatalog(_items, _selected);
        }

        private static IReadOnlyList<int> _ReadEnum(
            ICapabilityAccessor capabilities,
            TwCap capability,
            ISampleLog log,
            string name) {
            try {
                var _values = capabilities.GetEnum(capability);
                if(_values == null || _values.Count == 0) {
                    log.Warn($"{name}: no values reported.");
                    return Array.Empty<int>();
                }
                var _result = _values.Where(_value => _value > 0).Distinct().ToArray();
                if(_result.Length == 0) {
                    log.Warn($"{name}: no positive values reported.");
                }
                return _result;
            } catch(Exception _ex) {
                log.Error(_ex, $"Enumerate {name}");
                return Array.Empty<int>();
            }
        }

        private static int? _TryGetCurrent(
            ICapabilityAccessor capabilities,
            TwCap capability,
            ISampleLog log,
            string name) {
            try {
                return capabilities.GetCurrent(capability);
            } catch(Exception _ex) {
                log.Error(_ex, $"Read current {name}");
                return null;
            }
        }

        private static bool _TrySet(
            ICapabilityAccessor capabilities,
            TwCap capability,
            int value,
            ISampleLog log,
            string name) {
            try {
                capabilities.Set(capability, value);
                return true;
            } catch(Exception _ex) {
                log.Warn($"Cannot set {name} to {value}: {_ex.Message}");
                return false;
            }
        }

        private static void _TryApply(ICapabilityAccessor capabilities, FrameSize frameSize, ISampleLog log) {
            var _width = _TrySet(capabilities, CustomCapabilities.FrameWidth, frameSize.Width, log, "FrameWidth");
            var _height = _TrySet(capabilities, CustomCapabilities.FrameHeight, frameSize.Height, log, "FrameHeight");
            var _bpp = _TrySet(capabilities, CustomCapabilities.FrameBpp, frameSize.Bpp, log, "FrameBpp");
            if(!_width || !_height || !_bpp) {
                log.Warn($"Cannot apply frame size {frameSize}.");
            }
        }
    }
}
