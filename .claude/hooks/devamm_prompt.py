import json, sys

# UserPromptSubmit hook: a prompt that is only "devamm" (no slash) starts the autonomous loop, exactly like /devamm.
# It only adds context; it never approves tools, never answers permission prompts and never changes settings.
try:
    data = json.load(sys.stdin)
except Exception:
    sys.exit(0)

prompt = (data.get("prompt") or "").strip().lower()
words = prompt.split()
if words and words[0] in ("devamm", "devamm.", "devamm!") and len(words) <= 3:
    args = " ".join(words[1:])
    context = (
        "DEADZONE devamm: the user typed the permanent 'devamm' command. Invoke the project skill 'devamm' now "
        "(Skill tool, skill='devamm'" + (", args='" + args + "'" if args else "") + ") and follow it. "
        "Do not ask for a new task description."
    )
    print(json.dumps({"hookSpecificOutput": {"hookEventName": "UserPromptSubmit", "additionalContext": context}}))
sys.exit(0)
