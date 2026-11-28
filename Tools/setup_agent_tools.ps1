# Workspace-local Beads and Unity sample setup for Windows and Linux.
#Requires -Version 7.0
param(
    [switch]$SkipBeads,
    [switch]$SkipAddressables
)

$ErrorActionPreference = 'Stop'
$toolHome = Join-Path (Split-Path -Parent $PSScriptRoot) '.cloud-tools'
New-Item -ItemType Directory -Path $toolHome -Force | Out-Null

function Invoke-Checked {
    param([string]$Program, [string[]]$Arguments)
    & $Program @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "$Program exited with code $LASTEXITCODE."
    }
}

if (!$SkipBeads) {
    $version = '1.3.4'
    $architecture = switch ([System.Runtime.InteropServices.RuntimeInformation]::OSArchitecture) {
        X64 { 'amd64' }
        Arm64 { 'arm64' }
        default { throw 'Beads setup supports x64 and arm64.' }
    }
    if ($IsWindows) {
        $target = "windows_$architecture"
        $extension = 'zip'
        $binaryName = 'bd.exe'
    } elseif ($IsLinux) {
        $target = "linux_$architecture"
        $extension = 'tar.gz'
        $binaryName = 'bd'
    } else {
        throw 'Beads setup supports Windows and Linux.'
    }
    $expectedHash = @{
        windows_amd64 = 'e66e7b66c0d1ac6a878951462edddb4a177532aff3fc22989daac115feaaef11'
        windows_arm64 = '51de3ebe5b60e7dc6d4fe2817c7085cd593a33ad78d8dae9ce0f054457d80547'
        linux_amd64 = '175c26904bde3ff9168d2282ff6b56f17b17f60c22fa5acb3dacc9fb3465303a'
        linux_arm64 = 'f4ee6eb3ec79bb2d7eb9d717c73efbcb6fa763cc70f726b4d055b72afdd68ad5'
    }[$target]
    $binaryRoot = Join-Path $toolHome "beads-$version-$target"
    $beadsBinary = Join-Path $binaryRoot $binaryName

    if (!(Test-Path -LiteralPath $beadsBinary -PathType Leaf)) {
        $asset = 'beads_{0}_{1}.{2}' -f $version, $target, $extension
        $download = Join-Path $toolHome $asset
        if (!(Test-Path -LiteralPath $download -PathType Leaf)) {
            $releaseUrl = "https://github.com/gastownhall/beads/releases/download/v$version/$asset"
            Invoke-WebRequest -Uri $releaseUrl -OutFile "$download.partial" -TimeoutSec 120
            Move-Item -LiteralPath "$download.partial" -Destination $download
        }
        if ((Get-FileHash -LiteralPath $download -Algorithm SHA256).Hash -ne $expectedHash) {
            throw "SHA-256 mismatch for $download. Inspect the cached archive before retrying."
        }
        New-Item -ItemType Directory -Path $binaryRoot -Force | Out-Null
        if ($IsWindows) {
            Expand-Archive -LiteralPath $download -DestinationPath $binaryRoot -Force
        } else {
            Invoke-Checked tar @('-xzf', $download, '-C', $binaryRoot)
        }
    }

    $beadsWorkspace = Join-Path $toolHome 'beads-workspace'
    if (!(Test-Path -LiteralPath (Join-Path $beadsWorkspace '.git'))) {
        Invoke-Checked git @('init', '--quiet', $beadsWorkspace)
    }
    $previousDoltRoot = $env:DOLT_ROOT_PATH
    $previousMetrics = $env:BD_DISABLE_METRICS
    Push-Location -LiteralPath $beadsWorkspace
    try {
        $env:DOLT_ROOT_PATH = $toolHome
        $env:BD_DISABLE_METRICS = '1'
        Invoke-Checked $beadsBinary @('--version')
        Invoke-Checked $beadsBinary @('init', '--init-if-missing', '--non-interactive', '--skip-hooks', '--skip-agents', '--prefix', 'dz')
        Invoke-Checked $beadsBinary @('ready', '--json')
    } finally {
        Pop-Location
        $env:DOLT_ROOT_PATH = $previousDoltRoot
        $env:BD_DISABLE_METRICS = $previousMetrics
    }
    Write-Host "Beads binary: $beadsBinary"
    Write-Host "Beads workspace (-C): $beadsWorkspace"
    Write-Host "Beads DOLT_ROOT_PATH: $toolHome"
}

if (!$SkipAddressables) {
    $sampleUrl = 'https://github.com/Unity-Technologies/Addressables-Sample.git'
    $sampleCommit = '3112f7dc30f30d4c118a03de9c3d7ccc56e89bb2'
    $samplePath = Join-Path $toolHome 'Addressables-Sample'
    $sampleVersion = Join-Path $samplePath 'Basic/Basic AssetReference/ProjectSettings/ProjectVersion.txt'
    if (!(Test-Path -LiteralPath $samplePath)) {
        Invoke-Checked git @('clone', '--filter=blob:none', '--no-checkout', '--depth=1', $sampleUrl, $samplePath)
    }
    $origin = Invoke-Checked git @('-C', $samplePath, 'remote', 'get-url', 'origin')
    if ($origin -ne $sampleUrl) {
        throw "Unexpected Addressables origin in $samplePath."
    }
    $head = Invoke-Checked git @('-C', $samplePath, 'rev-parse', 'HEAD')
    $sparseFile = Join-Path $samplePath '.git/info/sparse-checkout'
    if ($head -ne $sampleCommit -and (Test-Path -LiteralPath $sparseFile)) {
        throw "Existing Addressables checkout has a different revision. Inspect $samplePath."
    }
    if (!(Test-Path -LiteralPath $sampleVersion)) {
        if ($head -ne $sampleCommit) {
            Invoke-Checked git @('-C', $samplePath, 'fetch', '--depth=1', 'origin', $sampleCommit)
        }
        Invoke-Checked git @('-C', $samplePath, 'sparse-checkout', 'set', '--cone', 'Basic/Basic AssetReference', 'Basic/Scene Loading')
        Invoke-Checked git @('-C', $samplePath, 'checkout', '--detach', $sampleCommit)
    }
    if (!(Test-Path -LiteralPath $sampleVersion)) {
        throw "Addressables sample project was not found under $samplePath."
    }
    Write-Host "Addressables reference: $samplePath ($sampleCommit)"
}
