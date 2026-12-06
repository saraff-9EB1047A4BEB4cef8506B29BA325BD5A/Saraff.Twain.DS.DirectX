param(
    [ValidateSet('Debug','Release')]
    [string]$Configuration = 'Release'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$solution = Join-Path $root 'Saraff.Twain.DS.DirectX.sln'

$forgeSource = Join-Path $root 'extern\AForge.NET\Sources\Video.DirectShow\VideoCaptureDevice.cs'
if(-not (Test-Path $forgeSource)) {
    Write-Host 'Initializing git submodules'
    & git -C $root submodule update --init --recursive
    if($LASTEXITCODE -ne 0) { throw 'Submodule initialization failed.' }
}

function Get-MSBuild {
    $vswhere = "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe"
    if(Test-Path $vswhere) {
        $path = & $vswhere -latest -products * -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' |
            Select-Object -First 1
        if($path) { return $path }
    }
    $command = Get-Command msbuild.exe -ErrorAction SilentlyContinue
    if($command) { return $command.Source }
    throw 'MSBuild.exe not found. Install Visual Studio Build Tools with MSBuild.'
}

$msbuild = Get-MSBuild

Write-Host "Restoring $solution"
& $msbuild $solution /t:Restore /p:Configuration=$Configuration /v:minimal /nologo
if($LASTEXITCODE -ne 0) { throw 'Restore failed.' }

foreach($platform in @('x86','x64')) {
    Write-Host "Building $Configuration|$platform"
    & $msbuild $solution /t:Build /p:Configuration=$Configuration /p:Platform=$platform /v:minimal /nologo
    if($LASTEXITCODE -ne 0) { throw "Build failed for $platform." }
}

Write-Host 'Running tests'
dotnet test (Join-Path $root 'tests\Saraff.Twain.DS.DirectX.Tests\Saraff.Twain.DS.DirectX.Tests.csproj') -c $Configuration --no-build -v:minimal
if($LASTEXITCODE -ne 0) { throw 'Tests failed.' }

$artifacts = Join-Path $root 'artifacts'
if(Test-Path $artifacts) {
    Remove-Item -LiteralPath $artifacts -Recurse -Force
}

function Copy-Stage {
    param(
        [string]$Destination,
        [string[]]$Sources
    )

    New-Item -ItemType Directory -Force -Path $Destination | Out-Null
    foreach($source in $Sources) {
        if(-not (Test-Path $source)) { continue }
        Copy-Item -Path (Join-Path $source '*') -Destination $Destination -Recurse -Force
    }

    Get-ChildItem -LiteralPath $Destination -Recurse -File |
        Where-Object { $_.Extension -in @('.pdb','.lib','.exp','.metagen','.xml') -or $_.Name -like '*.vcxproj*' } |
        Remove-Item -Force
}

$net48Managed = Join-Path $root "Saraff.Twain.DS.DirectX\bin\$Configuration"
$net8Managed = Join-Path $root "Saraff.Twain.DS.DirectX\bin\net8\$Configuration\net8.0-windows"

Copy-Stage -Destination (Join-Path $artifacts "net48\x86") -Sources @(
    (Join-Path $root "Saraff.Twain.DS_x86\bin\Win32\$Configuration"),
    $net48Managed
)
Copy-Stage -Destination (Join-Path $artifacts "net48\x64") -Sources @(
    (Join-Path $root "Saraff.Twain.DS_x64\bin\x64\$Configuration"),
    $net48Managed
)
Copy-Stage -Destination (Join-Path $artifacts "net8\x86") -Sources @(
    (Join-Path $root "Saraff.Twain.DSX_x86\bin\Win32\$Configuration"),
    $net8Managed
)
Copy-Stage -Destination (Join-Path $artifacts "net8\x64") -Sources @(
    (Join-Path $root "Saraff.Twain.DSX_x64\bin\x64\$Configuration"),
    $net8Managed
)

# net8 must never ship the .NET Framework app config.
foreach($stage in @('net8\x86','net8\x64')) {
    $config = Join-Path $artifacts "$stage\Saraff.Twain.DS.DirectX.dll.config"
    if(Test-Path $config) { Remove-Item -LiteralPath $config -Force }
}

$installerDir = Join-Path $root 'installer'
$installerStage = Join-Path $artifacts 'installers'
New-Item -ItemType Directory -Force -Path $installerStage | Out-Null

$wixProjects = @(
    'Net48.X86.wixproj',
    'Net48.X64.wixproj',
    'Net8.X86.wixproj',
    'Net8.X64.wixproj'
)

foreach($wixProject in $wixProjects) {
    Write-Host "Building installer $wixProject"
    dotnet build (Join-Path $installerDir $wixProject) -c $Configuration -v:minimal
    if($LASTEXITCODE -ne 0) { throw "Installer build failed: $wixProject" }
}

Get-ChildItem -LiteralPath (Join-Path $installerDir "bin\$Configuration") -Filter '*.msi' |
    Copy-Item -Destination $installerStage -Force

Write-Host "Artifacts:"
Get-ChildItem -LiteralPath $artifacts -Directory -Recurse |
    Where-Object { $_.Parent.Name -in @('net48','net8') -or $_.Name -eq 'installers' } |
    ForEach-Object {
        $files = Get-ChildItem -LiteralPath $_.FullName -File
        Write-Host ("  {0}: {1} files" -f $_.FullName.Substring($artifacts.Length + 1), $files.Count)
    }
