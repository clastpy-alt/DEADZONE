"""Read-only summary of a .unitypackage (gzip tar) without extracting or importing it.

Usage: python -I Tools/inspect_unitypackage.py <package> [--list PATTERN]
Prints asset count, size per extension, top folders, models/animations/shaders. Never writes files.
"""
import sys
import tarfile
from collections import defaultdict


def main(path, pattern=None):
    names = {}   # guid -> pathname
    sizes = {}   # guid -> asset byte size
    with tarfile.open(path, "r:gz") as tar:
        for member in tar:
            parts = member.name.strip("./").split("/")
            if len(parts) != 2:
                continue
            guid, leaf = parts
            if leaf == "pathname":
                names[guid] = tar.extractfile(member).read().decode("utf-8", "replace").splitlines()[0].strip()
            elif leaf == "asset":
                sizes[guid] = member.size
    by_ext = defaultdict(lambda: [0, 0])
    folders = defaultdict(int)
    for guid, name in names.items():
        size = sizes.get(guid)
        if size is None:
            continue  # folder entry
        ext = name.rsplit(".", 1)[-1].lower() if "." in name.rsplit("/", 1)[-1] else "(none)"
        by_ext[ext][0] += 1
        by_ext[ext][1] += size
        segs = name.split("/")
        folders["/".join(segs[:3])] += size
    total = sum(v[1] for v in by_ext.values())
    print(f"package: {path}")
    print(f"assets: {sum(v[0] for v in by_ext.values())}  total: {total / 1e6:.1f} MB")
    print("by extension (count, MB):")
    for ext, (count, size) in sorted(by_ext.items(), key=lambda kv: -kv[1][1]):
        print(f"  .{ext:<12} {count:5d}  {size / 1e6:9.1f}")
    print("top folders (MB):")
    for folder, size in sorted(folders.items(), key=lambda kv: -kv[1])[:15]:
        print(f"  {size / 1e6:9.1f}  {folder}")
    interesting = ("fbx", "anim", "controller", "prefab", "unity", "shader", "shadergraph", "mat", "asmdef", "cs")
    for ext in interesting:
        files = sorted(n for g, n in names.items() if g in sizes and n.lower().endswith("." + ext))
        if files:
            print(f"{ext} ({len(files)}): " + "; ".join(files[:12]) + (" ..." if len(files) > 12 else ""))
    if pattern:
        for name in sorted(n for n in names.values() if pattern.lower() in n.lower()):
            print("  match:", name)


if __name__ == "__main__":
    if len(sys.argv) < 2:
        sys.exit(__doc__)
    pat = sys.argv[sys.argv.index("--list") + 1] if "--list" in sys.argv else None
    main(sys.argv[1], pat)
