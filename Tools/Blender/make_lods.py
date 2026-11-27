"""Generates LOD1/LOD2 FBX files from a static (unskinned) model with the Decimate modifier.
Usage: blender --background --python Tools/Blender/make_lods.py -- <model.fbx|glb> <out_dir> [--ratios 0.5,0.2]
Skinned characters are NOT decimated here (modifiers break skinning): author their LODs by hand."""
import sys
from pathlib import Path

import bpy

argv = sys.argv[sys.argv.index("--") + 1:]
src, out = Path(argv[0]), Path(argv[1])
ratios = [float(r) for r in (argv[argv.index("--ratios") + 1] if "--ratios" in argv else "0.5,0.2").split(",")]
out.mkdir(parents=True, exist_ok=True)

def load():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    (bpy.ops.import_scene.fbx if src.suffix.lower() == ".fbx" else bpy.ops.import_scene.gltf)(filepath=str(src))

def tris():
    return sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in bpy.context.scene.objects if o.type == "MESH")

load()
if any(o.type == "ARMATURE" for o in bpy.context.scene.objects):
    print("SKIP skinned model"); sys.exit(3)
base = tris()
for index, ratio in enumerate(ratios, start=1):
    load()
    for o in [o for o in bpy.context.scene.objects if o.type == "MESH"]:
        bpy.context.view_layer.objects.active = o
        mod = o.modifiers.new("lod", "DECIMATE"); mod.ratio = ratio
        bpy.ops.object.modifier_apply(modifier=mod.name)
    target = out / f"{src.stem}_LOD{index}.fbx"
    bpy.ops.export_scene.fbx(filepath=str(target), apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, mesh_smooth_type="FACE", add_leaf_bones=False)
    print(f"LOD{index} ratio {ratio}: {base} -> {tris()} tris -> {target.name}")
