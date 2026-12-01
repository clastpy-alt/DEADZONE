# DEADZONE local backup: code and licensed assets are backed up SEPARATELY.
#   1. Code: full git history as a single verified bundle (restore: git clone <bundle> DEADZONE).
#   2. Licensed / non-redistributable assets (git-ignored Fab, Asset Store, NoAI renders): a zip that is NEVER pushed or shared,
#      plus a SHA-256 manifest. Personal backup only - see ASSET_REGISTER.md for each license.
# Nothing is deleted; every run writes a new time-stamped set.
# Usage: pwsh -NoProfile -ExecutionPolicy Bypass -File Tools/backup_local.ps1 [-Destination C:\GameDev\Backups\DEADZONE]
param([string]$Destination = 'C:\GameDev\Backups\DEADZONE')
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$stamp = Get-Date -Format 'yyyyMMdd-HHmm'
New-Item -ItemType Directory -Force $Destination | Out-Null

# ---- 1. code bundle
$bundle = Join-Path $Destination "DEADZONE_code_$stamp.bundle"
git -C $root bundle create $bundle --all 2>&1 | Out-Null
git -C $root bundle verify $bundle 2>&1 | Out-Null
if ($LASTEXITCODE -ne 0) { Write-Host "[FAIL] git bundle verify"; exit 1 }
$commit = (git -C $root rev-parse --short HEAD).Trim()
Write-Host ("[OK] code bundle {0} ({1:N1} MB, HEAD {2})" -f $bundle, ((Get-Item $bundle).Length / 1MB), $commit)

# ---- 2. licensed assets (git-ignored content folders; caches and generated files excluded)
$cache = '^(Library|Temp|Logs|obj|UserSettings|Builds|Reports|\.vs|\.serena|\.devamm|\.cloud-tools)(/|$)|\.csproj$|\.slnx?$'
$ignored = git -C $root status --short --ignored --porcelain | Where-Object { $_ -like '!! *' } |
    ForEach-Object { $_.Substring(3).Trim('"').TrimEnd('/') } | Where-Object { $_ -notmatch $cache }
$paths = $ignored | ForEach-Object { Join-Path $root $_ } | Where-Object { Test-Path -LiteralPath $_ }
if (-not $paths) { Write-Host '[OK] no licensed assets to back up'; exit 0 }

$zip = Join-Path $Destination "DEADZONE_licensed_assets_$stamp.zip"
$staging = Join-Path ([IO.Path]::GetTempPath()) "dz-assets-$stamp"
New-Item -ItemType Directory -Force $staging | Out-Null
try {
    foreach ($p in $paths) {
        $rel = [IO.Path]::GetRelativePath($root, $p)
        $target = Join-Path $staging $rel
        New-Item -ItemType Directory -Force (Split-Path -Parent $target) | Out-Null
        Copy-Item -LiteralPath $p -Destination $target -Recurse -Force
    }
    Compress-Archive -Path (Join-Path $staging '*') -DestinationPath $zip -CompressionLevel Optimal -Force
    $manifest = [IO.Path]::ChangeExtension($zip, '.sha256.txt')
    $lines = @("DEADZONE licensed asset backup $stamp (HEAD $commit)",
        'PERSONAL BACKUP ONLY - third-party licenses forbid redistribution. Do not upload to GitHub or share. Licenses: ASSET_REGISTER.md',
        "zip SHA256 $((Get-FileHash $zip -Algorithm SHA256).Hash)", '', 'Contents:')
    $lines += Get-ChildItem $staging -Recurse -File | ForEach-Object {
        '{0}  {1}' -f (Get-FileHash $_.FullName -Algorithm SHA256).Hash, [IO.Path]::GetRelativePath($staging, $_.FullName) }
    Set-Content -Path $manifest -Value $lines -Encoding utf8
    Write-Host ("[OK] licensed assets {0} ({1:N1} MB, {2} top-level paths), manifest {3}" -f $zip, ((Get-Item $zip).Length / 1MB), $paths.Count, $manifest)
}
finally { Remove-Item -Recurse -Force $staging -ErrorAction SilentlyContinue }
