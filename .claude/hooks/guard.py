import json, re, sys

# PreToolUse hook for Bash: refuses commands the project forbids without the user's approval.
try:
    data = json.load(sys.stdin)
except Exception:
    sys.exit(0)

command = (data.get("tool_input") or {}).get("command", "") or ""
rules = [
    (r"\bgit\s+push\b", "git push is not allowed without the user's approval"),
    (r"\bgit\s+reset\s+--hard\b", "git reset --hard would destroy local work"),
    (r"\bgit\s+clean\s+-[a-z]*f", "git clean -f would delete untracked files"),
    (r"--force(-with-lease)?\b", "force flags are not allowed"),
]
for pattern, reason in rules:
    if re.search(pattern, command):
        print(json.dumps({"hookSpecificOutput": {"hookEventName": "PreToolUse", "permissionDecision": "deny", "permissionDecisionReason": "DEADZONE guard: " + reason}}))
        sys.exit(0)
sys.exit(0)
