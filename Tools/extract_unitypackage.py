"""Extract a .unitypackage (gzip tar) to plain files + .meta, keeping every GUID, without opening Unity.

Usage: python -I Tools/extract_unitypackage.py <package> <out_dir> [--skip SUBSTR ...]
Each asset lands at <out_dir>/<pathname> with its <pathname>.meta, so copying the tree under Assets/
behaves like a package import (prefab/material references survive because GUIDs are unchanged).
Paths are sanitised: absolute paths and '..' segments are refused.
"""
import os
import sys
import tarfile


def safe_join(root, rel):
    rel = rel.replace("\\", "/")
    if rel.startswith("/") or ":" in rel or any(part == ".." for part in rel.split("/")):
        raise ValueError(f"unsafe path in package: {rel!r}")
    return os.path.join(root, *rel.split("/"))


def main(package, out_dir, skips):
    entries = {}  # guid -> {"pathname":..., "asset": TarInfo, "meta": TarInfo}
    with tarfile.open(package, "r:gz") as tar:
        for member in tar:
            parts = member.name.strip("./").split("/")
            if len(parts) != 2 or not member.isfile():
                continue
            guid, leaf = parts
            slot = entries.setdefault(guid, {})
            if leaf == "pathname":
                slot["pathname"] = tar.extractfile(member).read().decode("utf-8", "replace").splitlines()[0].strip()
            elif leaf in ("asset", "asset.meta"):
                slot[leaf] = member
    written = skipped = 0
    with tarfile.open(package, "r:gz") as tar:
        wanted = {}
        for guid, slot in entries.items():
            name = slot.get("pathname")
            if not name or any(s.lower() in name.lower() for s in skips):
                skipped += 1
                continue
            for leaf, suffix in (("asset", ""), ("asset.meta", ".meta")):
                if leaf in slot:
                    wanted[slot[leaf].name] = safe_join(out_dir, name + suffix)
        for member in tar:
            target = wanted.get(member.name)
            if target is None:
                continue
            os.makedirs(os.path.dirname(target), exist_ok=True)
            with tar.extractfile(member) as src, open(target, "wb") as dst:
                while True:
                    chunk = src.read(1 << 20)
                    if not chunk:
                        break
                    dst.write(chunk)
            written += 1
    print(f"written {written} files, skipped {skipped} assets -> {out_dir}")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        sys.exit(__doc__)
    args = sys.argv[3:]
    skip = [args[i + 1] for i, a in enumerate(args) if a == "--skip" and i + 1 < len(args)]
    main(sys.argv[1], sys.argv[2], skip)
