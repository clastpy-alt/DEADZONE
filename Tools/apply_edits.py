"""Small helper used during the long session: exact-string edits that preserve CRLF/LF per file. Not part of the game."""
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent / "Assets" / "_Game"


def edit(rel, pairs, root=ROOT):
    p = root / rel
    s = p.read_text(encoding="utf-8")
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    for old, new in pairs:
        if old not in s:
            raise SystemExit(f"NOT FOUND in {rel}: {old[:70]!r}")
        s = s.replace(old, new, 1)
    if crlf:
        s = s.replace("\n", "\r\n")
    p.write_text(s, encoding="utf-8", newline="")
    print("edited", rel)
