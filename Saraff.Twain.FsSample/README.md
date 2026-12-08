# Saraff.Twain.FsSample

`Saraff.Twain.FsSample` is a small WinForms TWAIN client that selects a capture
camera through the TWAIN `DG_CONTROL / DAT_FILESYSTEM` data group instead of the
vendor-specific custom capabilities used by `Saraff.Twain.CapSample`:

- `CAP_SUPPORTEDDATS` via `Twain32.FileSystem.IsSupported`;
- `MSG_CHANGEDIRECTORY "/"` and `MSG_GETFIRSTFILE` / `MSG_GETNEXTFILE`;
- `MSG_GETINFO` for a camera or preview entry;
- `MSG_CHANGEDIRECTORY <camera.Path>` for Snapshot mode;
- `MSG_CHANGEDIRECTORY <preview.Path>` for Video mode.

The `Camera` combo box lists physical cameras (`TWFY_CAMERA`). The `Mode` combo box
selects `Snapshot` (still pin) or `Video` (`TWFY_CAMERAPREVIEW`, video pin). In Video mode
the sample sets `CAP_XFERCOUNT=-1`, `ShowUI=false` and `DisableAfterAcquire=false`, so
the Source sends repeated `XFERREADY` events with one frame each until `Cancel` is
clicked.

When the selected data source is the DirectX DS, the sample also shows a `Frame` combo box.
It uses the mode-scoped vendor capabilities `0x9002` (`FrameWidth`), `0x9003`
(`FrameHeight`) and `0x9004` (`FrameBpp`) to enumerate the sizes of the current mode and to
apply the chosen size before acquisition. The frame-size selector is hidden for other data
sources; the `Camera`/`Mode` selection itself still uses only `DAT_FILESYSTEM`, so the
sample can acquire from any TWAIN data source that supports it.

The sample is a development/QA tool and is not included in the MSI packages or in
`artifacts`.

## Build matrix

TWAIN loads a Data Source Manager and a Data Source with the same bitness as the client
process. Build and run the sample variant that matches the installed DS:

| Solution platform | Target framework | Process | DSM | DS variant |
|---|---|---|---|---|
| `x86` | `net48` | x86 | `twain_32` | net48 x86 |
| `x64` | `net48` | x64 | `twain_64` | net48 x64 |
| `x86` | `net8.0-windows` | x86 | `twain_32` | net8 x86 |
| `x64` | `net8.0-windows` | x64 | `twain_64` | net8 x64 |

`Any CPU` is a developer convenience: the net48 executable is 32-bit preferred and runs
as a 32-bit process on 64-bit Windows. Use the explicit `x86`/`x64` platforms to verify a
specific DS variant.

## Prerequisites

- .NET Framework 4.8 for the net48 builds or .NET 8 Desktop Runtime for the net8 builds.
- The matching TWAIN Data Source Manager (`twain_32` or `twain_64`).
- The matching Saraff DirectX DS variant installed for the selected architecture.
- A USB camera supported by the DS.
- `Saraff.Twain` `1.1.0`, which adds the public `Twain32.FileSystem` API.

If `Saraff.Twain` `1.1.0` is not published yet, put `Saraff.Twain.1.1.0.nupkg` into the
`.nuget-local` directory at the repository root; it is registered as the `local` package
source in `NuGet.Config`.

## Build

From the repository root:

```powershell
dotnet restore .\Saraff.Twain.FsSample\Saraff.Twain.FsSample.csproj --force --no-cache
dotnet build .\Saraff.Twain.FsSample\Saraff.Twain.FsSample.csproj -c Release
dotnet build .\Saraff.Twain.FsSample\Saraff.Twain.FsSample.csproj -c Release -p:Platform=x86
dotnet build .\Saraff.Twain.FsSample\Saraff.Twain.FsSample.csproj -c Release -p:Platform=x64
```

Outputs:

- `Saraff.Twain.FsSample\bin\AnyCPU\Release\net48\Saraff.Twain.FsSample.exe`
- `Saraff.Twain.FsSample\bin\AnyCPU\Release\net8.0-windows\Saraff.Twain.FsSample.exe`
- `Saraff.Twain.FsSample\bin\x86\Release\net48\Saraff.Twain.FsSample.exe`
- `Saraff.Twain.FsSample\bin\x86\Release\net8.0-windows\Saraff.Twain.FsSample.exe`
- `Saraff.Twain.FsSample\bin\x64\Release\net48\Saraff.Twain.FsSample.exe`
- `Saraff.Twain.FsSample\bin\x64\Release\net8.0-windows\Saraff.Twain.FsSample.exe`

Unit tests for the non-UI logic:

```powershell
dotnet test .\tests\Saraff.Twain.FsSample.Tests\Saraff.Twain.FsSample.Tests.csproj -c Release
dotnet test .\tests\Saraff.Twain.FsSample.Tests\Saraff.Twain.FsSample.Tests.csproj -c Release -a x86
```

## Usage

1. Start the sample variant that matches the installed DS and DSM.
2. Select a TWAIN data source in the `DS` combo box.
3. If `DAT_FILESYSTEM` is supported, the `Camera` combo box lists the `TWFY_CAMERA`
   paths reported for the root directory. Select a camera; the sample sends
   `MSG_CHANGEDIRECTORY` for it.
4. Use the `Mode` combo box to switch between `Snapshot` and `Video`. `Video` is
   available only when the camera has a paired `TWFY_CAMERAPREVIEW` path.
5. For the DirectX DS, use the `Frame` combo box to pick the frame size of the current
   mode (`0x9002..0x9004`). The list is rebuilt when the camera or mode changes; the
   snapshot and video choices are kept independently by the DS.
6. Click `Refresh` to re-read the file system root and rebuild the camera list.
7. Click `Acquire`. In `Snapshot` mode press the camera shutter button; in `Video` mode
   frames arrive continuously until `Cancel`. While waiting, the Acquire button turns
   into `Cancel` and the DS/camera/mode/frame controls are disabled. `Cancel` closes and
   reopens the DSM and the selected data source, then refreshes the camera list.
8. Click `Save` and choose JPEG, PNG, BMP or TIFF. The sample saves to the exact path
   confirmed by the dialog; an unsupported extension is rejected instead of silently
   changing the format.

Snapshot/Video selection is session-scoped: closing and reopening the data source
returns to Snapshot mode, while disable/enable inside the same session keeps the current
mode. Frame-size choices are mode-scoped and persisted by the DS. The status bar shows the
selected DS, the current camera path, the capture mode, the camera `DeviceGroupMask`, its
`NumberOfFiles` and the last diagnostic message. The window title shows the target
framework and process bitness. If `DAT_FILESYSTEM` is unavailable, the `Camera`, `Mode`,
`Frame` and `Refresh` controls are hidden, a status message is shown, and `Acquire`
remains available. The watchdog cancels a Snapshot acquisition that produces no image
within 30 seconds; Video mode is stopped only by `Cancel`.

Diagnostics are also appended to `%TEMP%\Saraff.Twain.FsSample.log`.

## Difference from Saraff.Twain.CapSample

- `Saraff.Twain.CapSample` uses the DirectX DS custom capabilities `0x9001..0x9005` to
  select a video device, a frame size and the running state.
- `Saraff.Twain.FsSample` selects the camera and Snapshot/Video mode through the standard
  `DAT_FILESYSTEM` API exposed by `Saraff.Twain` `1.1.0` (`IsSupported`,
  `ChangeDirectory`, `GetEntries`, `GetCameras`, `GetInfo`). It additionally uses the
  DirectX DS `0x9002..0x9004` capabilities only for the `Frame` selector, after detecting
  the DS through `CAP_CUSTOMINTERFACEGUID`.
