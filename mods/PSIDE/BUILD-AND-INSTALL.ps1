# ps_inventory_data_exporter v0.1.16
# Auto-detects Steam libraries, builds OUTSIDE Mods, stages a manual copy,
# and installs only if the game is closed. No game saves are modified.
param(
    [Parameter(Position=0)]
    [string]$GameRoot = '',
    [switch]$StageOnly
)

$ErrorActionPreference = 'Stop'
$KitRoot = $PSScriptRoot
$Project = Join-Path $KitRoot 'src\ps_inventory_data_exporter.csproj'
$Stage = Join-Path $KitRoot 'MOVE CONTENTS TO MOD FOLDER\Mods\ps_inventory_data_exporter'
$Dll = Join-Path $KitRoot 'src\bin\Release\netstandard2.1\ps_inventory_data_exporter.dll'
$RequiredAssemblyNames = @('Assembly-CSharp.dll', 'UnityEngine.dll',
                           'UnityEngine.CoreModule.dll', 'UnityEngine.JSONSerializeModule.dll',
                           'UnityEngine.InputLegacyModule.dll', 'UnityEngine.IMGUIModule.dll',
                           'UnityEngine.TextRenderingModule.dll')

function Resolve-GameRoot([string] $Candidate) {
    if ([string]::IsNullOrWhiteSpace($Candidate)) { return $null }
    $path = [Environment]::ExpandEnvironmentVariables($Candidate.Trim().Trim('"'))
    $path = $path.Replace('/', '\')
    if (-not (Test-Path -LiteralPath $path -PathType Container)) { return $null }
    $path = (Get-Item -LiteralPath $path).FullName
    if ((Split-Path $path -Leaf) -ieq 'Mods') {
        $path = Split-Path $path -Parent
    }
    if ((Test-Path -LiteralPath (Join-Path $path 'Probably Stolen.exe') -PathType Leaf) -and
        (Test-Path -LiteralPath (Join-Path $path 'Probably Stolen_Data\Managed\Assembly-CSharp.dll') -PathType Leaf)) {
        return $path
    }
    return $null
}

# These collections deliberately scan likely Steam install roots only,
# not every file on the computer.
$SteamRoots = New-Object 'System.Collections.Generic.List[string]'
$Libraries = New-Object 'System.Collections.Generic.List[string]'
$Candidates = New-Object 'System.Collections.Generic.List[string]'

function Add-UniquePath([System.Collections.Generic.List[string]] $List, [string] $Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return }
    $Path = [Environment]::ExpandEnvironmentVariables($Path.Trim().Trim('"'))
    $Path = $Path.Replace('/', '\').TrimEnd('\')
    if ($Path -and (-not $List.Contains($Path))) { [void] $List.Add($Path) }
}

function Add-SteamLibrary([string] $Path) {
    if ([string]::IsNullOrWhiteSpace($Path)) { return }
    $Path = $Path.Replace('\\', '\')
    Add-UniquePath $Libraries $Path
}

# Direct argument / environment variable always win over auto-detection.
$Selected = Resolve-GameRoot $GameRoot
if (-not $Selected -and $GameRoot) {
    Write-Warning "Specified game folder was not valid: $GameRoot. Trying auto-discovery."
}
if (-not $Selected -and $env:PS_GAME_DIR) {
    $Selected = Resolve-GameRoot $env:PS_GAME_DIR
}

foreach ($RegistryPath in @('HKCU:\Software\Valve\Steam',
                           'HKLM:\SOFTWARE\WOW6432Node\Valve\Steam',
                           'HKLM:\SOFTWARE\Valve\Steam')) {
    try {
        $Settings = Get-ItemProperty -Path $RegistryPath -ErrorAction Stop
        foreach ($Property in @('SteamPath', 'InstallPath')) {
            if ($Settings.PSObject.Properties[$Property]) {
                Add-UniquePath $SteamRoots ([string] $Settings.$Property)
            }
        }
    } catch { }
}

# Steam may be installed on any mounted drive. Test common root locations.
foreach ($Drive in @(Get-PSDrive -PSProvider FileSystem)) {
    $Root = $Drive.Root.TrimEnd('\')
    foreach ($Suffix in @('Steam', 'SteamLibrary', 'Games\SteamLibrary',
                         'Program Files (x86)\Steam', 'Program Files\Steam')) {
        $Base = $Root + '\' + $Suffix
        if (Test-Path -LiteralPath $Base -PathType Container) {
            Add-UniquePath $SteamRoots $Base
            Add-SteamLibrary $Base
        }
    }
}

foreach ($Root in @($SteamRoots)) {
    Add-SteamLibrary $Root
    $Vdf = Join-Path $Root 'steamapps\libraryfolders.vdf'
    if (-not (Test-Path -LiteralPath $Vdf -PathType Leaf)) { continue }
    try {
        foreach ($Line in @(Get-Content -LiteralPath $Vdf -ErrorAction Stop)) {
            if ($Line -match '^\s*"path"\s*"([^"]+)"') {
                Add-SteamLibrary $Matches[1]
            }
        }
    } catch { Write-Warning "Could not read Steam library list: $Vdf" }
}

foreach ($Library in @($Libraries)) {
    foreach ($GameFolder in @('Probably Stolen', 'ProbablyStolen')) {
        Add-UniquePath $Candidates (Join-Path $Library ('steamapps\common\' + $GameFolder))
    }
}

if (-not $Selected) {
    foreach ($Candidate in @($Candidates)) {
        $Selected = Resolve-GameRoot $Candidate
        if ($Selected) { break }
    }
}

# Manual fallback also accepts the Mods directory itself.
if (-not $Selected) {
    Write-Host ''
    Write-Host 'Could not locate Probably Stolen automatically in Steam libraries.' -ForegroundColor Yellow
    for ($Attempt = 1; $Attempt -le 3 -and -not $Selected; $Attempt++) {
        $InputPath = Read-Host 'Enter the Probably Stolen game folder (or its Mods folder)'
        $Selected = Resolve-GameRoot $InputPath
        if (-not $Selected) { Write-Warning 'Game EXE or Assembly-CSharp.dll missing at that location.' }
    }
}
if (-not $Selected) { throw 'No valid game folder found. Nothing was changed.' }
Write-Host "Game found: $Selected" -ForegroundColor Cyan

$Managed = Join-Path $Selected 'Probably Stolen_Data\Managed'
foreach ($Name in $RequiredAssemblyNames) {
    if (-not (Test-Path -LiteralPath (Join-Path $Managed $Name) -PathType Leaf)) {
        throw "Missing required game assembly: $Name"
    }
}
if (-not (Test-Path -LiteralPath $Project -PathType Leaf)) { throw 'Source .csproj missing.' }
if (-not (Test-Path -LiteralPath (Join-Path $Stage 'manifest.xml') -PathType Leaf)) { throw 'Staged manifest missing.' }
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET SDK not found.' }

Write-Host 'Building ps_inventory_data_exporter v0.1.16...' -ForegroundColor Cyan
& dotnet build $Project -c Release --nologo "-p:PS_GAME_DIR=$Selected"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed (exit code $LASTEXITCODE)." }
if (-not (Test-Path -LiteralPath $Dll -PathType Leaf)) { throw 'Compiler did not produce the DLL.' }
Copy-Item -LiteralPath $Dll -Destination (Join-Path $Stage 'ps_inventory_data_exporter.dll') -Force
Write-Host 'Build succeeded. Manual installation files are staged in:' -ForegroundColor Green
Write-Host (Join-Path $KitRoot 'MOVE CONTENTS TO MOD FOLDER\Mods')

if ($StageOnly) {
    Write-Host 'StageOnly requested. No game files were changed.' -ForegroundColor Yellow
    exit 0
}

# Do not replace game DLLs while Probably Stolen is running.
if (Get-Process -Name 'Probably Stolen' -ErrorAction SilentlyContinue) {
    Write-Warning 'Probably Stolen is running. Close it and run BUILD.cmd again to auto-install.'
    Write-Host 'The staged mod is ready for manual copy if preferred.'
    exit 0
}

$Mods = Join-Path $Selected 'Mods'
$Destination = Join-Path $Mods 'ps_inventory_data_exporter'
$LegacyFolder = Join-Path $Mods 'ps_ranching_telemetry'
$LegacyDll = Join-Path $Destination 'PSIDE.dll'
$Conflicts = @()
if (Test-Path -LiteralPath $LegacyFolder) { $Conflicts += 'ps_ranching_telemetry (old mod directory)' }
if (Test-Path -LiteralPath $LegacyDll -PathType Leaf) { $Conflicts += 'PSIDE.dll (old DLL)' }
if ($Conflicts.Count -gt 0) {
    Write-Host ''
    Write-Warning ('Older renamed mod files detected: ' + ($Conflicts -join ', '))
    Write-Host 'These can cause two versions to load. Backups will be OUTSIDE Mods.'
    $Response = Read-Host 'Move older conflicting files into a dated backup folder and continue? [y/N]'
    if ($Response -notmatch '^(?i:y|yes)$') {
        Write-Warning 'Automatic installation skipped to avoid duplicate mods. Staged files were not lost.'
        exit 0
    }
    $BackupBase = Join-Path $Selected ('ps_inventory_data_exporter_backups\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    New-Item -ItemType Directory -Path $BackupBase -Force | Out-Null
    if (Test-Path -LiteralPath $LegacyFolder) {
        Move-Item -LiteralPath $LegacyFolder -Destination (Join-Path $BackupBase 'ps_ranching_telemetry') -ErrorAction Stop
    }
    if (Test-Path -LiteralPath $LegacyDll -PathType Leaf) {
        Move-Item -LiteralPath $LegacyDll -Destination (Join-Path $BackupBase 'PSIDE.dll') -ErrorAction Stop
    }
    Write-Host "Old mod files safely backed up to: $BackupBase"
}

# Only the built DLL and manifest are copied, never source, project files, or the stage wrapper.
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $Stage 'manifest.xml') -Destination (Join-Path $Destination 'manifest.xml') -Force
Copy-Item -LiteralPath (Join-Path $Stage 'ps_inventory_data_exporter.dll') -Destination (Join-Path $Destination 'ps_inventory_data_exporter.dll') -Force
Write-Host ''
Write-Host 'INSTALL COMPLETE.' -ForegroundColor Green
Write-Host "Installed to: $Destination"
Write-Host 'Existing GameSlot exports and settings were left untouched.'
