#!/usr/bin/env python3
"""Compatibility wrapper: line-number prefix repair now lives in Tools/file_integrity.py.

  python -I Tools/fix_repo_line_prefix.py            -> file_integrity.py --fix
  python -I Tools/fix_repo_line_prefix.py --dry-run  -> file_integrity.py (check only)
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import file_integrity  # noqa: E402

if __name__ == "__main__":
    dry = "--dry-run" in sys.argv
    sys.exit(file_integrity.main([] if dry else ["--fix"]))
