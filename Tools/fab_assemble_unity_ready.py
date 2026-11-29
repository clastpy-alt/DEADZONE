#!/usr/bin/env python3
"""Builds the Unity-ready copy of an extracted Fab subset and optionally installs it into the project.

  python -I Tools/fab_assemble_unity_ready.py <source_tree> <optimized_tree> <unity_ready_tree> [--install <project_root>]

<source_tree>    output of fab_unitypackage_extract.py (original files + original .meta)
<optimized_tree> output of blender_fab_measure_textures.py (downscaled .png textures, same relative paths)
Textures are swapped for their optimized .png and the original .meta is kept (renamed), so every GUID
reference (materials -> textures, prefabs -> meshes) stays valid. Import settings are enforced in Unity by
FabConstructionImportRules. Idempotent: identical files are skipped. Never touches the source trees.
"""
from __future__ import annotations

import argparse
import shutil
import sys
from pathlib import Path

TEXTURE_EXT = {".tga", ".png", ".exr", ".jpg"}


def copy_if_changed(src: Path, dest: Path) -> bool:
    if dest.exists() and dest.stat().st_size == src.stat().st_size and dest.read_bytes() == src.read_bytes():
        return False
    dest.parent.mkdir(parents=True, exist_ok=True)
    shutil.copyfile(src, dest)
    return True


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("source", type=Path)
    ap.add_argument("optimized", type=Path)
    ap.add_argument("unity_ready", type=Path)
    ap.add_argument("--install", type=Path)
    args = ap.parse_args()

    written = unchanged = 0
    for src in sorted(args.source.rglob("*")):
        if not src.is_file() or src.suffix == ".meta":
            continue
        rel = src.relative_to(args.source)
        meta = Path(str(src) + ".meta")
        if src.suffix.lower() in TEXTURE_EXT:
            opt = args.optimized / rel.with_suffix(".png")
            if not opt.exists():
                print(f"missing optimized texture: {rel}", file=sys.stderr)
                return 2
            pairs = [(opt, args.unity_ready / rel.with_suffix(".png")),
                     (meta, args.unity_ready / (rel.with_suffix(".png").as_posix() + ".meta"))]
        else:
            pairs = [(src, args.unity_ready / rel), (meta, args.unity_ready / (rel.as_posix() + ".meta"))]
        for a, b in pairs:
            if not a.exists():
                continue
            if copy_if_changed(a, b):
                written += 1
            else:
                unchanged += 1

    installed = 0
    if args.install:
        for f in sorted(args.unity_ready.rglob("*")):
            if f.is_file() and copy_if_changed(f, args.install / f.relative_to(args.unity_ready)):
                installed += 1
    print(f"unity-ready written {written}, unchanged {unchanged}; installed {installed}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
