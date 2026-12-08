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
using System.Windows.Forms;
using Saraff.Twain.FsSample.Core;
using Saraff.Twain.FsSample.Logging;

namespace Saraff.Twain.FsSample {

    internal sealed partial class Form1 : Form {

        private readonly ISampleLog _log;
        private readonly FsTwainSession _session;
        private readonly CameraList _cameraList;
        private readonly ICapabilityAccessor _capabilities;
        private readonly StatusStrip _statusStrip = new StatusStrip();
        private readonly ToolStripStatusLabel _dsStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _cameraStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _modeStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _maskStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _filesStatus = new ToolStripStatusLabel();
        private readonly ToolStripStatusLabel _messageStatus = new ToolStripStatusLabel();
        private readonly Timer _acquireWatchdog = new Timer { Interval = 30000 };
        private FrameSizeCatalog _frameSizeCatalog;
        private bool _suppressSelection;
        private bool _suppressFrameSize;
        private bool _isAcquiring;

        public Form1() {
            this.InitializeComponent();
            this._InitializeStatusStrip();
            this._InitializeModeCombo();
            this._InitializeTitle();

            this._log = new SampleLog(this._PostStatus);
            this._session = new FsTwainSession(this.twain32, this._log);
            this._cameraList = new CameraList(this._session.CreateFileSystem());
            this._capabilities = this._session.CreateCapabilityAccessor();

            this.twain32.AcquireError += this._AcquireError;
            this.twain32.AcquireCompleted += this._AcquireCompleted;
            this.twain32.EndXfer += this._EndXfer;
            this.dsToolStripComboBox.SelectedIndexChanged += this._DsSelectedIndexChanged;
            this.cameraToolStripComboBox.SelectedIndexChanged += this._CameraSelectedIndexChanged;
            this.modeToolStripComboBox.SelectedIndexChanged += this._ModeSelectedIndexChanged;
            this.frameSizeToolStripComboBox.SelectedIndexChanged += this._FrameSizeSelectedIndexChanged;
            this._acquireWatchdog.Tick += this._AcquireWatchdogTick;
            this.FormClosed += this._FormClosed;
        }

        protected override void OnLoad(EventArgs e) {
            base.OnLoad(e);
            this._Run("Load", () => {
                if(!this._session.OpenDsm()) {
                    return;
                }
                if(!this._PopulateSources()) {
                    return;
                }
                this._session.SelectSource(this.dsToolStripComboBox.SelectedIndex);
                if(!this._session.OpenSource()) {
                    return;
                }
                this._RefreshCameras();
            });
        }

        private void _InitializeTitle() {
#if NET8_0_OR_GREATER
            const string _tfm = "net8";
#else
            const string _tfm = "net48";
#endif
            this.Text = $"Saraff.Twain.FsSample — {_tfm} {(Environment.Is64BitProcess ? "x64" : "x86")}";
        }

        private void _InitializeStatusStrip() {
            this._dsStatus.AutoSize = false;
            this._dsStatus.Width = 200;
            this._dsStatus.Text = "DS: -";

            this._cameraStatus.AutoSize = false;
            this._cameraStatus.Width = 220;
            this._cameraStatus.Text = "Camera: -";

            this._modeStatus.AutoSize = false;
            this._modeStatus.Width = 90;
            this._modeStatus.Text = "Mode: -";

            this._maskStatus.AutoSize = false;
            this._maskStatus.Width = 120;
            this._maskStatus.Text = "Mask: -";

            this._filesStatus.AutoSize = false;
            this._filesStatus.Width = 100;
            this._filesStatus.Text = "Files: -";

            this._messageStatus.Spring = true;
            this._messageStatus.TextAlign = ContentAlignment.MiddleLeft;
            this._messageStatus.Text = "Ready.";

            this._statusStrip.Dock = DockStyle.Bottom;
            this._statusStrip.Items.AddRange(new ToolStripItem[] {
                this._dsStatus,
                this._cameraStatus,
                this._modeStatus,
                this._maskStatus,
                this._filesStatus,
                this._messageStatus
            });
            this.Controls.Add(this._statusStrip);
        }

        private void _InitializeModeCombo() {
            this._suppressSelection = true;
            try {
                this.modeToolStripComboBox.Items.Clear();
                this.modeToolStripComboBox.Items.Add("Snapshot");
                this.modeToolStripComboBox.Items.Add("Video");
                this.modeToolStripComboBox.SelectedIndex = 0;
            } finally {
                this._suppressSelection = false;
            }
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

        private void _RefreshCameras() {
            this._cameraList.Refresh();
            this._PopulateCameras();

            var _supported = this._cameraList.SupportsFileSystem;
            this.cameraToolStripLabel.Visible = _supported;
            this.cameraToolStripComboBox.Visible = _supported;
            this.modeToolStripLabel.Visible = _supported;
            this.modeToolStripComboBox.Visible = _supported;
            this.refreshToolStripButton.Visible = _supported;

            if(!_supported) {
                this.cameraToolStripComboBox.Enabled = false;
                this.modeToolStripComboBox.Enabled = false;
                this.refreshToolStripButton.Enabled = false;
                this._messageStatus.Text = "DAT_FILESYSTEM is not supported by the selected data source.";
                this._log.Warn("DAT_FILESYSTEM is not supported; camera selection is unavailable.");
                this._UpdateCameraStatus();
                this._UpdateFrameSizes();
                return;
            }

            this.cameraToolStripComboBox.Enabled = !this._isAcquiring;
            this.refreshToolStripButton.Enabled = !this._isAcquiring;

            if(this._cameraList.Current == null && this._cameraList.Cameras.Count > 0) {
                var _first = this._cameraList.Cameras[0];
                this._cameraList.Select(_first);
                this._SelectCameraInCombo(_first);
                this._log.Info($"No current camera; selected '{_first.Path}'.");
            }
            if(this._cameraList.Current != null) {
                this._SelectCameraInCombo(this._cameraList.Current);
            }
            if(!this._isAcquiring) {
                this._ApplyCurrentMode();
            }
            this._UpdateModeCombo();

            this._UpdateCameraStatus();
            this._UpdateFrameSizes();
            if(this._cameraList.Cameras.Count == 0) {
                this._messageStatus.Text = "No TWFY_CAMERA entries reported by the data source.";
            }
        }

        private void _PopulateCameras() {
            this._suppressSelection = true;
            try {
                this.cameraToolStripComboBox.Items.Clear();
                foreach(var _camera in this._cameraList.Cameras) {
                    this.cameraToolStripComboBox.Items.Add(_camera);
                }
                if(this._cameraList.Current != null) {
                    var _index = this._IndexOfCamera(this._cameraList.Current.Path);
                    if(_index >= 0) {
                        this.cameraToolStripComboBox.SelectedIndex = _index;
                    }
                }
            } finally {
                this._suppressSelection = false;
            }
        }

        private int _IndexOfCamera(string path) {
            for(var i = 0; i < this.cameraToolStripComboBox.Items.Count; i++) {
                if(this.cameraToolStripComboBox.Items[i] is CameraItem _camera
                    && string.Equals(_camera.Path, path, StringComparison.OrdinalIgnoreCase)) {
                    return i;
                }
            }
            return -1;
        }

        private void _SelectCameraInCombo(CameraItem camera) {
            this._suppressSelection = true;
            try {
                var _index = this._IndexOfCamera(camera.Path);
                if(_index >= 0) {
                    this.cameraToolStripComboBox.SelectedIndex = _index;
                }
            } finally {
                this._suppressSelection = false;
            }
        }

        private void _UpdateModeCombo() {
            this._suppressSelection = true;
            try {
                if(this._cameraList.Current == null) {
                    this.modeToolStripComboBox.Enabled = false;
                    this.modeToolStripComboBox.SelectedIndex = -1;
                    return;
                }
                var _hasPreview = this._cameraList.CurrentPreview != null;
                this.modeToolStripComboBox.Enabled = !this._isAcquiring && _hasPreview;
                this.modeToolStripComboBox.SelectedIndex = this._cameraList.UseSnapshot ? 0 : 1;
            } finally {
                this._suppressSelection = false;
            }
        }

        private void _ModeSelectedIndexChanged(object sender, EventArgs e) {
            if(this._suppressSelection || this._isAcquiring) {
                return;
            }
            var _camera = this._cameraList.Current;
            if(_camera == null) {
                return;
            }

            var _useSnapshot = this.modeToolStripComboBox.SelectedIndex == 0;
            this._Run("Select capture mode", () => {
                if(_useSnapshot) {
                    this._cameraList.Select(_camera);
                } else {
                    this._cameraList.SelectMode(_camera, false);
                }
                this._UpdateModeCombo();
                this._UpdateCameraStatus();
                this._UpdateFrameSizes();
                this._log.Info($"Capture mode set to {(_useSnapshot ? "Snapshot" : "Video")}.");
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
                if(!this._session.OpenSource()) {
                    return;
                }
                this._RefreshCameras();
            });
        }

        private void _CameraSelectedIndexChanged(object sender, EventArgs e) {
            if(this._suppressSelection || this._isAcquiring) {
                return;
            }

            if(!(this.cameraToolStripComboBox.SelectedItem is CameraItem _camera)) {
                return;
            }

            this._Run("Select camera", () => {
                this._cameraList.Select(_camera);
                this._UpdateModeCombo();
                this._UpdateCameraStatus();
                this._UpdateFrameSizes();
                this._log.Info($"Camera set to {_camera.Path}.");
            });
        }

        private void _RefreshClick(object sender, EventArgs e) {
            if(this._isAcquiring) {
                return;
            }

            this._Run("Refresh cameras", () => {
                this._RefreshCameras();
                this._log.Info("Camera list refreshed.");
            });
        }

        private void _AcquireClick(object sender, EventArgs e) {
            if(this._isAcquiring) {
                this._CancelAcquire();
                return;
            }

            var _videoMode = !this._cameraList.UseSnapshot;
            this._SetAcquiringState(true);
            this._messageStatus.Text = _videoMode
                ? "Video preview started. Frames arrive continuously; click Cancel to stop."
                : "Acquire started. Press the camera shutter button or click Cancel.";
            this._log.Info($"Acquire requested ({( _videoMode ? "Video" : "Snapshot")}).");

            try {
                this._session.Acquire(_videoMode);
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
                if(!this._PopulateSources(_sourceIndex)) {
                    return;
                }
                this._session.SelectSource(this.dsToolStripComboBox.SelectedIndex);
                if(!this._session.OpenSource()) {
                    return;
                }
                this._RefreshCameras();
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
                if(this._cameraList.UseSnapshot) {
                    this._CompleteAcquire();
                } else {
                    this._messageStatus.Text = $"Video frame: {_image.Width} x {_image.Height}.";
                }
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
            if(!this._cameraList.UseSnapshot) {
                return;
            }
            var _wasAcquiring = this._isAcquiring;
            this._CompleteAcquire();
            if(_wasAcquiring) {
                this._Run("Refresh cameras", this._RefreshCameras);
            }
        });

        private void _CompleteAcquire() => this._SetAcquiringState(false);

        private void _SetAcquiringState(bool acquiring) {
            this._isAcquiring = acquiring;
            this.acquireToolStripButton.Text = acquiring ? "Cancel" : "Acquire";
            this.acquireToolStripButton.ToolTipText = acquiring
                ? "Cancel acquisition"
                : "Acquire, then press the camera shutter button";
            this.dsToolStripComboBox.Enabled = !acquiring;
            this.cameraToolStripComboBox.Enabled = !acquiring && this._cameraList.SupportsFileSystem;
            this.modeToolStripComboBox.Enabled = !acquiring
                && this._cameraList.SupportsFileSystem
                && this._cameraList.CurrentPreview != null;
            this.frameSizeToolStripComboBox.Enabled = !acquiring
                && this._frameSizeCatalog != null
                && !this._frameSizeCatalog.IsEmpty;
            this.refreshToolStripButton.Enabled = !acquiring && this._cameraList.SupportsFileSystem;
            this._acquireWatchdog.Stop();
            if(acquiring && this._cameraList.UseSnapshot) {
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

        private void _UpdateCameraStatus() {
            var _current = this._cameraList.Current;
            this._cameraStatus.Text = _current != null ? $"Camera: {_current.Path}" : "Camera: -";
            this._modeStatus.Text = _current != null
                ? $"Mode: {(this._cameraList.UseSnapshot ? "Snapshot" : "Video")}"
                : "Mode: -";
            this._maskStatus.Text = _current != null ? $"Mask: 0x{_current.DeviceGroupMask:X}" : "Mask: -";
            this._filesStatus.Text = _current != null ? $"Files: {_current.NumberOfFiles}" : "Files: -";
        }

        private void _ApplyCurrentMode() {
            var _camera=this._cameraList.Current;
            if(_camera==null) {
                return;
            }

            try {
                // CameraList.Refresh restores Current/UseSnapshot but leaves the data
                // source at the root directory; re-apply the directory so the source
                // actually runs in the mode shown by the UI.
                this._cameraList.SelectMode(_camera, this._cameraList.UseSnapshot);
            } catch(Exception _ex) {
                if(this._cameraList.UseSnapshot) {
                    throw;
                }
                this._log.Warn($"Cannot restore Video mode, falling back to Snapshot: {_ex.Message}");
                this._cameraList.SelectMode(_camera, true);
            }
        }

        private void _UpdateFrameSizes() {
            var _supported = this._cameraList.SupportsFileSystem
                && this._cameraList.Current != null
                && this._session.IsDirectXDataSource();

            this._suppressFrameSize = true;
            try {
                this.frameSizeToolStripComboBox.Items.Clear();
                this.frameSizeToolStripComboBox.SelectedIndex = -1;
            } finally {
                this._suppressFrameSize = false;
            }
            this._frameSizeCatalog = null;

            if(this._isAcquiring || !_supported) {
                this.frameSizeToolStripLabel.Visible = false;
                this.frameSizeToolStripComboBox.Visible = false;
                this.frameSizeToolStripComboBox.Enabled = false;
                return;
            }

            this._frameSizeCatalog = FrameSizeCatalog.Build(this._capabilities, this._log);
            this._suppressFrameSize = true;
            try {
                foreach(var _item in this._frameSizeCatalog.Items) {
                    this.frameSizeToolStripComboBox.Items.Add(_item);
                }
                if(this._frameSizeCatalog.Selected.HasValue) {
                    var _index = this._IndexOfFrameSize(this._frameSizeCatalog.Selected.Value);
                    if(_index >= 0) {
                        this.frameSizeToolStripComboBox.SelectedIndex = _index;
                    }
                }
            } finally {
                this._suppressFrameSize = false;
            }

            var _hasItems = !this._frameSizeCatalog.IsEmpty;
            this.frameSizeToolStripLabel.Visible = _hasItems;
            this.frameSizeToolStripComboBox.Visible = _hasItems;
            this.frameSizeToolStripComboBox.Enabled = _hasItems;
            if(!_hasItems) {
                this._messageStatus.Text = "The data source reported no frame sizes.";
            }
        }

        private int _IndexOfFrameSize(FrameSize frameSize) {
            for(var i = 0; i < this.frameSizeToolStripComboBox.Items.Count; i++) {
                if(this.frameSizeToolStripComboBox.Items[i] is FrameSize _item && _item == frameSize) {
                    return i;
                }
            }
            return -1;
        }

        private void _FrameSizeSelectedIndexChanged(object sender, EventArgs e) {
            if(this._suppressFrameSize || this._isAcquiring) {
                return;
            }
            if(!(this.frameSizeToolStripComboBox.SelectedItem is FrameSize _frameSize)) {
                return;
            }

            this._Run("Apply frame size", () => {
                FrameSizeCatalog.Apply(this._capabilities, _frameSize, this._log);
                this._messageStatus.Text = $"Frame size set to {_frameSize}.";
                this._log.Info($"Frame size set to {_frameSize}.");
            });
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
            this.cameraToolStripComboBox.SelectedIndexChanged -= this._CameraSelectedIndexChanged;
            this.modeToolStripComboBox.SelectedIndexChanged -= this._ModeSelectedIndexChanged;
            this.frameSizeToolStripComboBox.SelectedIndexChanged -= this._FrameSizeSelectedIndexChanged;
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
