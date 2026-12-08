# Changelog

## 1.0.31 — 2026-12-08

### Fixed

- Video preview could stall on the first frame when a non-default frame size mapped to a
  media subtype different from the graph's subtype (RGB24/MJPG). Format selection now
  prefers the graph's own media subtype before falling back to the first size match.
- `Saraff.Twain.FsSample` rebuilt the `Frame` list from the wrong mode after `Refresh` or
  `Cancel`, because the data source was left at the file-system root after the camera list
  was restored. The selected Snapshot/Video directory is re-applied before the frame sizes
  are enumerated, so a Video session keeps its mode and the chosen size.
- Switching `Saraff.Twain.FsSample` to a data source whose `DAT_FILESYSTEM` returns
  `BadProtocol`/`OperationError` no longer leaves the previous camera and mode lists on
  screen. Any file-system failure is treated as "unavailable": the lists are cleared and
  the controls are hidden.

### Changed

- Bumped the DS and all four installers to `1.0.31`; bumped `Saraff.Twain.FsSample` to
  `1.0.4`.

## 1.0.30 — 2026-12-08

### Added

- Mode-scoped frame-size selection: the vendor capabilities `0x9002` (`FrameWidth`),
  `0x9003` (`FrameHeight`) and `0x9004` (`FrameBpp`) now enumerate and apply the still-pin
  formats for `TWFY_CAMERA` and the video-pin formats for `TWFY_CAMERAPREVIEW`, falling
  back to video formats when a camera has no still pin.
- Snapshot and video frame sizes are stored independently (`SourceSnapshotResolution`,
  `SourceVideoResolution`) and restored when capabilities are queried and when the Source
  is enabled. Setting a frame size on a running preview restarts the device so the change
  applies to subsequent frames.
- The active format defaults deterministically to the first (largest) supported size, so
  the reported current capability matches the delivered frames.
- `Saraff.Twain.FsSample` 1.0.2 adds a `Frame` selector: camera and Snapshot/Video mode
  still come from `DAT_FILESYSTEM`, while the frame size uses the mode-scoped
  `0x9002..0x9004` capabilities after detecting the DirectX DS through
  `CAP_CUSTOMINTERFACEGUID`.

### Fixed

- An empty active frame-size list no longer risks an index error when a capability is set.

### Changed

- Bumped the DS and all four installers to `1.0.30`; bumped `Saraff.Twain.FsSample` to
  `1.0.2`.

## 1.0.29 — 2026-12-08

### Fixed

- Video preview produced no frames when `CAP_FEEDERENABLED` made the transfer
  threshold two frames while preview mode queued only one. Preview mode now always
  targets one frame and stays continuous regardless of `CAP_XFERCOUNT`.

## 1.0.28 — 2026-12-08

### Added

- `TWFY_CAMERAPREVIEW` entries paired with every `TWFY_CAMERA`; both carry the same
  `DeviceGroupMask`.
- Snapshot/Video switching through `MSG_CHANGEDIRECTORY`: `TWFY_CAMERA` uses the still
  pin, `TWFY_CAMERAPREVIEW` uses the video pin.
- Video preview loop: `CAP_XFERCOUNT=-1`, repeated `XFERREADY`, one frame per transfer;
  the Source keeps at most one queued preview frame.
- `Saraff.Twain.FsSample` now has a `Mode` selector (Snapshot/Video) and uses
  `GetEntries` to pair camera and preview entries.

### Changed

- Bumped the DS and all four installers to `1.0.28`.
- Bumped `Saraff.Twain.FsSample` to `1.0.1`.

## 1.0.27 — 2026-12-07

### Added

- `DG_CONTROL / DAT_FILESYSTEM` support: every enumerated video device is exposed as a
  `TWFY_CAMERA` in the Source file system.
- `CHANGEDIRECTORY`, `GETFIRSTFILE`, `GETNEXTFILE`, `GETINFO` and `GETCLOSE` handlers.
  Selecting a camera through the file system updates `IVideoDevices.Position`, so the
  `0x9001` video-device capability and the file system stay in sync.
- Camera paths are ASCII-safe, unique and limited to `TW_STR255`.
- `CameraFileSystem` and `VideoDeviceCatalog` are IoC services with per-connection
  lifetime.

### Changed

- Bumped the DS and all four installers to `1.0.27`.

## 1.0.26 — 2026-12-07

### Added

- `Saraff.Twain.CapSample` now builds for net48 and net8.0-windows with explicit x86 and
  x64 solution platforms, so all four DS variants can be verified.
- `Saraff.Twain.CapSample` tests for capability-matrix enumeration, frame-size
  restoration and image save-format selection.
- Sample diagnostics: status bar with DS, device, frame size, `IsRunning` and the last
  error; window title shows target framework and process bitness.
- The sample's Acquire button turns into `Cancel` while waiting for the shutter, and the
  DS, device and frame-size controls are locked during acquisition. A 30-second watchdog
  cancels an acquisition that produces no image.
- The sample probes the other video devices when the current device reports no frame
  sizes and logs diagnostics to `%TEMP%\Saraff.Twain.CapSample.log`.
- net8.0-windows managed build alongside the existing net48 build.
- x86 and x64 variants for both net48 and net8.
- Native net8 `.ds` shim that loads the C++/CLI net8 assembly with
  `LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR`, resolving `Ijwhost.dll` and managed
  dependencies from the DS directory.
- WiX v5 MSI packages replacing the legacy `.vdproj` installers, including
  TWAIN DSM merge modules and legacy net48 upgrade codes.
- Unit tests for the thread-safe acquired-image store.
- CI workflow building all four variants, running tests and producing artifacts.
- `Directory.Build.props`, `NuGet.Config`, `global.json` and `.gitignore`.

### Fixed

- Snapshot transfer is now initiated on the client UI synchronization context. Previously
  the still-pin/video frame callback raised `XferReady` on the capture thread, and the
  TWAIN client rejected the follow-up `XferMech` query with "TWAIN operations must be
  performed on the same thread"; the image never reached the application.
- The still-image pin remains the default for devices that support it. Set
  `UseSnapshot=false` in `settings.xml` to capture snapshots from the video stream when a
  camera's still-pin trigger stalls.
- `MSG_DISABLEDS` waits for the capture thread with a five-second timeout and logs a
  diagnostic instead of blocking the client UI indefinitely when a camera does not stop.
- `FrameWidth`, `FrameHeight`, `FrameBpp` and `BitDepth` now follow the effective
  video/snapshot mode from `IVideoDevices`, so the reported sizes match the captured
  image.

### Changed

- Bumped the net48/net8 DS, the DirectShow wrapper and all four installers to `1.0.26`
  so the MSI packages major-upgrade over `1.0.25` and ship the `XferReady` thread fix.
- `Saraff.Twain.DS.DirectShow` capability probing now falls back to the MJPG media
  subtype when the RGB24 probe fails, matching the capture startup path.
- `Saraff.Twain.CapSample` was migrated to an SDK-style multi-target project and no
  longer produces a 32-bit-preferred executable for the x64 platform.
- The sample now restores the original frame size after enumerating capabilities and
  keeps TWAIN logic outside the WinForms form (`TwainSession`, `FrameSizeCatalog`).
- The sample saves images in JPEG, PNG, BMP or TIFF to the exact path confirmed by the
  save dialog instead of always writing JPEG or rewriting the extension; unsupported
  extensions are rejected.
- Upgraded `Saraff.Twain.DS` to 1.3.3, `Saraff.Twain.DS.BitmapSource` to 2.1.6,
  `Saraff.IoC` to 2.0.0 and `Saraff.Twain` (sample) to 1.0.35.
- Retargeted net48 projects to .NET Framework 4.8 and the VS 2022+ toolset.
- `IAcquiredImages` is now thread-safe and owns image disposal.
- `Acquire()` now transfers ownership to the framework and uses
  `PendingXfersIndeterminate` for `ICAP_XFERCOUNT = -1`.
- Hidden images are excluded from transfer and disposed on completion.
- Rotation is applied in both UI and headless modes.
- Logging is standardized on `Saraff.Twain.DS.Extensions.ILog`; the previous
  `_LogService.Write(Exception)` bug is fixed.
- Persistence moved from `SoapFormatter`/registry to a shared XML settings file.
- Replaced all AForge packages and the `extern/AForge.NET` submodule with the
  project-owned `Saraff.Twain.DS.DirectShow` wrapper on top of
  `DirectShowLib.Standard` 2.1.0. The wrapper preserves DirectShow device
  enumeration, video/snapshot capabilities, `PIN_CATEGORY_STILL`,
  `IAMVideoControl` trigger handling, MJPEG fallback and the fixed
  no-four-second-delay snapshot behavior. `VideoSourcePlayer` was replaced by a
  small `VideoPreviewControl`.
- Bumped the net48 and net8 DS, the DirectShow wrapper and all four installers
  to 1.0.25 so the MSI packages major-upgrade over the previous 1.0.24 builds
  and install `Saraff.Twain.DS.DirectShow.dll` and `DirectShowLib.dll` instead
  of the AForge assemblies.

### Fixed
- DirectShow capability probing now rejects driver-reported
  `VIDEO_STREAM_CONFIG_CAPS` sizes larger than the managed structure, and
  RGB24 frame conversion validates sizes with 64-bit arithmetic to prevent
  out-of-bounds native reads.
- Capability probing no longer races with camera startup or caches transient
  empty results; trigger-only still pins remain supported when
  `ExternalTriggerEnable` fails; device enumeration is sorted by name again.
- The preview control keeps only one pending frame, and MJPEG fallback decodes
  directly into a 24bpp bitmap.

- Non-UI MSG_ENABLEDS now schedules a SimulateTrigger snapshot after the camera starts, so 050/070 transfers do not depend on the operator pressing the physical camera button at the right moment. UI mode still uses the form. net8 1.0.11.

- net8 build now sets Product/Company so the DS identity is Saraff DirectX DS / SARAFF SOFTWARE instead of the assembly name; without it MSG_OPENDS with the expected product name returns NODS. net8 version 1.0.10.

- The DataSourceForm FormClosed handler is now unsubscribed when MSG_DISABLEDS closes the form. Previously the DS closed its own form after the first UI transfer, which fired FormClosed -> MSG_CLOSEDSREQ and aborted the next cycle with SUCCESS MSG_CLOSEDSREQ. Bumped to 1.0.9.
- MSG_DISABLEDS now waits for the video capture device to stop (WaitForStop) before the next MSG_ENABLEDS, so the second non-UI transfer cycle can restart the camera; previously it timed out or Acquire() returned null. Bumped to 1.0.8.
- The net48 build now references System.Resources.Extensions 4.6.0 (assembly 4.0.0.0), which matches the version embedded in the generated DataSourceForm resources. Shipping 8.0.0 caused a FileNotFoundException at form creation and the UI transfer tests could not show the Source UI.
- Bumped to 1.0.7.
- Added TwQC.Reset to the vendor capabilities 0x9001-0x9005; TWAIN certification requires SET and RESET to be advertised together, otherwise the 010 capability test fails.
- Bumped the product and assembly version to 1.0.6 (custom capability reset support).
- Bumped the product and assembly version to 1.0.5 so the MSI major-upgrades over 1.0.4 and replaces managed files whose file version did not change (the DirectX assembly previously kept an older build).
- The net48 MSI now installs `Saraff.Twain.DS.dll` and `Saraff.IoC.dll` into the
  GAC (as the legacy installers did) and keeps them out of the Data Source
  folder, so the mixed-mode `.ds` can resolve its private dependencies through
  the GAC instead of failing with `FileNotFoundException`.
- The Data Source advertises TWAIN protocol 2.4 through a class-level
  `SupportedGroups` attribute, so the TWAIN certification 2.4 protocol check
  passes.
- A repeated `MSG_OPENDS` after a connection was not torn down cleanly (the DSM
  may return `TWRC_SUCCESS` for `MSG_CLOSEDS` with an empty `DAT_IDENTITY`)
  now replaces the stale handler instead of returning `TWCC_MAXCONNECTIONS`.
  This requires `Saraff.Twain.DS` 1.3.4.
### Removed

- Legacy `.vdproj` installer projects.
- `System.Runtime.Serialization.Formatters.Soap` dependency.
- Tracked Visual Studio user files.
