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
 */
using System;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Text;
using Saraff.Twain.DS.Extensions;

namespace Saraff.Twain.DS.DirectX.Core {

    internal sealed class _LogService : Component, ILog {
        private const long _maxLogSize=5*1024*1024;
        private static readonly object _sync = new object();
        private readonly string _logDirectory;

        public _LogService() {
            this._logDirectory=Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "SARAFF",
                typeof(MediaDataSource).GUID.ToString("D"),
                "logs");
        }

        public void Write(Exception ex) {
            if(ex==null) {
                return;
            }
            var _message=new StringBuilder();
            for(var _ex=ex; _ex!=null; _ex=_ex.InnerException) {
                _message.AppendLine($"{_ex.GetType().FullName}: {_ex.Message}");
                if(_ex is DataSourceException _dsException) {
                    _message.AppendLine($"ReturnCode={_dsException.ReturnCode}; ConditionCode={_dsException.ConditionCode}");
                }
                if(!string.IsNullOrEmpty(_ex.StackTrace)) {
                    _message.AppendLine(_ex.StackTrace);
                }
                _message.AppendLine();
            }
            this.Write(_message.ToString(), LogLevel.Error);
        }

        public void Write(string message, LogLevel level = LogLevel.None) {
            if(string.IsNullOrEmpty(message)) {
                return;
            }
            lock(_sync) {
                try {
                    Directory.CreateDirectory(this._logDirectory);
                    var _file=Path.Combine(this._logDirectory, $"{DateTime.Now.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}.log");
                    this.RotateIfNeeded(_file);
                    var _line=$"{DateTime.Now.ToString("O", CultureInfo.InvariantCulture)} [{level}] {message}{Environment.NewLine}";
                    File.AppendAllText(_file, _line, Encoding.UTF8);
                } catch {
                    // Logging must never break the Data Source.
                }
            }
        }

        private void RotateIfNeeded(string file) {
            try {
                var _info=new FileInfo(file);
                if(!_info.Exists || _info.Length<_maxLogSize) {
                    return;
                }
                var _archive=$"{file}.{DateTime.Now.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)}.bak";
                File.Move(file, _archive);
                this.CleanupArchives();
            } catch {
                // Ignore logging hygiene failures.
            }
        }

        private void CleanupArchives() {
            try {
                var _cutoff=DateTime.Now.AddDays(-30);
                foreach(var _file in Directory.GetFiles(this._logDirectory, "*.bak")) {
                    if(File.GetLastWriteTime(_file)<_cutoff) {
                        File.Delete(_file);
                    }
                }
            } catch {
                // Ignore logging hygiene failures.
            }
        }
    }
}
