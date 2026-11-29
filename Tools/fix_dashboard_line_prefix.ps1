# One-shot repair for markdown files corrupted with duplicate line-number tab prefixes (e.g. 1\t1\t1\t# Title).
# Usage: pwsh -NoProfile -File Tools/fix_dashboard_line_prefix.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$pattern = '(?m)^(?:\d+\t)+'
$targets = @(
    '00_DASHBOARD.md', 'NEXT_TASK.md', 'TASK_STATUS.md', 'DEVELOPMENT_LOG.md',
    'BUG_TRACKER.md', 'AI_TOOLCHAIN.md', 'AUTONOMOUS_SESSION_REPORT.md'
)
$repaired = 0
foreach ($rel in $targets) {
    $path = Join-Path $root $rel
    if (-not (Test-Path -LiteralPath $path)) { continue }
    $text = [IO.File]::ReadAllText($path)
    $fixed = [regex]::Replace($text, $pattern, '')
    if ($fixed -eq $text) { continue }
    [IO.File]::WriteAllText($path, $fixed, [Text.UTF8Encoding]::new($false))
    $repaired++
    Write-Host "Repaired $rel"
}
if ($repaired -eq 0) { Write-Host 'No duplicate prefix columns found.'; exit 0 }
Write-Host "Done. Repaired $repaired file(s)."