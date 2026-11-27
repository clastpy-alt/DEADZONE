import io, os, sys

# SessionStart hook: puts the current task in front of the model so a new session continues where the last one stopped.
root = os.environ.get("CLAUDE_PROJECT_DIR", os.getcwd())
path = os.path.join(root, "NEXT_TASK.md")
try:
    with io.open(path, encoding="utf-8") as f:
        lines = f.read().splitlines()[:25]
    sys.stdout.write("DEADZONE session start. Read CLAUDE.md, NEXT_TASK.md, TASK_STATUS.md. NEXT_TASK.md (first lines):\n" + "\n".join(lines) + "\n")
except Exception:
    pass
