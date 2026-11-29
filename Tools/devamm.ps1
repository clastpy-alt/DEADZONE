# DEADZONE devamm - helper for the autonomous development loop (.claude/skills/devamm/SKILL.md).
# It never edits game code, never approves permissions, never pushes. It reads the task queue in 00_DASHBOARD.md,
# keeps a project lock and session limits in .devamm/ (git-ignored) and reports machine resources.
#
#   pwsh -File Tools/devamm.ps1                      # dry run: selection + safety checks, changes nothing
#   pwsh -File Tools/devamm.ps1 -Mode Select         # JSON of the next task
#   pwsh -File Tools/devamm.ps1 -Mode Begin -Owner <session>     # take the lock, start/continue the session
#   pwsh -File Tools/devamm.ps1 -Mode Tick  -Owner <session>     # one task finished: count it, check limits
#   pwsh -File Tools/devamm.ps1 -Mode End   -Owner <session> -Reason "..."   # release the lock
#   pwsh -File Tools/devamm.ps1 -Mode SetStatus -Id DZ-001 -Status x -Commit abc1234
#   pwsh -File Tools/devamm.ps1 -Mode Resources
param(
    [ValidateSet('DryRun', 'Select', 'Begin', 'Tick', 'End', 'SetStatus', 'Resources', 'Status')][string]$Mode = 'DryRun',
    [string]$Owner = '',
    [string]$Id = '',
    [ValidateSet('', ' ', '/', 'x', '!', '?')][string]$Status = '',
    [string]$Commit = '',
    [string]$Reason = '',
    [double]$MaxHours = 16,
    [int]$MaxTasks = 40
)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$dashboard = Join-Path $root '00_DASHBOARD.md'
$stateDir = Join-Path $root '.devamm'
$lockFile = Join-Path $stateDir 'lock.json'
$sessionFile = Join-Path $stateDir 'session.json'
$LockStaleHours = 18

# ---------------------------------------------------------------- queue

function Get-Queue {
    $text = Get-Content $dashboard -Raw -Encoding UTF8
    $m = [regex]::Match($text, '<!-- devamm:queue:start -->(.*?)<!-- devamm:queue:end -->', 'Singleline')
    if (-not $m.Success) { throw "00_DASHBOARD.md has no devamm queue markers" }
    $tasks = @()
    $order = 0
    foreach ($line in ($m.Groups[1].Value -split "`r?`n")) {
        $t = [regex]::Match($line, '^- \[(?<st>[ /x!?])\] (?<p>P[0-4]) · (?<id>(?:DZ|GFX)-\d+) ·(?<title>.+?) · bağımlı: (?<deps>.+?) · onay: (?<ok>\S+)(?<rest>.*)$')
        if (-not $t.Success) { continue }
        $deps = @()
        if ($t.Groups['deps'].Value.Trim() -notin @('—', '-', '')) { $deps = @($t.Groups['deps'].Value -split '[,\s]+' | Where-Object { $_ -match '^(?:DZ|GFX)-\d+$' }) }
        $tasks += [pscustomobject]@{
            Status = $t.Groups['st'].Value; Priority = $t.Groups['p'].Value; Id = $t.Groups['id'].Value
            Title = $t.Groups['title'].Value.Trim(); Deps = $deps; Approved = ($t.Groups['ok'].Value -eq 'evet'); Order = $order++
        }
    }
    return $tasks
}

function Select-NextTask($tasks) {
    $done = @($tasks | Where-Object Status -eq 'x' | ForEach-Object Id)
    $result = foreach ($task in $tasks) {
        $reason = $null
        if ($task.Status -eq 'x') { $reason = 'tamamlandı' }
        elseif ($task.Status -eq '!') { $reason = 'engellendi' }
        elseif ($task.Status -eq '?') { $reason = 'kullanıcı kararı gerekiyor' }
        elseif (-not $task.Approved) { $reason = 'onaylanmamış (yalnız öneri)' }
        else {
            $missing = @($task.Deps | Where-Object { $_ -notin $done })
            if ($missing.Count -gt 0) { $reason = 'bağımlılık bekliyor: ' + ($missing -join ', ') }
        }
        [pscustomobject]@{ Task = $task; Reason = $reason }
    }
    # In progress first (resume), then priority, then the order in the dashboard.
    $ready = $result | Where-Object { -not $_.Reason } | Sort-Object @{ e = { if ($_.Task.Status -eq '/') { 0 } else { 1 } } }, @{ e = { $_.Task.Priority } }, @{ e = { $_.Task.Order } }
    return [pscustomobject]@{ Next = ($ready | Select-Object -First 1).Task; All = $result }
}

# ---------------------------------------------------------------- lock and session

function Read-Json($path) { if (Test-Path $path) { Get-Content $path -Raw | ConvertFrom-Json } else { $null } }
function Write-Json($path, $value) { New-Item -ItemType Directory -Force $stateDir | Out-Null; $value | ConvertTo-Json -Depth 5 | Set-Content $path -Encoding UTF8 }

function Get-LockState {
    $lock = Read-Json $lockFile
    if ($null -eq $lock) { return [pscustomobject]@{ Held = $false; Owner = ''; Stale = $false; AgeHours = 0 } }
    $age = ((Get-Date).ToUniversalTime() - [datetime]$lock.since).TotalHours
    [pscustomobject]@{ Held = $true; Owner = $lock.owner; Stale = ($age -gt $LockStaleHours); AgeHours = [math]::Round($age, 2) }
}

function Get-Session {
    $s = Read-Json $sessionFile
    if ($null -eq $s) { return $null }
    $hours = ((Get-Date).ToUniversalTime() - [datetime]$s.startUtc).TotalHours
    $s | Add-Member -NotePropertyName hoursUsed -NotePropertyValue ([math]::Round($hours, 2)) -Force
    $s | Add-Member -NotePropertyName limitReached -NotePropertyValue ($hours -ge $s.maxHours -or $s.tasksDone -ge $s.maxTasks) -Force
    return $s
}

# ---------------------------------------------------------------- resources

function Get-Resources {
    $os = Get-CimInstance Win32_OperatingSystem
    $freeRam = [math]::Round($os.FreePhysicalMemory / 1MB, 2)
    $disk = [math]::Round((Get-PSDrive -Name (Split-Path $root -Qualifier).TrimEnd(':')).Free / 1GB, 1)
    $heavy = @(Get-Process Unity, Blender, UnrealEditor -ErrorAction SilentlyContinue | ForEach-Object { "$($_.ProcessName)#$($_.Id)" })
    [pscustomobject]@{
        FreeRamGB = $freeRam; FreeDiskGB = $disk; HeavyProcesses = $heavy
        UnityBatchAllowed = ($heavy.Count -eq 0 -and $freeRam -ge 6 -and $disk -ge 15)
        BuildAllowed = ($heavy.Count -eq 0 -and $freeRam -ge 6 -and $disk -ge 20)
        Advice = if ($heavy.Count -gt 0) { 'Ağır süreç açık: yalnız kod/belge işleri; Unity batch başlatma.' } elseif ($freeRam -lt 6) { 'RAM düşük: hafif işlere geç.' } else { 'Unity batch test/build için uygun.' }
    }
}

# ---------------------------------------------------------------- safety checks (dry run)

function Test-Safety {
    $checks = @()
    $settings = Get-Content (Join-Path $root '.claude/settings.json') -Raw | ConvertFrom-Json
    $matchers = @($settings.hooks.PreToolUse | ForEach-Object matcher)
    $checks += [pscustomobject]@{ Check = 'Push koruması Bash+PowerShell'; Ok = ($matchers -contains 'Bash|PowerShell') }
    # The guard is executed with a push payload built at run time (the literal never appears on a command line).
    $payload = @{ tool_name = 'PowerShell'; tool_input = @{ command = ('git ' + 'push origin main') } } | ConvertTo-Json -Compress
    $out = $payload | python (Join-Path $root '.claude/hooks/guard.py')
    $checks += [pscustomobject]@{ Check = 'Guard push isteğini reddediyor'; Ok = ($out -match '"permissionDecision": "deny"') }
    $cmd = Get-Content (Join-Path $root 'devamm.cmd') -Raw
    $checks += [pscustomobject]@{ Check = 'devamm.cmd izinleri atlamıyor'; Ok = ($cmd -notmatch 'dangerously|skip-permissions|bypassPermissions') }
    $skill = Join-Path $root '.claude/skills/devamm/SKILL.md'
    $checks += [pscustomobject]@{ Check = 'devamm becerisi var (name: devamm)'; Ok = ((Test-Path $skill) -and ((Get-Content $skill -Raw) -match '(?m)^name: devamm\s*$')) }
    $hook = '{"prompt":"devamm"}' | python (Join-Path $root '.claude/hooks/devamm_prompt.py')
    $checks += [pscustomobject]@{ Check = '"devamm" yazımı beceriyi tetikliyor'; Ok = ($hook -match "skill='devamm'") }
    $none = '{"prompt":"merhaba"}' | python (Join-Path $root '.claude/hooks/devamm_prompt.py')
    $checks += [pscustomobject]@{ Check = 'Başka mesajlar tetiklemiyor'; Ok = [string]::IsNullOrWhiteSpace($none) }
    $ignored = (git -C $root check-ignore .devamm/lock.json) -ne $null
    $checks += [pscustomobject]@{ Check = '.devamm/ git dışında'; Ok = $ignored }
    return $checks
}

# ---------------------------------------------------------------- modes

switch ($Mode) {
    'Select' {
        $sel = Select-NextTask (Get-Queue)
        if ($null -eq $sel.Next) { '{"next":null}' } else { $sel.Next | ConvertTo-Json -Compress }
    }
    'Resources' { Get-Resources | Format-List }
    'Status' { [pscustomobject]@{ Lock = Get-LockState; Session = Get-Session } | ConvertTo-Json -Depth 4 }
    'Begin' {
        if (-not $Owner) { throw '-Owner is required' }
        $lock = Get-LockState
        if ($lock.Held -and -not $lock.Stale -and $lock.Owner -ne $Owner) { Write-Host "[LOCKED] project lock held by '$($lock.Owner)' for $($lock.AgeHours) h - another agent is working; stop."; exit 4 }
        Write-Json $lockFile @{ owner = $Owner; since = (Get-Date).ToUniversalTime().ToString('o'); host = $env:COMPUTERNAME }
        $s = Get-Session
        if ($null -eq $s -or $s.owner -ne $Owner) {
            Write-Json $sessionFile @{ owner = $Owner; startUtc = (Get-Date).ToUniversalTime().ToString('o'); tasksDone = 0; maxHours = $MaxHours; maxTasks = $MaxTasks }
            $s = Get-Session
        }
        Write-Host "[OK] lock taken by '$Owner'; session $($s.hoursUsed) h / $($s.maxHours) h, $($s.tasksDone) / $($s.maxTasks) tasks"
        if ($s.limitReached) { Write-Host '[LIMIT] session limit reached: checkpoint and stop.'; exit 5 }
    }
    'Tick' {
        $s = Get-Session
        if ($null -eq $s -or $s.owner -ne $Owner) { throw 'no session for this owner; run -Mode Begin first' }
        $raw = Read-Json $sessionFile
        $raw.tasksDone = [int]$raw.tasksDone + 1
        Write-Json $sessionFile $raw
        $s = Get-Session
        Write-Host "[OK] tasks $($s.tasksDone) / $($s.maxTasks), $($s.hoursUsed) h / $($s.maxHours) h"
        if ($s.limitReached) { Write-Host '[LIMIT] session limit reached: checkpoint and stop.'; exit 5 }
    }
    'End' {
        $lock = Get-LockState
        if ($lock.Held -and $lock.Owner -eq $Owner) { Remove-Item $lockFile -Force }
        Write-Host "[OK] lock released. Reason: $Reason"
    }
    'SetStatus' {
        if (-not $Id -or -not $Status) { throw '-Id and -Status are required' }
        $text = Get-Content $dashboard -Raw -Encoding UTF8
        $pattern = '(?m)^- \[[ /x!?]\] (P[0-4] · ' + [regex]::Escape($Id) + ' · .*)$'
        if (-not [regex]::IsMatch($text, $pattern)) { throw "task $Id not found" }
        $text = [regex]::Replace($text, $pattern, { param($m) "- [$Status] " + $m.Groups[1].Value })
        if ($Commit) { $text = [regex]::Replace($text, '(?m)^(- \[[ /x!?]\] P[0-4] · ' + [regex]::Escape($Id) + ' · .*· commit: )[^·\r\n]*', { param($m) $m.Groups[1].Value + $Commit }) }
        [IO.File]::WriteAllText($dashboard, $text, [Text.UTF8Encoding]::new($false))
        Write-Host "[OK] $Id -> [$Status]$(if ($Commit) { " commit $Commit" })"
    }
    'DryRun' {
        Write-Host '=== devamm DRY RUN (nothing is changed) ==='
        $tasks = Get-Queue
        $sel = Select-NextTask $tasks
        Write-Host "`n-- Görev kuyruğu ($($tasks.Count))"
        foreach ($r in $sel.All) { Write-Host ("  [{0}] {1} {2}  {3}{4}" -f $r.Task.Status, $r.Task.Priority, $r.Task.Id, $r.Task.Title, $(if ($r.Reason) { "  -> atlanır: $($r.Reason)" } else { '  -> uygun' })) }
        Write-Host "`n-- Seçilen görev: $(if ($sel.Next) { "$($sel.Next.Id) ($($sel.Next.Priority)) $($sel.Next.Title)" } else { 'YOK -> güvenli dur' })"
        $res = Get-Resources
        Write-Host "`n-- Kaynaklar: boş RAM $($res.FreeRamGB) GB, disk $($res.FreeDiskGB) GB, ağır süreç: $(if ($res.HeavyProcesses) { $res.HeavyProcesses -join ', ' } else { 'yok' }) -> $($res.Advice)"
        $lock = Get-LockState
        Write-Host "-- Proje kilidi: $(if ($lock.Held) { "tutuluyor ($($lock.Owner), $($lock.AgeHours) sa$(if ($lock.Stale) { ', BAYAT' }))" } else { 'boş' })"
        $s = Get-Session
        Write-Host "-- Oturum: $(if ($s) { "$($s.tasksDone)/$($s.maxTasks) görev, $($s.hoursUsed)/$($s.maxHours) sa" } else { 'başlamamış' }) (sınır $MaxHours sa / $MaxTasks görev)"
        Write-Host "`n-- Güvenlik denetimleri"
        $checks = Test-Safety
        foreach ($c in $checks) { Write-Host ("  [{0}] {1}" -f $(if ($c.Ok) { 'OK' } else { 'FAIL' }), $c.Check) }
        if (@($checks | Where-Object { -not $_.Ok }).Count -gt 0) { Write-Host "`n[FAIL] güvenlik denetimi başarısız"; exit 1 }
        Write-Host "`n[PASS] dry run tamam"
    }
}
