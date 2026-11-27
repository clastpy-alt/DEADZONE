"""Cleans an exported commander FBX and re-exports it for the Humanoid pipeline.
Removes stray helper meshes (e.g. 'Icosphere' export leftovers), keeps rig + actions, exports metres/no leaf bones.
Usage: blender --background --python Tools/Blender/clean_character.py -- <in.fbx> <out.fbx>"""
import sys

import bpy

src, dst = sys.argv[sys.argv.index("--") + 1:][:2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src, automatic_bone_orientation=False)
skinned = {o for o in bpy.context.scene.objects if o.type == "MESH" and any(m.type == "ARMATURE" for m in o.modifiers)}
for o in [o for o in bpy.context.scene.objects if o.type == "MESH" and o not in skinned]:
    print("REMOVED stray mesh", o.name, len(o.data.polygons), "faces")
    bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.export_scene.fbx(filepath=dst, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=False, add_leaf_bones=False,
                         bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, mesh_smooth_type="FACE",
                         object_types={"ARMATURE", "MESH"}, path_mode="COPY", embed_textures=False)
print("EXPORTED", dst)
