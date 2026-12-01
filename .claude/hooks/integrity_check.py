"""PostToolUse hook (Write|Edit|MultiEdit): repairs pasted line-number prefixes in the file just written
and reports JSON / C# / Markdown structure problems back to the agent (exit 2 = feedback to the model)."""
import json
import os
import sys
from pathlib import Path

ROOT = Path(os.environ.get("CLAUDE_PROJECT_DIR") or Path(__file__).resolve().parents[2])
sys.path.insert(0, str(ROOT / "Tools"))

try:
    import file_integrity as fi
except Exception:  # the gate must never break editing
    sys.exit(0)


def main() -> int:
    try:
        data = json.load(sys.stdin)
    except Exception:
        return 0
    raw = (data.get("tool_input") or {}).get("file_path") or ""
    if not raw:
        return 0
    path = Path(raw).resolve()
    try:
        rel = path.relative_to(ROOT.resolve()).as_posix()
    except ValueError:
        return 0
    if not path.is_file() or not fi._wanted(rel):
        return 0
    try:
        text = path.read_bytes().decode("utf-8")
    except UnicodeDecodeError:
        print(f"[file_integrity] {rel}: not valid UTF-8 - rewrite the file as UTF-8.", file=sys.stderr)
        return 2
    messages = []
    fixed, count = fi.repair_text(text)
    if count:
        path.write_bytes(fixed.encode("utf-8"))
        messages.append(f"{rel}: removed pasted line-number prefixes from {count} line(s) automatically. "
                        "Never copy Read output prefixes ('12\\t') into file content.")
        text = fixed
    messages += [f"{rel}: {p}" for p in fi.check_text(rel, text)]
    if messages:
        print("[file_integrity] " + "\n[file_integrity] ".join(messages), file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    sys.exit(main())
