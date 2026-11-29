# GFX-005: backdrop copy of Mountain Terrain mountain_terrain_01 (terrain decimates cleanly; the original is kept).
# blender -b --factory-startup --python Tools/blender_map_mountain_decimate.py -- <src.fbx> <dst.fbx> <ratio, e.g. 0.3>
import bpy, sys
a = sys.argv[sys.argv.index('--') + 1:]
src, dst, ratio = a[0], a[1], float(a[2])
bpy.ops.wm.read_factory_settings(use_empty=True)
try: bpy.ops.wm.fbx_import(filepath=src)
except Exception: bpy.ops.import_scene.fbx(filepath=src)
for o in [o for o in bpy.data.objects if o.type == 'MESH']:
    o.data.calc_loop_triangles(); before = len(o.data.loop_triangles)
    m = o.modifiers.new('dec', 'DECIMATE'); m.ratio = ratio
    bpy.context.view_layer.objects.active = o; o.select_set(True)
    bpy.ops.object.modifier_apply(modifier='dec')
    # Unity reads Blender's Y axis as its up axis for these copies (same as the map tree): put the height on Blender -Y (Unity flips Y on import without bake).
    import mathutils, math
    o.data.transform(mathutils.Matrix.Rotation(math.radians(90), 4, 'X')); o.data.update()
    o.data.calc_loop_triangles(); print('DZ_MTN', o.name, before, '->', len(o.data.loop_triangles))
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'MESH'}, apply_unit_scale=True, bake_space_transform=True,
                         mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
