#!/usr/bin/env python3
"""Strip accidental duplicate line-number tab prefixes (bad Write tool paste)."""
from __future__ import annotations

import re
import sys
from pathlib import Path

PATTERN = re.compile(r"(?m)^(?:\d+\t)+")
ROOT = Path(__file__).resolve().parents[1]


def targets() -> list[Path]:
    paths: list[Path] = list(ROOT.glob("*.md"))
    for rel in ("Assets/_Game/Scripts", "Assets/_Game/Tests", "Tools"):
        folder = ROOT / rel
        if folder.is_dir():
            paths.extend(folder.rglob("*.cs"))
            paths.extend(folder.rglob("*.ps1"))
            paths.extend(folder.rglob("*.py"))
    fab = ROOT / "Docs" / "FabManifests" / "library.json"
    if fab.is_file():
        paths.append(fab)
    return paths


def clean(text: str) -> str:
    lines: list[str] = []
    for line in text.splitlines():
        if re.match(r"^\d+\s*$", line):
            continue
        lines.append(PATTERN.sub("", line))
    return "\n".join(lines) + ("\n" if text.endswith("\n") else "")


def main() -> int:
    repaired = 0
    for path in targets():
        text = path.read_text(encoding="utf-8")
        fixed = clean(text)
        if fixed == text:
            continue
        path.write_text(fixed, encoding="utf-8", newline="\n")
        repaired += 1
        print(f"Repaired {path.relative_to(ROOT)}")
    print(f"Done. Repaired {repaired} file(s).")
    return 0


if __name__ == "__main__":
    sys.exit(main())