"""Blender background helper for Fab asset preparation (originals are never modified).

blender -b --factory-startup --python Tools/blender_fab_measure_textures.py -- <src_root> <out_root> <report.json> [colour_max=1024] [data_max=512]

1. Imports every .fbx under <src_root> into an empty scene and records real triangle counts.
2. Writes every .tga/.png texture as a downscaled PNG under <out_root> (same relative path, .png),
   colour + normal maps <= 1024 px, packed data maps (_MS/_AO/_DISP/_EMM) <= 512 px.
   Pixel data is saved raw (no view transform); alpha (URP smoothness) is kept.
"""
import json
import sys
from pathlib import Path

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
src_root, out_root, report_path = Path(argv[0]), Path(argv[1]), Path(argv[2])
COLOUR_MAX = int(argv[3]) if len(argv) > 3 else 1024
DATA_MAX = int(argv[4]) if len(argv) > 4 else 512
DATA_SUFFIXES = ("_MS", "_AO", "_DISP", "_EMM", "_OCCLUSIONROUGHNESSMETALLIC")
report = {"meshes": {}, "textures": {}}


def clear_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def import_fbx(path: Path):
    if hasattr(bpy.ops.wm, "fbx_import"):
        try:
            return bpy.ops.wm.fbx_import(filepath=str(path))
        except Exception:
            pass
    return bpy.ops.import_scene.fbx(filepath=str(path))


for fbx in sorted(src_root.rglob("*.fbx")):
    clear_scene()
    import_fbx(fbx)
    tris = 0
    meshes = 0
    for obj in bpy.data.objects:
        if obj.type != "MESH":
            continue
        meshes += 1
        mesh = obj.data
        mesh.calc_loop_triangles()
        tris += len(mesh.loop_triangles)
    report["meshes"][fbx.relative_to(src_root).as_posix()] = {"objects": meshes, "triangles": tris}

clear_scene()
for tex in sorted(p for p in src_root.rglob("*") if p.suffix.lower() in (".tga", ".png")):
    rel = tex.relative_to(src_root)
    dest = out_root / rel.with_suffix(".png")
    dest.parent.mkdir(parents=True, exist_ok=True)
    img = bpy.data.images.load(str(tex))
    img.colorspace_settings.name = "Non-Color"
    w, h = img.size
    limit = DATA_MAX if tex.stem.upper().endswith(DATA_SUFFIXES) else COLOUR_MAX
    scale = min(1.0, limit / max(w, h)) if max(w, h) else 1.0
    nw, nh = max(1, int(w * scale)), max(1, int(h * scale))
    if (nw, nh) != (w, h):
        img.scale(nw, nh)
    img.filepath_raw = str(dest)
    img.file_format = "PNG"
    img.save()
    report["textures"][rel.as_posix()] = {"from": [w, h], "to": [nw, nh], "channels": img.channels,
                                          "bytes_in": tex.stat().st_size, "bytes_out": dest.stat().st_size}
    bpy.data.images.remove(img)

report_path.parent.mkdir(parents=True, exist_ok=True)
report_path.write_text(json.dumps(report, indent=1), encoding="utf-8")
print("DZ_DONE meshes=%d textures=%d" % (len(report["meshes"]), len(report["textures"])))
