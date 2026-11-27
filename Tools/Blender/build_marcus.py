"""PHASE 09.5 quality sample: Marcus (commander) rebuilt around the EXISTING rig so the 8 existing animation clips keep working.
Front faces -Y. Usage: blender --background --python Tools/Blender/build_marcus.py -- <old_fbx_with_rig> <out_dir>"""
import math
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import dz_lib as dz
from mathutils import Vector

old_fbx, out = sys.argv[sys.argv.index("--") + 1:][:2]
out = Path(out)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=old_fbx)
rig = next(o for o in bpy.context.scene.objects if o.type == "ARMATURE")
for o in [o for o in bpy.context.scene.objects if o.type == "MESH"]:
    bpy.data.objects.remove(o, do_unlink=True)

k = dz.Kit("Marcus_Q", ["Body"])
V = Vector


# ------------------------------------------------------------------ helpers
def tube(name, path, key, n=10, cap=True, smooth=True):
    """Loft elliptical rings along a path of (point, rx, ry) triples (rx across, ry front-back)."""
    rings = []
    for i, (p, rx, ry) in enumerate(path):
        a = path[min(i + 1, len(path) - 1)][0] - path[max(i - 1, 0)][0]
        a = a.normalized()
        side = V((1, 0, 0)) - a * a.x
        if side.length < 1e-4:
            side = V((0, 1, 0))
        side.normalize()
        fwd = a.cross(side).normalized()
        rings.append([p + side * math.cos(t) * rx + fwd * math.sin(t) * ry for t in [2 * math.pi * j / n for j in range(n)]])
    return k.hull(name, rings, key, smooth=smooth)


def limb(name, a, b, ra, rb, key, mid=None, n=10):
    """Tapered limb from a to b; mid = (t, scale) adds a muscle bulge."""
    path = []
    steps = 4
    for i in range(steps + 1):
        t = i / steps
        scale = 1.0 + (mid[1] - 1.0) * math.sin(t * math.pi) if mid else 1.0
        r = (ra + (rb - ra) * t) * scale
        path.append((a.lerp(b, t), r, r * 0.92))
    return tube(name, path, key, n)


def scale_about(objs, center, factor):
    from mathutils import Matrix
    m = Matrix.Translation(center) @ Matrix.Scale(factor, 4) @ Matrix.Translation(-center)
    for o in objs:
        o.data.transform(o.matrix_world)
        o.matrix_world = Matrix.Identity(4)
        o.data.transform(m)


def blend_weights(obj, a, b, bone_a, bone_b, t0, t1):
    """Smooth skin weights between two bones along a->b (t0..t1 transition window)."""
    ga = obj.vertex_groups.get(bone_a) or obj.vertex_groups.new(name=bone_a)
    gb = obj.vertex_groups.get(bone_b) or obj.vertex_groups.new(name=bone_b)
    axis = (b - a)
    length2 = axis.length_squared
    for v in obj.data.vertices:
        t = max(0.0, min(1.0, (v.co - a).dot(axis) / length2))
        s = max(0.0, min(1.0, (t - t0) / max(1e-5, t1 - t0)))
        s = s * s * (3 - 2 * s)
        ga.add([v.index], 1.0 - s, "REPLACE")
        gb.add([v.index], s, "REPLACE")


def rigid(obj, bone):
    g = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
    g.add([v.index for v in obj.data.vertices], 1.0, "REPLACE")


def box(name, x, y, z, w, d, h, key, bone, bevel=0.012):
    o = k.box(name, x, y, z, w, d, h, key, bevel, base=False)
    rigid(o, bone)
    return o


def put(obj, bone):
    rigid(obj, bone)
    return obj


# ------------------------------------------------------------------ torso, hips, neck, head
def hips():
    path = [(V((0, 0, 0.84)), 0.155, 0.10), (V((0, 0, 0.92)), 0.175, 0.115), (V((0, 0, 1.02)), 0.165, 0.11), (V((0, 0, 1.12)), 0.15, 0.10)]
    o = tube("Pelvis", path, "Cloth")
    blend_weights(o, V((0, 0, 0.84)), V((0, 0, 1.12)), "Hips", "Spine", 0.4, 0.95)


hips()
torso = tube("Torso", [(V((0, 0, 1.08)), 0.15, 0.10), (V((0, 0, 1.25)), 0.165, 0.11), (V((0, 0, 1.42)), 0.20, 0.125), (V((0, 0, 1.56)), 0.235, 0.125), (V((0, 0, 1.62)), 0.17, 0.10)], "Cloth")
blend_weights(torso, V((0, 0, 1.08)), V((0, 0, 1.62)), "Spine", "Chest", 0.35, 0.75)
neck = tube("Neck", [(V((0, 0, 1.6)), 0.062, 0.06), (V((0, 0, 1.7)), 0.058, 0.056)], "Skin", 10)
blend_weights(neck, V((0, 0, 1.6)), V((0, 0, 1.7)), "Neck", "Head", 0.4, 1.0)

# head (stylised: large, readable at distance)
head_start = len(k.parts["Body"])
head = k.sphere("Head", 0, -0.006, 1.8, 0.108, 0.118, 0.128, "Skin", 20, 14)
put(head, "Head")
put(k.box("Jaw", 0, -0.045, 1.7, 0.15, 0.1, 0.075, "Skin", 0.025, base=False), "Head")
put(k.box("Brow", 0, -0.098, 1.82, 0.17, 0.045, 0.035, "SkinDark", 0.012, base=False), "Head")
put(k.box("Nose", 0, -0.125, 1.775, 0.03, 0.05, 0.075, "Skin", 0.01, base=False), "Head")
for sx in (-1, 1):
    put(k.box("Eye", sx * 0.04, -0.108, 1.802, 0.034, 0.02, 0.016, "Visor", 0.004, base=False), "Head")
    put(k.sphere("Ear", sx * 0.108, 0.0, 1.78, 0.018, 0.028, 0.04, "SkinDark", 8, 6), "Head")
    put(k.box("Sideburn", sx * 0.1, -0.03, 1.77, 0.02, 0.05, 0.08, "Hair", 0.008, base=False), "Head")
put(k.box("Mouth shadow", 0, -0.112, 1.705, 0.06, 0.02, 0.012, "SkinDark", 0.004, base=False), "Head")
# beret + badge
beret = k.sphere("Beret", 0.012, 0.0, 1.9, 0.125, 0.135, 0.06, "Vest", 18, 8)
beret.rotation_euler = (0, math.radians(-6), math.radians(4))
bpy.context.view_layer.objects.active = beret
bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
put(beret, "Head")
put(k.box("Beret band", 0, 0.0, 1.855, 0.222, 0.235, 0.03, "Leather", 0.01, base=False), "Head")
put(k.box("Beret badge", -0.045, -0.128, 1.905, 0.04, 0.012, 0.045, "Accent", 0.004, base=False), "Head")

scale_about(k.parts["Body"][head_start:], V((0, 0, 1.66)), 1.2)

# ------------------------------------------------------------------ arms and legs (joint positions come from the rig)
for side, sx in (("L", -1), ("R", 1)):
    sh = V((sx * 0.25, 0.0, 1.5))
    el = V((sx * 0.35, -0.02, 1.2))
    wr = V((sx * 0.39, -0.045, 0.99))
    ua = limb(f"{side} upper arm", sh, el, 0.066, 0.054, "Cloth", mid=(0.5, 1.12))
    blend_weights(ua, sh, el, f"{side}_UpperArm", f"{side}_Forearm", 0.8, 1.0)
    fa = limb(f"{side} forearm", el, wr, 0.056, 0.042, "Cloth", mid=(0.4, 1.08))
    blend_weights(fa, el, wr, f"{side}_Forearm", f"{side}_Hand", 0.85, 1.0)
    put(limb(f"{side} elbow pad", el + V((0, 0.012, 0.03)), el + V((0, 0.012, -0.03)), 0.062, 0.062, "Leather", n=8), f"{side}_Forearm")
    put(k.box(f"{side} glove", wr.x, wr.y, wr.z - 0.065, 0.075, 0.09, 0.115, "Leather", 0.02, base=False), f"{side}_Hand")
    put(k.box(f"{side} gauntlet", wr.x, wr.y, wr.z + 0.02, 0.085, 0.09, 0.07, "SteelDark", 0.015, base=False), f"{side}_Forearm")
    pad = k.sphere(f"{side} shoulder pad", sx * 0.27, 0.0, 1.58, 0.125, 0.105, 0.075, "PaintOlive", 14, 8)
    put(pad, f"{side}_UpperArm")
    put(k.box(f"{side} shoulder plate", sx * 0.3, 0.0, 1.525, 0.12, 0.15, 0.03, "Vest", 0.01, base=False), f"{side}_UpperArm")
    put(k.box(f"{side} shoulder trim", sx * 0.27, -0.1, 1.575, 0.2, 0.025, 0.03, "Accent", 0.006, base=False), f"{side}_UpperArm")

    hp = V((sx * 0.115, 0.0, 0.93))
    kn = V((sx * 0.13, -0.01, 0.5))
    an = V((sx * 0.13, 0.0, 0.14))
    th = limb(f"{side} thigh", hp, kn, 0.112, 0.078, "Cloth", mid=(0.35, 1.1))
    blend_weights(th, hp, kn, f"{side}_Thigh", f"{side}_Shin", 0.82, 1.0)
    sn = limb(f"{side} shin", kn, an, 0.08, 0.06, "Cloth", mid=(0.3, 1.12))
    blend_weights(sn, kn, an, f"{side}_Shin", f"{side}_Foot", 0.9, 1.0)
    put(k.box(f"{side} knee pad", kn.x, kn.y - 0.055, kn.z - 0.075, 0.12, 0.06, 0.15, "Vest", 0.02, base=False), f"{side}_Shin")
    put(k.box(f"{side} thigh pocket", sx * 0.2, -0.015, 0.68, 0.05, 0.1, 0.16, "Vest", 0.012, base=False), f"{side}_Thigh")
    # boots
    put(limb(f"{side} boot shaft", V((an.x, an.y, 0.31)), V((an.x, an.y, 0.1)), 0.082, 0.088, "Leather", n=12), f"{side}_Foot")
    put(k.box(f"{side} boot foot", an.x, -0.05, 0.035, 0.125, 0.3, 0.1, "Leather", 0.035, base=True), f"{side}_Foot")
    put(k.box(f"{side} boot sole", an.x, -0.05, 0.0, 0.135, 0.32, 0.04, "SteelDark", 0.012, base=True), f"{side}_Foot")
    put(k.box(f"{side} boot toe cap", an.x, -0.19, 0.04, 0.12, 0.06, 0.07, "SteelDark", 0.02, base=True), f"{side}_Foot")

# ------------------------------------------------------------------ tactical vest, belt, pouches
put(k.box("Vest front plate", 0, -0.133, 1.25, 0.33, 0.07, 0.34, "Vest", 0.022, base=False), "Chest")
put(k.box("Vest plate trim", 0, -0.172, 1.37, 0.28, 0.012, 0.05, "Accent", 0.004, base=False), "Chest")
put(k.box("Vest back plate", 0, 0.135, 1.27, 0.32, 0.07, 0.36, "Vest", 0.022, base=False), "Chest")
for sx in (-1, 1):
    put(k.box("Vest strap", sx * 0.115, 0.0, 1.57, 0.06, 0.24, 0.025, "Vest", 0.008, base=False), "Chest")
    put(k.box("Mag pouch", sx * 0.1, -0.165, 1.08, 0.085, 0.05, 0.12, "Leather", 0.014, base=False), "Spine")
put(k.box("Belt", 0, 0.0, 1.0, 0.36, 0.25, 0.055, "Leather", 0.014, base=False), "Hips")
put(k.box("Belt buckle", 0, -0.13, 1.0, 0.055, 0.015, 0.045, "Accent", 0.004, base=False), "Hips")
put(k.box("Holster", 0.22, -0.02, 0.84, 0.05, 0.1, 0.18, "Leather", 0.014, base=False), "Hips")
put(k.box("Radio pouch", -0.2, -0.05, 1.08, 0.06, 0.09, 0.14, "Vest", 0.014, base=False), "Spine")
put(k.box("Collar", 0, 0.0, 1.635, 0.2, 0.17, 0.045, "Vest", 0.015, base=False), "Chest")

# ------------------------------------------------------------------ identity: red scarf, bandolier, short cape
scarf = tube("Scarf", [(V((0, -0.01, 1.58)), 0.115, 0.095), (V((0, -0.01, 1.64)), 0.105, 0.09), (V((0, -0.01, 1.7)), 0.085, 0.078)], "Banner", 12)
blend_weights(scarf, V((0, 0, 1.58)), V((0, 0, 1.7)), "Chest", "Neck", 0.3, 0.8)
put(k.box("Scarf tail", 0.06, -0.12, 1.38, 0.07, 0.025, 0.27, "Banner", 0.01, base=False, rot=0), "Chest")
strap = k.mesh("Bandolier strap", [(-0.17, -0.176, 1.56), (-0.12, -0.176, 1.58), (0.18, -0.176, 1.12), (0.13, -0.176, 1.10),
                                     (-0.17, -0.166, 1.56), (-0.12, -0.166, 1.58), (0.18, -0.166, 1.12), (0.13, -0.166, 1.10)],
               [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], "Leather", 0.0)
rigid(strap, "Chest")
for i in range(6):
    t = (i + 0.5) / 6
    put(k.box("Bandolier round", -0.145 + 0.31 * t, -0.188, 1.57 - 0.46 * t - 0.025, 0.03, 0.025, 0.05, "Accent", 0.006, base=False), "Chest")
cape = k.mesh("Cape", [(-0.22, 0.14, 1.6), (0.22, 0.14, 1.6), (0.26, 0.2, 1.06), (-0.26, 0.2, 1.06), (-0.22, 0.17, 1.6), (0.22, 0.17, 1.6), (0.26, 0.23, 1.06), (-0.26, 0.23, 1.06)],
              [(0, 1, 2, 3), (7, 6, 5, 4), (0, 4, 5, 1), (1, 5, 6, 2), (2, 6, 7, 3), (3, 7, 4, 0)], "Banner", 0.0)
blend_weights(cape, V((0, 0, 1.6)), V((0, 0, 1.06)), "Chest", "Spine", 0.1, 0.9)

# ------------------------------------------------------------------ backpack with radio
put(k.box("Backpack", 0, 0.205, 1.28, 0.3, 0.14, 0.4, "Fabric", 0.03, base=False), "Chest")
put(k.box("Backpack roll", 0, 0.27, 1.12, 0.26, 0.1, 0.1, "Vest", 0.03, base=False), "Chest")
put(k.box("Radio", -0.07, 0.25, 1.38, 0.1, 0.06, 0.14, "SteelDark", 0.012, base=False), "Chest")
put(k.cyl("Antenna", -0.1, 0.27, 1.42, 0.006, 0.62, "MetalLight", verts=6, bevel=0), "Chest")
put(k.cyl("Canteen", 0.1, 0.285, 1.22, 0.045, 0.16, "SteelGray", verts=10), "Chest")

# ------------------------------------------------------------------ carbine held at the hip (weighted to the right hand)
gun_x, gun_z = 0.37, 1.02
put(k.box("Rifle receiver", gun_x, -0.22, gun_z - 0.05, 0.055, 0.34, 0.09, "SteelDark", 0.012, base=False), "R_Hand")
put(k.box("Rifle handguard", gun_x, -0.50, gun_z - 0.045, 0.05, 0.22, 0.07, "SteelGray", 0.012, base=False), "R_Hand")
put(k.cyl("Rifle barrel", gun_x, -0.62, gun_z - 0.04, 0.012, 0.24, "SteelDark", verts=8, bevel=0, axis="Y"), "R_Hand")
put(k.box("Rifle stock", gun_x, 0.02, gun_z - 0.07, 0.05, 0.22, 0.1, "Leather", 0.014, base=False), "R_Hand")
put(k.box("Rifle magazine", gun_x, -0.18, gun_z - 0.17, 0.04, 0.07, 0.15, "SteelDark", 0.01, base=False), "R_Hand")
put(k.box("Rifle sight", gun_x, -0.2, gun_z + 0.005, 0.03, 0.12, 0.035, "SteelGray", 0.008, base=False), "R_Hand")
put(k.box("Rifle optic", gun_x, -0.32, gun_z + 0.012, 0.04, 0.08, 0.04, "Visor", 0.008, base=False), "R_Hand")

joined = k.finish(out, size=1024, ao_samples=64, emission=False)
body = joined["Body"]
body.name = "MarcusMesh"
arm_mod = body.modifiers.new("Armature", "ARMATURE")
arm_mod.object = rig
body.parent = rig
tris = dz.triangle_count([body])
if "--preview" in sys.argv:
    rig.data.pose_position = "REST"
    dz.preview([body], out / "preview.png", views=((0.0, -1.0, 0.18), (1.0, -0.7, 0.3), (-0.8, 1.0, 0.3)), dist=3.6)
rig.data.pose_position = "POSE"
# export in the neutral bind pose: no active action, identity pose (the clips are exported separately by the baker)
if rig.animation_data:
    rig.animation_data.action = None
for pb in rig.pose.bones:
    pb.location = (0, 0, 0)
    pb.rotation_quaternion = (1, 0, 0, 0)
    pb.rotation_euler = (0, 0, 0)
    pb.scale = (1, 1, 1)
print("MARCUS_Q tris", tris, "materials", len(body.material_slots), "vgroups", len(body.vertex_groups), flush=True)
bpy.ops.object.select_all(action="DESELECT")
rig.select_set(True)
body.select_set(True)
bpy.context.view_layer.objects.active = rig
bpy.ops.export_scene.fbx(filepath=str(out / "Marcus_Q.fbx"), use_selection=True, add_leaf_bones=False, bake_anim=True,
                         bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_space_transform=False,
                         object_types={"ARMATURE", "MESH"}, mesh_smooth_type="FACE", path_mode="STRIP",
                         apply_scale_options="FBX_SCALE_ALL")
print("EXPORTED", out / "Marcus_Q.fbx")
