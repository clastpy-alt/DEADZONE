# Removes accidental duplicate line-number tab prefixes from repo text (bad Write tool paste).
# Usage: pwsh -NoProfile -ExecutionPolicy Bypass -File Tools/fix_repo_line_prefix.ps1
# Or:    python -I Tools/fix_repo_line_prefix.py
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$pattern = '(?m)^(?:\d+\t)+'
$paths = @()
$paths += Get-ChildItem -LiteralPath $root -Filter '*.md' -File | ForEach-Object { $_.FullName }
foreach ($dir in @('Assets\_Game\Scripts', 'Assets\_Game\Tests')) {
    $full = Join-Path $root $dir
    if (Test-Path -LiteralPath $full) {
        $paths += Get-ChildItem -LiteralPath $full -Filter '*.cs' -Recurse -File | ForEach-Object { $_.FullName }
    }
}
$repaired = 0
foreach ($path in $paths) {
    $text = [IO.File]::ReadAllText($path)
    $fixed = [regex]::Replace($text, $pattern, '')
    if ($fixed -eq $text) { continue }
    [IO.File]::WriteAllText($path, $fixed, [Text.UTF8Encoding]::new($false))
    $repaired++
    $rel = $path.Substring($root.Length).TrimStart('\', '/')
    Write-Host "Repaired $rel"
}
Write-Host "Done. Repaired $repaired file(s)."
if ($repaired -gt 0) { exit 0 }
Write-Host 'No duplicate prefix columns found.'
exit 0