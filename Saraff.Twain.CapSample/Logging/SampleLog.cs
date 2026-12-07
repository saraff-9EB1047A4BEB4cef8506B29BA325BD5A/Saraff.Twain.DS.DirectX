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
using System.Diagnostics;
using System.IO;

namespace Saraff.Twain.CapSample.Logging {

    internal sealed class SampleLog : ISampleLog {

        private static readonly object _fileSync = new object();
        private static readonly string _filePath = Path.Combine(
            Path.GetTempPath(),
            "Saraff.Twain.CapSample.log");

        private readonly Action<string> _sink;

        public SampleLog(Action<string> sink) {
            this._sink = sink;
        }

        public void Info(string message) => this._Write("INFO", message, null);

        public void Warn(string message) => this._Write("WARN", message, null);

        public void Error(Exception exception, string context) => this._Write(
            "ERROR",
            $"{context}: {exception?.GetType().Name}: {exception?.Message}",
            exception);

        private void _Write(string level, string message, Exception exception) {
            var _line = $"{DateTime.Now:HH:mm:ss.fff} [{level}] {message}";
            if(exception == null) {
                Trace.WriteLine(_line);
            } else {
                Trace.TraceError($"{_line}{Environment.NewLine}{exception}");
            }
            try {
                lock(_fileSync) {
                    File.AppendAllText(
                        _filePath,
                        exception == null
                            ? _line + Environment.NewLine
                            : _line + Environment.NewLine + exception + Environment.NewLine);
                }
            } catch(Exception _ex) {
                Trace.TraceWarning($"Sample log file write failed: {_ex.Message}");
            }
            try {
                this._sink?.Invoke(_line);
            } catch(Exception _ex) {
                Trace.TraceWarning($"Sample log sink failed: {_ex.Message}");
            }
        }
    }
}
