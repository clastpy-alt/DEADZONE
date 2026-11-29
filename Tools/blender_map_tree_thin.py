# GFX-005: map-scale tree from Mountain Terrain tree_01 — keeps whole leaf cards (deletes a share of them) and decimates only the bark.
# blender -b --factory-startup --python Tools/blender_map_tree_thin.py -- <src.fbx> <dst.fbx> <leaf_keep_ratio, e.g. 0.3>
import bpy,bmesh,sys,random
a=sys.argv[sys.argv.index('--')+1:]; src,dst,keep=a[0],a[1],float(a[2])
bpy.ops.wm.read_factory_settings(use_empty=True)
try: bpy.ops.wm.fbx_import(filepath=src)
except Exception: bpy.ops.import_scene.fbx(filepath=src)
o=[o for o in bpy.data.objects if o.type=='MESH'][0]
me=o.data
names=[m.name.lower() for m in me.materials]
leaf_idx={i for i,n in enumerate(names) if 'leaf' in n}
bm=bmesh.new(); bm.from_mesh(me); bm.faces.ensure_lookup_table()
def tris(fs): return sum(len(f.verts)-2 for f in fs)
leaf=[f for f in bm.faces if f.material_index in leaf_idx]; bark=[f for f in bm.faces if f.material_index not in leaf_idx]
print('DZ_T2 mats',names,'leaf tris',tris(leaf),'bark tris',tris(bark))
# leaf cards = connected islands of leaf faces; keep a deterministic random subset (shapes stay intact)
seen=set(); islands=[]
for f in leaf:
    if f.index in seen: continue
    stack=[f]; isl=[]; seen.add(f.index)
    while stack:
        g=stack.pop(); isl.append(g)
        for e in g.edges:
            for h in e.link_faces:
                if h.index not in seen and h.material_index in leaf_idx: seen.add(h.index); stack.append(h)
    islands.append(isl)
random.seed(7); random.shuffle(islands)
drop=islands[int(len(islands)*keep):]
bmesh.ops.delete(bm, geom=[f for isl in drop for f in isl], context='FACES_ONLY')
bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context='VERTS')
bm.to_mesh(me); bm.free()
print('DZ_T2 leaf islands',len(islands),'kept',int(len(islands)*keep))
# trunk: light collapse only on bark faces via vertex group
bpy.context.view_layer.objects.active=o; o.select_set(True)
me.calc_loop_triangles(); print('DZ_T2 total after leaf thinning',len(me.loop_triangles))
bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='DESELECT')
for i,n in enumerate(names):
    if i not in leaf_idx:
        o.active_material_index=i; bpy.ops.object.material_slot_select()
bpy.ops.mesh.decimate(ratio=0.2)
bpy.ops.object.mode_set(mode='OBJECT')
# Stand the tree up: make the longest axis Blender Z (up), crown (leaf cards) on top.
import mathutils, math
dims=list(o.dimensions)
tall=dims.index(max(dims))
if tall==1: me.transform(mathutils.Matrix.Rotation(math.radians(90),4,'X'))
elif tall==0: me.transform(mathutils.Matrix.Rotation(math.radians(-90),4,'Y'))
me.update()
leafz=[v.co.z for p in me.polygons if p.material_index in leaf_idx for v in [me.vertices[i] for i in p.vertices]]
allz=[v.co.z for v in me.vertices]
if leafz and sum(leafz)/len(leafz) < sum(allz)/len(allz):
    me.transform(mathutils.Matrix.Rotation(math.radians(180),4,'X')); me.update()
o.rotation_euler=(0,0,0); o.scale=(1,1,1)
me.calc_loop_triangles(); print('DZ_T2 final tris',len(me.loop_triangles),'dims',[round(d,2) for d in o.dimensions])
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, object_types={'MESH'}, apply_unit_scale=True, bake_space_transform=True, mesh_smooth_type='FACE', add_leaf_bones=False, bake_anim=False)
print('DZ_T2 exported')
