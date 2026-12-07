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
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using Saraff.Twain.CapSample.Core;
using Saraff.Twain.CapSample.Logging;

namespace Saraff.Twain.CapSample {

    internal sealed partial class Form1 : Form {

        private readonly ISampleLog _log;
        private readonly TwainSession _session;
        private readonly StatusStrip _statusStrip = new StatusStrip();
        private readonly ToolStripStatusLabel _dsStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _deviceStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _frameStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _runningStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _messageStatus = new ToolStripStatusLabel();
        private readonly Timer _acquireWatchdog = new Timer { Interval = 30000 };
        private bool _suppressSelection;
        private bool _isAcquiring;
        private bool _isDirectXDataSource;
        private bool _hasFrameSizes;

        public Form1() {
            this.InitializeComponent();
            this._InitializeStatusStrip();
            this._InitializeTitle();

            this._log = new SampleLog(this._PostStatus);
            this._session = new TwainSession(this.twain32, this._log);

            this.twain32.AcquireError += this._AcquireError;
            this.twain32.AcquireCompleted += this._AcquireCompleted;
            this.twain32.EndXfer += this._EndXfer;
            this.dsToolStripComboBox.SelectedIndexChanged += this._DsSelectedIndexChanged;
            this.deviceToolStripComboBox.SelectedIndexChanged += this._DeviceSelectedIndexChanged;
            this._acquireWatchdog.Tick += this._AcquireWatchdogTick;
            this.FormClosed += this._FormClosed;
        }

        protected override void OnLoad(EventArgs e) {
            base.OnLoad(e);
            this._Run("Load", () => {
                if(!this._session.OpenDsm()) {
                    return;
                }
                if(this._PopulateSources()) {
                    this._LoadCaps();
                }
            });
        }

        private void _InitializeTitle() {
#if NET8_0_OR_GREATER
            const string _tfm = "net8";
#else
            const string _tfm = "net48";
#endif
            this.Text = $"Saraff.Twain.CapSample — {_tfm} {(Environment.Is64BitProcess ? "x64" : "x86")}";
        }

        private void _InitializeStatusStrip() {
            this._dsStatus.AutoSize = false;
            this._dsStatus.Width = 200;
            this._dsStatus.Text = "DS: -";

            this._deviceStatus.AutoSize = false;
            this._deviceStatus.Width = 200;
            this._deviceStatus.Text = "Device: -";

            this._frameStatus.AutoSize = false;
            this._frameStatus.Width = 150;
            this._frameStatus.Text = "Frame: -";

            this._runningStatus.AutoSize = false;
            this._runningStatus.Width = 100;
            this._runningStatus.Text = "Running: -";

            this._messageStatus.Spring = true;
            this._messageStatus.TextAlign = ContentAlignment.MiddleLeft;
            this._messageStatus.Text = "Ready.";

            this._statusStrip.Dock = DockStyle.Bottom;
            this._statusStrip.Items.AddRange(new ToolStripItem[] {
                this._dsStatus,
                this._deviceStatus,
                this._frameStatus,
                this._runningStatus,
                this._messageStatus
            });
            this.Controls.Add(this._statusStrip);
        }

        private bool _PopulateSources(int? preferredIndex = null) {
            this.dsToolStripComboBox.Items.Clear();
            if(this._session.SourceCount == 0) {
                this._dsStatus.Text = "DS: none";
                this._log.Warn("No TWAIN data sources found.");
                return false;
            }

            for(var i = 0; i < this._session.SourceCount; i++) {
                this.dsToolStripComboBox.Items.Add(this._session.GetSourceName(i));
            }

            var _defaultIndex = preferredIndex ?? this._session.DefaultSourceIndex;
            if(_defaultIndex < 0 || _defaultIndex >= this._session.SourceCount) {
                _defaultIndex = 0;
            }

            this._suppressSelection = true;
            try {
                this.dsToolStripComboBox.SelectedIndex = _defaultIndex;
            } finally {
                this._suppressSelection = false;
            }

            this._dsStatus.Text = $"DS: {this.dsToolStripComboBox.SelectedItem}";
            return true;
        }

        private void _LoadCaps() {
            this._ResetCapabilityUi();

            if(this.dsToolStripComboBox.SelectedIndex < 0) {
                this._log.Warn("No data source is selected.");
                return;
            }
            if(!this._session.OpenSource()) {
                return;
            }

            this._isDirectXDataSource = this._session.IsDirectXDataSource();
            this.deviceToolStripComboBox.Visible = this._isDirectXDataSource;
            this.sizeToolStripDropDownButton.Visible = this._isDirectXDataSource;

            if(!this._isDirectXDataSource) {
                this._messageStatus.Text = "Custom capabilities are not supported by the selected data source.";
                return;
            }

            var _devices = this._session.GetVideoDevices();
            foreach(var _device in _devices) {
                this.deviceToolStripComboBox.Items.Add(_device);
            }

            if(_devices.Count == 0) {
                this.deviceToolStripComboBox.Visible = false;
                this.sizeToolStripDropDownButton.Visible = false;
                this._deviceStatus.Text = "Device: none";
                this._frameStatus.Text = "Frame: n/a";
                this._log.Warn("The data source reported no video devices.");
                return;
            }

            var _currentIndex = 0;
            try {
                _currentIndex = this._session.GetCurrentVideoDeviceIndex();
            } catch(Exception _ex) {
                this._log.Warn($"Cannot read the current video device: {_ex.Message}");
            }
            if(_currentIndex < 0 || _currentIndex >= _devices.Count) {
                _currentIndex = 0;
            }

            this._suppressSelection = true;
            try {
                this.deviceToolStripComboBox.SelectedIndex = _currentIndex;
            } finally {
                this._suppressSelection = false;
            }

            this._UpdateDeviceStatus();
            this._log.Info($"Video devices: {_devices.Count}; current index: {_currentIndex}.");

            if(this._LoadFrameSizes()) {
                this._UpdateRunningStatus();
                return;
            }

            var _originalIndex = this.deviceToolStripComboBox.SelectedIndex;
            for(var i = 0; i < _devices.Count; i++) {
                if(i == _originalIndex) {
                    continue;
                }

                try {
                    this._suppressSelection = true;
                    try {
                        this.deviceToolStripComboBox.SelectedIndex = i;
                    } finally {
                        this._suppressSelection = false;
                    }
                    this._session.SelectVideoDevice(_devices[i]);
                    this._UpdateDeviceStatus();
                    this._log.Info($"Probing video device '{_devices[i]}'.");
                    if(this._LoadFrameSizes()) {
                        this._UpdateRunningStatus();
                        return;
                    }
                } catch(Exception _ex) {
                    this._log.Warn($"Cannot select video device '{_devices[i]}': {_ex.Message}");
                }
            }

            this._suppressSelection = true;
            try {
                this.deviceToolStripComboBox.SelectedIndex = _originalIndex;
            } finally {
                this._suppressSelection = false;
            }
            try {
                this._session.SelectVideoDevice(_devices[_originalIndex]);
            } catch(Exception _ex) {
                this._log.Warn($"Cannot restore video device '{_devices[_originalIndex]}': {_ex.Message}");
            }
            this._UpdateDeviceStatus();
            this._LoadFrameSizes();
            this._UpdateRunningStatus();
        }

        private bool _LoadFrameSizes() {
            if(!this.sizeToolStripDropDownButton.Visible) {
                this._hasFrameSizes = false;
                return false;
            }

            this.sizeToolStripDropDownButton.DropDownItems.Clear();

            FrameSizeCatalog _catalog;
            try {
                _catalog = this._session.CreateFrameSizeCatalog();
            } catch(Exception _ex) {
                this._hasFrameSizes = false;
                this._frameStatus.Text = "Frame: error";
                this._log.Error(_ex, "Load frame sizes");
                return false;
            }

            if(_catalog.IsEmpty) {
                this._hasFrameSizes = false;
                this._frameStatus.Text = "Frame: n/a";
                this._log.Warn("The selected video device reported no frame sizes.");
                return false;
            }

            foreach(var _widthGroup in _catalog.Items.GroupBy(_item => _item.Width)) {
                var _widthItem = new ToolStripMenuItem(_widthGroup.Key.ToString());
                foreach(var _heightGroup in _widthGroup.GroupBy(_item => _item.Height)) {
                    var _heightItem = new ToolStripMenuItem(_heightGroup.Key.ToString());
                    foreach(var _frameSize in _heightGroup) {
                        var _bppItem = new ToolStripMenuItem(_frameSize.Bpp.ToString()) {
                            Tag = _frameSize
                        };
                        _bppItem.Click += this._FrameSizeClick;
                        _heightItem.DropDownItems.Add(_bppItem);
                    }
                    _widthItem.DropDownItems.Add(_heightItem);
                }
                this.sizeToolStripDropDownButton.DropDownItems.Add(_widthItem);
            }

            this._hasFrameSizes = true;
            this._UpdateFrameStatus();
            return true;
        }

        private void _ResetCapabilityUi() {
            this._isDirectXDataSource = false;
            this._hasFrameSizes = false;
            this._suppressSelection = true;
            try {
                this.deviceToolStripComboBox.Items.Clear();
                this.sizeToolStripDropDownButton.DropDownItems.Clear();
                this.sizeToolStripDropDownButton.Text = "WxH@BPP";
                this.deviceToolStripComboBox.Visible = false;
                this.sizeToolStripDropDownButton.Visible = false;
            } finally {
                this._suppressSelection = false;
            }
            this._deviceStatus.Text = "Device: -";
            this._frameStatus.Text = "Frame: -";
            this._runningStatus.Text = "Running: -";
        }

        private void _FrameSizeClick(object sender, EventArgs e) {
            if(!(sender is ToolStripItem _item) || !(_item.Tag is FrameSize _frameSize)) {
                return;
            }

            this._Run("Apply frame size", () => {
                this._session.ApplyFrameSize(_frameSize);
                this._UpdateFrameStatus();
                this._UpdateRunningStatus();
                this._log.Info($"Frame size set to {_frameSize}.");
            });
        }

        private void _DsSelectedIndexChanged(object sender, EventArgs e) {
            if(this._suppressSelection || this._isAcquiring) {
                return;
            }

            var _index = this.dsToolStripComboBox.SelectedIndex;
            if(_index < 0) {
                return;
            }

            this._Run("Select data source", () => {
                this._session.CloseSource();
                this._session.SelectSource(_index);
                this._dsStatus.Text = $"DS: {this.dsToolStripComboBox.SelectedItem}";
                this._LoadCaps();
            });
        }

        private void _DeviceSelectedIndexChanged(object sender, EventArgs e) {
            if(this._suppressSelection || this._isAcquiring) {
                return;
            }

            if(!(this.deviceToolStripComboBox.SelectedItem is string _device)) {
                return;
            }

            this._Run("Select video device", () => {
                this._session.SelectVideoDevice(_device);
                this._UpdateDeviceStatus();
                this._LoadFrameSizes();
                this._UpdateRunningStatus();
                this._log.Info($"Video device set to {_device}.");
            });
        }

        private void _AcquireClick(object sender, EventArgs e) {
            if(this._isAcquiring) {
                this._CancelAcquire();
                return;
            }

            if(this._isDirectXDataSource && !this._hasFrameSizes) {
                this._log.Warn("Acquire is unavailable because the selected video device reported no frame sizes.");
                MessageBox.Show(
                    this,
                    "The selected video device has no available frame sizes. Select another device or check the camera/DS configuration.",
                    "Acquire unavailable",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            this._SetAcquiringState(true);
            this._messageStatus.Text = "Acquire started. Press the camera shutter button or click Cancel.";
            this._log.Info("Acquire requested.");

            try {
                this._session.Acquire();
                this._log.Info("Acquire: data source enabled.");
            } catch(Exception _ex) {
                this._CompleteAcquire();
                this._log.Error(_ex, "Acquire");
            }
        }

        private void _CancelAcquire() {
            var _sourceIndex = this.dsToolStripComboBox.SelectedIndex;
            this._log.Info("Cancel acquisition requested.");
            this._Run("Cancel acquire", () => {
                this._session.CancelAcquire();
                this._CompleteAcquire();
                if(!this._session.OpenDsm()) {
                    return;
                }
                if(this._PopulateSources(_sourceIndex)) {
                    this._LoadCaps();
                }
                this._log.Info("Cancel acquisition completed.");
            });
        }

        private void _EndXfer(object sender, Twain32.EndXferEventArgs e) {
            var _image = e.Image;
            var _posted = this._Post(() => {
                if(_image == null) {
                    this._log.Warn("EndXfer received no image.");
                    this._CompleteAcquire();
                    return;
                }

                var _previous = this.pictureBox1.Image;
                this.pictureBox1.Image = _image;
                _previous?.Dispose();
                this.saveToolStripButton.Enabled = true;
                this._log.Info($"Snapshot received: {_image.Width} x {_image.Height}.");
                this._CompleteAcquire();
                this._UpdateRunningStatus();
            });

            if(!_posted) {
                _image?.Dispose();
            }
        }

        private void _AcquireError(object sender, Twain32.AcquireErrorEventArgs e) {
            this._Post(() => {
                this._CompleteAcquire();
                this._log.Error(e.Exception, "Acquire error event");
                MessageBox.Show(
                    this,
                    e.Exception?.Message ?? "Unknown acquire error.",
                    "Acquire error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            });
        }

        private void _AcquireCompleted(object sender, EventArgs e) => this._Post(() => {
            this._log.Info("Acquire completed event.");
            this._CompleteAcquire();
        });

        private void _CompleteAcquire() => this._SetAcquiringState(false);

        private void _SetAcquiringState(bool acquiring) {
            this._isAcquiring = acquiring;
            this.acquireToolStripButton.Text = acquiring ? "Cancel" : "Acquire";
            this.acquireToolStripButton.ToolTipText = acquiring
                ? "Cancel acquisition"
                : "Acquire, then press the camera shutter button";
            this.dsToolStripComboBox.Enabled = !acquiring;
            this.deviceToolStripComboBox.Enabled = !acquiring;
            this.sizeToolStripDropDownButton.Enabled = !acquiring;
            this._acquireWatchdog.Stop();
            if(acquiring) {
                this._acquireWatchdog.Start();
            }
        }

        private void _AcquireWatchdogTick(object sender, EventArgs e) {
            this._acquireWatchdog.Stop();
            if(!this._isAcquiring) {
                return;
            }

            this._log.Warn("Acquire timed out waiting for an image.");
            this._CancelAcquire();
            MessageBox.Show(
                this,
                "No image was received from the data source within 30 seconds. Acquisition was canceled. Check the camera and the selected DS variant.",
                "Acquire timeout",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
        }

        private void _SaveClick(object sender, EventArgs e) {
            if(this.pictureBox1.Image == null) {
                this._log.Warn("There is no snapshot to save.");
                return;
            }

            this.saveFileDialog1.Filter = ImageSaveFormat.CreateFilter();
            this.saveFileDialog1.FilterIndex = 1;
            this.saveFileDialog1.AddExtension = true;
            this.saveFileDialog1.FileName = $"snapshot-{DateTime.Now:yyyyMMdd-HHmmss}";
            if(this.saveFileDialog1.ShowDialog(this) != DialogResult.OK) {
                return;
            }

            var _fileName = this.saveFileDialog1.FileName;
            if(!Path.HasExtension(_fileName)) {
                _fileName += ImageSaveFormat.FromFilterIndex(this.saveFileDialog1.FilterIndex).Extension;
            }
            if(!ImageSaveFormat.TryFromFileName(_fileName, out var _format)) {
                MessageBox.Show(
                    this,
                    "Unsupported image extension. Choose .jpg, .jpeg, .png, .bmp, .tif or .tiff.",
                    "Save snapshot",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            this._Run("Save snapshot", () => {
                this.pictureBox1.Image.Save(_fileName, _format.Format);
                this._log.Info($"Snapshot saved to {_fileName}.");
            });
        }

        private void _UpdateDeviceStatus() {
            this._deviceStatus.Text = this.deviceToolStripComboBox.SelectedItem is string _device
                ? $"Device: {_device}"
                : "Device: -";
        }

        private void _UpdateFrameStatus() {
            try {
                var _frameSize = this._session.GetCurrentFrameSize();
                this.sizeToolStripDropDownButton.Text = _frameSize.ToString();
                this._frameStatus.Text = $"Frame: {_frameSize}";
            } catch(Exception _ex) {
                this.sizeToolStripDropDownButton.Text = "WxH@BPP";
                this._frameStatus.Text = "Frame: ?";
                this._log.Warn($"Cannot read current frame size: {_ex.Message}");
            }
        }

        private void _UpdateRunningStatus() {
            try {
                this._runningStatus.Text = $"Running: {(this._session.GetIsRunning() ? "yes" : "no")}";
            } catch(Exception _ex) {
                this._runningStatus.Text = "Running: ?";
                this._log.Warn($"Cannot read IsRunning: {_ex.Message}");
            }
        }

        private void _PostStatus(string message) {
            if(this.IsDisposed) {
                return;
            }
            if(this.InvokeRequired) {
                try {
                    if(this.IsHandleCreated) {
                        this.BeginInvoke(new Action<string>(this._PostStatus), message);
                    }
                } catch(ObjectDisposedException) {
                } catch(InvalidOperationException) {
                }
                return;
            }
            this._messageStatus.Text = message;
        }

        private bool _Post(Action action) {
            if(this.IsDisposed || !this.IsHandleCreated) {
                return false;
            }
            if(this.InvokeRequired) {
                try {
                    this.BeginInvoke(action);
                    return true;
                } catch(ObjectDisposedException) {
                    return false;
                } catch(InvalidOperationException) {
                    return false;
                }
            }
            action();
            return true;
        }

        private void _Run(string context, Action action) {
            try {
                action();
            } catch(Exception _ex) {
                this._log.Error(_ex, context);
            }
        }

        private void _FormClosed(object sender, FormClosedEventArgs e) {
            this.twain32.AcquireError -= this._AcquireError;
            this.twain32.AcquireCompleted -= this._AcquireCompleted;
            this.twain32.EndXfer -= this._EndXfer;
            this.dsToolStripComboBox.SelectedIndexChanged -= this._DsSelectedIndexChanged;
            this.deviceToolStripComboBox.SelectedIndexChanged -= this._DeviceSelectedIndexChanged;
            this._acquireWatchdog.Tick -= this._AcquireWatchdogTick;
            this._acquireWatchdog.Stop();
            this._acquireWatchdog.Dispose();

            this._session.CloseSource();
            this._session.Dispose();

            var _image = this.pictureBox1.Image;
            this.pictureBox1.Image = null;
            _image?.Dispose();
        }
    }
}
