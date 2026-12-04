# Changelog

## Unreleased

### Added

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

### Changed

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

### Fixed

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
