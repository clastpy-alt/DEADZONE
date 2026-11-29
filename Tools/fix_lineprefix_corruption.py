"""Remove accidental 'N\\tN\\t' line prefixes from markdown/ps1 corrupted by editor tools. Run: python -I Tools/fix_lineprefix_corruption.py [files...]"""
import re
import sys
from pathlib import Path

root = Path(__file__).resolve().parents[1]
paths = [Path(a) for a in sys.argv[1:]] if len(sys.argv) > 1 else [
    root / "BUG_TRACKER.md",
    root / "NEXT_TASK.md",
    root / "DEVELOPMENT_LOG.md",
]
pat = re.compile(r"(?m)^\d+\t\d+\t")


def fix(p: Path) -> bool:
    text = p.read_text(encoding="utf-8")
    new = pat.sub("", text)
    new = re.sub(r"(?m)^\d+\t", "", new)
    if new == text:
        return False
    p.write_text(new, encoding="utf-8")
    return True


if __name__ == "__main__":
    for path in paths:
        if not path.is_file():
            print("skip", path)
            continue
        print(path.name, "OK" if fix(path) else "unchanged")