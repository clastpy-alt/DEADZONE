"""Exports every collection named Bld_*/Chr_* of the open .blend to FBX (Unity-ready: metres, apply transform, no leaf bones)
and, with --glb, also to GLB. Usage: blender --background file.blend --python Tools/Blender/export_fbx.py -- <out_dir> [--glb]"""
import sys
from pathlib import Path

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
out = Path(argv[0]); out.mkdir(parents=True, exist_ok=True)
for col in bpy.data.collections:
    if not col.name.startswith(("Bld_", "Chr_")): continue
    bpy.ops.object.select_all(action="DESELECT")
    for o in col.all_objects: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(out / (col.name + ".fbx")), use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
    if "--glb" in argv:
        bpy.ops.export_scene.gltf(filepath=str(out / (col.name + ".glb")), use_selection=True, export_format="GLB")
    print("exported", col.name)
