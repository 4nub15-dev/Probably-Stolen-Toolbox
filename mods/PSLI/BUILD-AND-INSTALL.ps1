# PS_Livestock_Identifier v0.4.0
# Auto-detects Steam libraries, builds OUTSIDE Mods, stages a manual copy,
# and installs only if the game is closed. Identity files are stored under this mod folder; vanilla save data is not written.
param(
    [Parameter(Position=0)]
    [string]$GameRoot = '',
    [switch]$StageOnly
)

$ErrorActionPreference = 'Stop'
$KitRoot = $PSScriptRoot
$Project = Join-Path $KitRoot 'src\PSLivestockIdentifier.csproj'
$Stage = Join-Path $KitRoot 'MOVE CONTENTS TO MOD FOLDER\Mods\PS_Livestock_Identifier'
$Dll = Join-Path $KitRoot 'src\bin\Release\netstandard2.1\PSLivestockIdentifier.dll'
$RequiredAssemblyNames = @('Assembly-CSharp.dll', 'UnityEngine.dll',
                           'UnityEngine.CoreModule.dll', 'UnityEngine.JSONSerializeModule.dll')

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

# The clean rebrand requires manual removal of the old testing installation.
function Assert-NoOldIdentifier {
    $OldFolder = Join-Path $Selected 'Mods\PS_Rat_Identifier_Tooltip'
    if (Test-Path -LiteralPath $OldFolder) {
        Write-Warning 'Old PS Rat Identifier Tooltip folder detected. Remove it manually before deploying PS Livestock Identifier.'
        throw 'Installation stopped to prevent both identifier mods from loading.'
    }
}
Assert-NoOldIdentifier
$Managed = Join-Path $Selected 'Probably Stolen_Data\Managed'
foreach ($Name in $RequiredAssemblyNames) {
    if (-not (Test-Path -LiteralPath (Join-Path $Managed $Name) -PathType Leaf)) {
        throw "Missing required game assembly: $Name"
    }
}
if (-not (Test-Path -LiteralPath $Project -PathType Leaf)) { throw 'Source .csproj missing.' }
if (-not (Test-Path -LiteralPath (Join-Path $Stage 'manifest.xml') -PathType Leaf)) { throw 'Staged manifest missing.' }
if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) { throw '.NET SDK not found.' }

Write-Host 'Building PS_Livestock_Identifier v0.4.0...' -ForegroundColor Cyan
& dotnet build $Project -c Release --nologo "-p:GameRoot=$Selected"
if ($LASTEXITCODE -ne 0) { throw "dotnet build failed (exit code $LASTEXITCODE)." }
if (-not (Test-Path -LiteralPath $Dll -PathType Leaf)) { throw 'Compiler did not produce the DLL.' }
Copy-Item -LiteralPath $Dll -Destination (Join-Path $Stage 'PSLivestockIdentifier.dll') -Force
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
$Destination = Join-Path $Mods 'PS_Livestock_Identifier'
Assert-NoOldIdentifier

# Preserve this installation's per-slot data and keep its scanner folder clean.
function Test-IsIdentityData($Entry) {
    return ($Entry.PSIsContainer -and $Entry.Name -match '^GameSlot[0-9]+$')
}
$Conflicts = @()
if (Test-Path -LiteralPath $Destination -PathType Container) {
    foreach ($Entry in @(Get-ChildItem -LiteralPath $Destination -Force)) {
        if ((-not (Test-IsIdentityData $Entry)) -and ($Entry.PSIsContainer -or $Entry.Name -notin @('manifest.xml','PSLivestockIdentifier.dll'))) {
            $Conflicts += $Entry
        }
    }
}
if ($Conflicts.Count -gt 0) {
    Write-Warning ('Unexpected files in PS Livestock Identifier: ' + (($Conflicts | ForEach-Object Name) -join ', '))
    $Response = Read-Host 'Back up these files outside Mods before installing? [y/N]'
    if ($Response -notmatch '^(?i:y|yes)$') {
        Write-Warning 'Automatic installation skipped. Staged files are ready for manual copy.'
        exit 0
    }
    $BackupBase = Join-Path $Selected ('PS_Livestock_Identifier_backups\' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
    New-Item -ItemType Directory -Path $BackupBase -Force | Out-Null
    foreach ($Entry in $Conflicts) {
        Move-Item -LiteralPath $Entry.FullName -Destination (Join-Path $BackupBase $Entry.Name) -ErrorAction Stop
    }
    Write-Host "Conflicting files backed up to: $BackupBase"
}
# Only the built DLL and manifest are copied, never source, project files, or the stage wrapper.
New-Item -ItemType Directory -Path $Destination -Force | Out-Null
Copy-Item -LiteralPath (Join-Path $Stage 'manifest.xml') -Destination (Join-Path $Destination 'manifest.xml') -Force
Copy-Item -LiteralPath (Join-Path $Stage 'PSLivestockIdentifier.dll') -Destination (Join-Path $Destination 'PSLivestockIdentifier.dll') -Force
Write-Host ''
Write-Host 'INSTALL COMPLETE.' -ForegroundColor Green
Write-Host "Installed to: $Destination"
Write-Host 'Installation complete. Rat and fish identities use external GameSlot folders; vanilla saves are not modified.'
