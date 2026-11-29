#!/usr/bin/env python3
"""Selective, GUID-preserving extraction from a .unitypackage (read-only on the source).

A .unitypackage is a gzipped tar of <guid>/{pathname,asset,asset.meta}. This tool picks the
requested prefabs plus every asset they reference (materials, meshes, textures), keeps the
original .meta files (so GUID references stay valid) and writes them under a new root.

Usage:
  python -I Tools/fab_unitypackage_extract.py <package> <out_dir> --from-root Assets/Construction_Package \
      --to-root Assets/_Game/Art/Fab/Construction --prefabs SM_Crate_01a SM_Roadblock_01a ...
  python -I Tools/fab_unitypackage_extract.py <package> --list
Re-running is idempotent: identical files are skipped, nothing outside <out_dir> is touched.
"""
from __future__ import annotations

import argparse
import json
import re
import sys
import tarfile
from pathlib import Path

GUID_RE = re.compile(rb"guid:\s*([0-9a-f]{32})")
TEXT_EXT = {".prefab", ".mat", ".asset", ".controller", ".anim", ".overrideController", ".shadergraph"}


def read_package(path: Path) -> dict[str, dict]:
    entries: dict[str, dict] = {}
    with tarfile.open(path, "r:gz") as tar:
        for member in tar:
            parts = member.name.strip("./").split("/")
            if len(parts) != 2 or not member.isfile():
                continue
            guid, kind = parts
            data = tar.extractfile(member).read()
            entry = entries.setdefault(guid, {})
            if kind == "pathname":
                entry["path"] = data.decode("utf-8", "replace").splitlines()[0]
            elif kind in ("asset", "asset.meta"):
                entry[kind] = data
    return {g: e for g, e in entries.items() if "path" in e}


def references(entry: dict) -> set[str]:
    refs: set[str] = set()
    path = entry["path"]
    if Path(path).suffix in TEXT_EXT and "asset" in entry:
        refs.update(m.decode() for m in GUID_RE.findall(entry["asset"]))
    if "asset.meta" in entry:  # e.g. FBX externalObjects material remaps
        refs.update(m.decode() for m in GUID_RE.findall(entry["asset.meta"]))
    return refs


def closure(entries: dict[str, dict], roots: list[str]) -> set[str]:
    seen: set[str] = set()
    stack = list(roots)
    while stack:
        guid = stack.pop()
        if guid in seen or guid not in entries:
            continue
        seen.add(guid)
        stack.extend(references(entries[guid]))
    return seen


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("package", type=Path)
    ap.add_argument("out_dir", type=Path, nargs="?")
    ap.add_argument("--list", action="store_true")
    ap.add_argument("--from-root", default="Assets")
    ap.add_argument("--to-root", default="Assets")
    ap.add_argument("--prefabs", nargs="*", default=[])
    ap.add_argument("--manifest", type=Path)
    args = ap.parse_args()

    entries = read_package(args.package)
    if args.list:
        for e in sorted(entries.values(), key=lambda e: e["path"]):
            print(e["path"])
        return 0
    if not args.out_dir or not args.prefabs:
        ap.error("out_dir and --prefabs are required unless --list")

    by_name = {Path(e["path"]).stem: g for g, e in entries.items() if e["path"].endswith(".prefab")}
    missing = [p for p in args.prefabs if p not in by_name]
    if missing:
        print("Missing prefabs:", ", ".join(missing), file=sys.stderr)
        return 2

    picked = closure(entries, [by_name[p] for p in args.prefabs])
    written, skipped, files = 0, 0, []
    for guid in sorted(picked, key=lambda g: entries[g]["path"]):
        e = entries[guid]
        src = e["path"]
        if not src.startswith(args.from_root):
            continue  # built-in / package shader references resolve outside the package
        rel = args.to_root + src[len(args.from_root):]
        target = args.out_dir / rel
        for kind, suffix in (("asset", ""), ("asset.meta", ".meta")):
            if kind not in e:
                continue
            dest = Path(str(target) + suffix)
            dest.parent.mkdir(parents=True, exist_ok=True)
            if dest.exists() and dest.read_bytes() == e[kind]:
                skipped += 1
                continue
            dest.write_bytes(e[kind])
            written += 1
        files.append({"guid": guid, "source": src, "target": rel, "bytes": len(e.get("asset", b""))})

    if args.manifest:
        args.manifest.parent.mkdir(parents=True, exist_ok=True)
        args.manifest.write_text(json.dumps({"package": args.package.name, "prefabs": args.prefabs,
                                             "files": files}, indent=1), encoding="utf-8")
    total = sum(f["bytes"] for f in files)
    print(f"Assets: {len(files)} ({total / 1e6:.1f} MB) · written {written} · unchanged {skipped}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
