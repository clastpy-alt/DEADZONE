#!/usr/bin/env python3
"""DEADZONE file integrity gate.

Finds and repairs pasted line-number prefixes ("12\t12\t12\t...") and validates
JSON, C# (bracket balance) and Markdown (code fences) plus merge-conflict markers.

Usage:
  python -I Tools/file_integrity.py                # check tracked + untracked text files, exit 1 on problems
  python -I Tools/file_integrity.py --fix          # repair line-number prefixes first, then check
  python -I Tools/file_integrity.py --staged       # check staged (index) content only (git pre-commit hook)
  python -I Tools/file_integrity.py [--fix] FILE.. # check the given files
"""
from __future__ import annotations

import json
import re
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TEXT_EXT = {".cs", ".md", ".json", ".asmdef", ".asmref", ".ps1", ".py", ".cmd", ".uss", ".uxml",
            ".shader", ".hlsl", ".yml", ".yaml", ".txt"}
JSON_EXT = {".json", ".asmdef", ".asmref"}
SKIP_PARTS = {"Library", "Temp", "Logs", "Builds", "obj", "UserSettings", "ArtSource", ".git", "node_modules"}

PREFIX = re.compile(r"^((?:\d+\t)+)(.*)$", re.S)
BARE = re.compile(r"^(\d+)[ \t]*$")
CONFLICT = re.compile(r"^(<<<<<<< |>>>>>>> |=======$)")


# ---------------------------------------------------------------- line-number prefixes
def _line_number(line: str) -> tuple[int | None, bool]:
    """Returns (number, repeated) when the line looks like 'N\\t...' or a bare 'N'."""
    m = PREFIX.match(line)
    if m:
        nums = m.group(1).rstrip("\t").split("\t")
        return int(nums[0]), len(nums) > 1 and len(set(nums)) == 1
    b = BARE.match(line)
    return (int(b.group(1)), False) if b else (None, False)


def corrupt_lines(lines: list[str]) -> list[int]:
    """Indexes of lines that carry a pasted line-number prefix.

    A line counts only when it is part of a numbered run (neighbour is N-1 or N+1) or repeats the
    same number ('7\\t7\\t7\\t'), so a single legitimate '3\\tfoo' or a bare '5' is left alone."""
    info = [_line_number(l) for l in lines]
    bad: list[int] = []
    for i, (n, repeated) in enumerate(info):
        if n is None:
            continue
        prev_n = info[i - 1][0] if i > 0 else None
        next_n = info[i + 1][0] if i + 1 < len(info) else None
        in_run = prev_n == n - 1 or next_n == n + 1
        self_numbered = n == i + 1  # carries exactly its own line number: residue of an earlier partial repair
        if in_run or self_numbered or (repeated and PREFIX.match(lines[i])):
            bad.append(i)
    return bad


def repair_text(text: str) -> tuple[str, int]:
    bom = "﻿" if text.startswith("﻿") else ""
    text = text[len(bom):]
    newline = "\r\n" if "\r\n" in text else "\n"
    lines = text.split(newline)
    bad = corrupt_lines(lines)
    for i in bad:
        m = PREFIX.match(lines[i])
        rest = m.group(2) if m else ""
        b = BARE.match(rest)
        # A blank line pasted three times ends as 'N\tN\tN' -> the stripped remainder is the bare number N itself.
        if b and m and int(b.group(1)) == int(m.group(1).split("\t")[0]):
            rest = ""
        lines[i] = rest
    return bom + newline.join(lines), len(bad)


# ---------------------------------------------------------------- validators
def check_json(text: str) -> str | None:
    try:
        json.loads(text.lstrip("﻿"))
    except json.JSONDecodeError as e:
        return f"invalid JSON: {e.msg} (line {e.lineno}, col {e.colno})"
    return None


def check_csharp(text: str) -> str | None:
    """Bracket balance outside comments, strings and char literals (catches truncated/duplicated edits)."""
    pairs = {")": "(", "]": "[", "}": "{"}
    stack: list[tuple[str, int]] = []
    i, n, line = 0, len(text), 1
    interp: list[int] = []  # brace depth markers for $"..{..}.." strings

    def skip_string(j: int, verbatim: bool, interpolated: bool) -> int:
        nonlocal line
        while j < n:
            c = text[j]
            if c == "\n":
                line += 1
            if verbatim and c == '"' and j + 1 < n and text[j + 1] == '"':
                j += 2
                continue
            if not verbatim and c == "\\":
                j += 2
                continue
            if interpolated and c == "{":
                if j + 1 < n and text[j + 1] == "{":
                    j += 2
                    continue
                return -(j + 1)  # hand control back: code hole starts
            if c == '"':
                return j + 1
            if not verbatim and c == "\n":
                return j + 1
            j += 1
        return j

    resume: list[tuple[bool, bool]] = []  # string kinds waiting for their '}' to close a hole
    while i < n:
        c = text[i]
        if c == "\n":
            line += 1
            i += 1
        elif text.startswith("//", i):
            j = text.find("\n", i)
            i = n if j < 0 else j
        elif text.startswith("/*", i):
            j = text.find("*/", i + 2)
            end = n if j < 0 else j + 2
            line += text.count("\n", i, end)
            i = end
        elif c in "$@" or c == '"':
            m = re.match(r'(\$@|@\$|\$|@)?"', text[i:i + 3])
            if not m:
                i += 1
                continue
            prefix = m.group(1) or ""
            verbatim, interpolated = "@" in prefix, "$" in prefix
            r = skip_string(i + len(m.group(0)), verbatim, interpolated)
            if r < 0:
                resume.append((verbatim, interpolated))
                interp.append(len(stack))
                stack.append(("{", line))
                i = -r
            else:
                i = r
        elif c == "'":
            m = re.match(r"'(\\.[^']*|[^'\\])'", text[i:i + 12])
            i += len(m.group(0)) if m else 1
        elif c in "([{":
            stack.append((c, line))
            i += 1
        elif c in ")]}":
            if not stack or stack[-1][0] != pairs[c]:
                return f"unbalanced '{c}' at line {line}"
            stack.pop()
            i += 1
            if c == "}" and interp and interp[-1] == len(stack):
                interp.pop()
                verbatim, interpolated = resume.pop()
                r = skip_string(i, verbatim, interpolated)
                if r < 0:
                    resume.append((verbatim, interpolated))
                    interp.append(len(stack))
                    stack.append(("{", line))
                    i = -r
                else:
                    i = r
        else:
            i += 1
    if stack:
        ch, ln = stack[-1]
        return f"unclosed '{ch}' opened at line {ln}"
    return None


def check_markdown(text: str) -> str | None:
    fences = sum(1 for l in text.splitlines() if l.lstrip().startswith("```"))
    return "odd number of ``` code fences" if fences % 2 else None


def check_text(rel: str, text: str) -> list[str]:
    problems: list[str] = []
    text = text.lstrip("﻿")
    lines = text.splitlines()
    bad = corrupt_lines(lines)
    if bad:
        problems.append(f"line-number prefix corruption on {len(bad)} line(s), first at line {bad[0] + 1}")
    ext = Path(rel).suffix.lower()
    if ext != ".md":
        for ln, l in enumerate(lines, 1):
            if CONFLICT.match(l) and (l != "=======" or ext == ".cs"):
                problems.append(f"merge conflict marker at line {ln}")
                break
    if bad:
        return problems  # structure checks would only repeat the same root cause
    validator = {".cs": check_csharp, ".md": check_markdown}.get(ext)
    if ext in JSON_EXT:
        validator = check_json
    if validator:
        msg = validator(text)
        if msg:
            problems.append(msg)
    return problems


# ---------------------------------------------------------------- file selection
def _git(*args: str) -> list[str]:
    out = subprocess.run(["git", "-C", str(ROOT), *args], capture_output=True, text=True, encoding="utf-8")
    return [l for l in out.stdout.split("\0" if "-z" in args else "\n") if l]


def _wanted(rel: str) -> bool:
    p = Path(rel)
    if p.suffix.lower() not in TEXT_EXT or SKIP_PARTS.intersection(p.parts):
        return False
    return not rel.startswith("Packages/com.coplaydev.unity-mcp/")  # vendored third-party package


def repo_files() -> list[str]:
    return [r for r in _git("ls-files", "-z", "-co", "--exclude-standard") if _wanted(r)]


def staged_files() -> list[str]:
    return [r for r in _git("diff", "--cached", "--name-only", "-z", "--diff-filter=ACMR") if _wanted(r)]


def read(rel: str, staged: bool) -> str | None:
    if staged:
        out = subprocess.run(["git", "-C", str(ROOT), "show", f":{rel}"], capture_output=True)
        data = out.stdout
    else:
        path = ROOT / rel
        if not path.is_file():
            return None
        data = path.read_bytes()
    try:
        return data.decode("utf-8")
    except UnicodeDecodeError as e:
        raise ValueError(f"not valid UTF-8 at byte {e.start}") from e


def main(argv: list[str]) -> int:
    fix = "--fix" in argv
    staged = "--staged" in argv
    explicit = [a for a in argv if not a.startswith("--")]
    if explicit:
        files = []
        for a in explicit:
            p = Path(a).resolve()
            files.append(p.relative_to(ROOT).as_posix() if p.is_relative_to(ROOT) else str(p))
    else:
        files = staged_files() if staged else repo_files()

    failed = repaired = 0
    for rel in files:
        try:
            text = read(rel, staged)
        except ValueError as e:
            print(f"[FAIL] {rel}: {e}")
            failed += 1
            continue
        if text is None:
            continue
        if fix and not staged:
            fixed, count = repair_text(text)
            if count:
                (ROOT / rel).write_bytes(fixed.encode("utf-8"))
                print(f"[FIXED] {rel}: removed line-number prefix from {count} line(s)")
                repaired += 1
                text = fixed
        problems = check_text(rel, text)
        if problems:
            failed += 1
            for p in problems:
                print(f"[FAIL] {rel}: {p}")
    print(f"file_integrity: {len(files)} file(s) checked, {repaired} repaired, {failed} with problems")
    if failed and staged:
        print("Commit blocked. Repair with: python -I Tools/file_integrity.py --fix  (then git add)")
    return 1 if failed else 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
