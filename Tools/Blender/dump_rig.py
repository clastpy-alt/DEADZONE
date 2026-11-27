"""Prints bone head/tail positions (armature space) and mesh bounds of an FBX. Usage: blender -b --python dump_rig.py -- <fbx>"""
import sys

import bpy

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=sys.argv[sys.argv.index("--") + 1])
for o in bpy.context.scene.objects:
    print("OBJ", o.name, o.type, tuple(round(v, 3) for v in o.location), tuple(round(v, 3) for v in o.rotation_euler), tuple(round(v, 3) for v in o.scale), tuple(round(v, 3) for v in o.dimensions))
    if o.type == "ARMATURE":
        for b in o.data.bones:
            print("BONE", b.name, tuple(round(v, 3) for v in b.head_local), tuple(round(v, 3) for v in b.tail_local), b.parent.name if b.parent else None)
