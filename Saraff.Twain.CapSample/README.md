# Saraff.Twain.CapSample

`Saraff.Twain.CapSample` is a small WinForms TWAIN client used to verify the custom
capabilities of the Saraff DirectX Data Source:

| Capability | Value | Type |
|---|---|---|
| `VideoDevices` | `0x9001` | `TW_STR255` enumeration |
| `FrameWidth` | `0x9002` | `Int32` enumeration |
| `FrameHeight` | `0x9003` | `Int32` enumeration |
| `FrameBpp` | `0x9004` | `Int32` enumeration |
| `IsRunning` | `0x9005` | `Bool` |

The sample enables the custom UI only when `CAP_CUSTOMINTERFACEGUID (0x103C)` equals
`e44c2dc8-363d-4dcb-8ef1-0ffd72b54673`. Other TWAIN data sources can still be acquired
with the `Acquire` button, but the device and frame-size controls stay hidden.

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

A net48 client is not used to verify a net8 DS, and a net8 client is not used to verify a
net48 DS. See the compatibility table in the repository root `README.md`.

## Prerequisites

- .NET Framework 4.8 for the net48 builds or .NET 8 Desktop Runtime for the net8 builds.
- The matching TWAIN Data Source Manager (`twain_32` or `twain_64`).
- The matching Saraff DirectX DS variant installed for the selected architecture.
- A USB camera supported by the DS.

The sample references `Saraff.Twain` `1.1.0`. If that version is not published yet, put
`Saraff.Twain.1.1.0.nupkg` into the `.nuget-local` directory at the repository root; it is
registered as the `local` package source in `NuGet.Config`.

## Build

From the repository root:

```powershell
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
& $msbuild .\Saraff.Twain.CapSample\Saraff.Twain.CapSample.csproj /t:Build /p:Configuration=Release /p:Platform=x86
& $msbuild .\Saraff.Twain.CapSample\Saraff.Twain.CapSample.csproj /t:Build /p:Configuration=Release /p:Platform=x64
```

Outputs:

- `Saraff.Twain.CapSample\bin\x86\Release\net48\Saraff.Twain.CapSample.exe`
- `Saraff.Twain.CapSample\bin\x86\Release\net8.0-windows\Saraff.Twain.CapSample.exe`
- `Saraff.Twain.CapSample\bin\x64\Release\net48\Saraff.Twain.CapSample.exe`
- `Saraff.Twain.CapSample\bin\x64\Release\net8.0-windows\Saraff.Twain.CapSample.exe`

Unit tests for the non-UI logic:

```powershell
dotnet test .\tests\Saraff.Twain.CapSample.Tests\Saraff.Twain.CapSample.Tests.csproj -c Release
```

## Usage

1. Start the sample variant that matches the installed DS and DSM.
2. Select the DirectX data source in the `DS` combo box.
3. Select a camera in the `Device` combo box.
4. Select a frame size in the `WxH@BPP` menu.
5. Click `Acquire`, then press the shutter button on the camera. While the sample waits
   for the shutter, the Acquire button turns into `Cancel` and the DS, device and frame
   size controls are disabled. `Cancel` closes and reopens the DSM and the selected data
   source.
6. Click `Save` and choose JPEG, PNG, BMP or TIFF. The sample saves to the exact path
   confirmed by the dialog; an unsupported extension is rejected instead of silently
   changing the format.

The status bar shows the selected DS, device, current frame size, `IsRunning` state and
the last diagnostic message. The window title shows the target framework and process
bitness. If the current device reports no frame sizes, the sample probes the other
devices and selects the first one that has a usable capability matrix. If no image
arrives within 30 seconds, the watchdog cancels the acquisition and shows a warning.

Diagnostics are also appended to `%TEMP%\Saraff.Twain.CapSample.log`. The log records
device indices, capability counts, save paths and full exception details.

## Notes

- Snapshot acquisition uses `ShowUI=false`; the DS takes the picture when the camera
  shutter button is pressed.
- The sample restores the original frame size after enumerating the capability matrix.
  If the original combination is no longer available, it selects the first reported one.
- All errors are written to `Trace` and to the status bar. Acquire errors are also shown
  in a message box.
