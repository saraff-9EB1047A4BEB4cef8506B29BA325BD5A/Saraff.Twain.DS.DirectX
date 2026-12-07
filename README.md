# Saraff DirectX DS (Saraff.Twain.DS.DirectX)

Saraff DirectX DS is a TWAIN Data Source ([TWAIN Certified Driver](https://resource.twain.org/twain-certified-drivers/entry/1649/)) that captures video from a USB web camera and makes snapshots using its shutter button. The DS can set the size of captured video and snapshots.

![license: GPL 3.0 or later](https://img.shields.io/badge/license-GPL%203.0%20or%20later-blue?style=flat&logo=git)

Latest release: [1.0.25](https://github.com/saraff-9EB1047A4BEB4cef8506B29BA325BD5A/Saraff.Twain.DS.DirectX/releases/tag/1.0.25)

## Runtime variants

The project builds and ships four variants:

| Variant | Managed target | Native entry point | Requirement |
|---|---|---|---|
| net48 x86 | .NET Framework 4.8 | C++/CLI `Saraff.Twain.DS_x86.ds` | .NET Framework 4.8 |
| net48 x64 | .NET Framework 4.8 | C++/CLI `Saraff.Twain.DS_x64.ds` | .NET Framework 4.8 |
| net8 x86 | `net8.0-windows` | native shim `Saraff.Twain.DSX_x86.ds` + `Saraff.Twain.DSX_x86.Managed.dll` | .NET 8 Desktop Runtime x86 |
| net8 x64 | `net8.0-windows` | native shim `Saraff.Twain.DSX_x64.ds` + `Saraff.Twain.DSX_x64.Managed.dll` | .NET 8 Desktop Runtime x64 |

The net8 native shim loads the mixed-mode managed assembly with `LOAD_LIBRARY_SEARCH_DLL_LOAD_DIR`, so `Ijwhost.dll`, `runtimeconfig.json`, `deps.json` and managed dependencies are resolved from the DS directory when a TWAIN client loads the `.ds` with a plain `LoadLibrary`.

### Client compatibility

A TWAIN DS runs inside the TWAIN client process. Choose the variant that matches the client:

| TWAIN client | net48 DS | net8 DS |
|---|---|---|
| Native C/C++ client | Yes (with .NET Framework 4.8) | Yes (with .NET 8 Desktop Runtime) |
| .NET Framework 4.x client | Yes | Not supported: CLR and CoreCLR in one process is an unsupported scenario |
| .NET 8+ client | Not recommended | Yes |

Only one runtime variant can be registered per architecture. The MSI packages detect a marker for another variant and block the installation until it is removed.

## Dependencies

Managed packages (latest, restored by NuGet):

- `Saraff.Twain.DS` 1.3.4
- `Saraff.Twain.DS.BitmapSource` 2.1.6
- `Saraff.IoC` 2.0.0
- `DirectShowLib.Standard` 2.1.0 (LGPL-2.1). The DS uses it through the project-owned `Saraff.Twain.DS.DirectShow` wrapper, which keeps the still-image pin, `IAMVideoControl` trigger and MJPEG handling.

Unmanaged requirements:

- Visual C++ 2015вЂ“2022 Redistributable (x86 and/or x64)
- TWAIN Data Source Manager (DSM) for the target architecture. Modern TWAIN clients normally install it; the WiX MSI packages also merge the TWAIN DSM merge modules. The DS itself is installed into `%WINDIR%\twain_32\{E44C2DC8-363D-4DCB-8EF1-0FFD72B54673}` or `%WINDIR%\twain_64\{E44C2DC8-363D-4DCB-8EF1-0FFD72B54673}`.

## Build

Prerequisites:

- Visual Studio 2022/2026 with C++ desktop workload and the .NET Framework 4.8 targeting pack
- .NET 8 SDK (see `global.json`)
- Git
- WiX Toolset is restored automatically via `WixToolset.Sdk` NuGet packages

Run:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1 -Configuration Release
```

The script:

1. restores NuGet packages into the repository-local `packages` folder;
2. builds the solution for x86 and x64;
3. runs the unit tests;
4. stages `artifacts\net48\{x86,x64}` and `artifacts\net8\{x86,x64}`;
5. builds WiX MSI packages into `artifacts\installers`.

Manual solution builds use the `x86` and `x64` solution platforms. The `Any CPU` platform builds only managed projects and the sample.

## Installers

WiX v5 replaces the legacy `.vdproj` projects:

- `Net48.X86.msi`
- `Net48.X64.msi`
- `Net8.X86.msi`
- `Net8.X64.msi`

They install into `twain_32`/`twain_64` under the Data Source GUID folder. The net8 packages include the shim, managed assembly, runtimeconfig/deps files and `Ijwhost.dll`.

Upgrade from the pre-refactoring 1.0.4 net48 installer is supported through the net48 product `UpgradeCode`. Switching between net48 and net8 for the same architecture requires uninstalling the current variant first; the installer reports this explicitly.

## Logging and settings

- All managed logging goes through `Saraff.Twain.DS.Extensions.ILog` and the `_LogService` implementation registered with `[IoC.BindService]`.
- Logs: `%LOCALAPPDATA%\SARAFF\{E44C2DC8-363D-4DCB-8EF1-0FFD72B54673}\logs`.
- Settings: `%LOCALAPPDATA%\SARAFF\{E44C2DC8-363D-4DCB-8EF1-0FFD72B54673}\settings.xml`.
- net48 and net8 variants share the same settings file.

## Project layout

- `Saraff.Twain.DS.DirectX` вЂ” managed DS sources (net48 project and net8 SDK-style project).
- `Saraff.Twain.DS.DirectShow` вЂ” multi-target DirectShow wrapper (device enumeration, capture, still pin and trigger) built on `DirectShowLib.Standard`.
- `Saraff.Twain.CapSample` - net48/net8 WinForms sample for the custom capabilities `0x9001-0x9005`; builds for x86 and x64, see its own `README.md`.
- `Saraff.Twain.DS_x86`, `Saraff.Twain.DS_x64` вЂ” net48 C++/CLI entry points.
- `Saraff.Twain.DSX_x86`, `Saraff.Twain.DSX_x64` вЂ” net8 C++/CLI managed assemblies.
- `Saraff.Twain.DSXShim_x86`, `Saraff.Twain.DSXShim_x64` вЂ” native net8 `.ds` shims.
- `installer` вЂ” WiX v5 MSI projects.
- `tests` вЂ” unit tests for the frame store and for the capability sample.
- `artifacts` вЂ” generated build output (ignored by git).

## License

The Saraff DirectX DS is distributed under GPL 3.0 or later. See `Saraff.Twain.DS.DirectX\COPYING.txt`. Saraff framework packages are licensed under LGPL-3.0-or-later. `DirectShowLib.Standard` is licensed under LGPL-2.1; its license and source link are available from the `DirectShowLib.Standard` NuGet package.
