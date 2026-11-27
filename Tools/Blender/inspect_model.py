"""Blender batch model inspector/validator (FBX or GLB).
Usage: blender --background --python Tools/Blender/inspect_model.py -- <model> [--png out.png] [--json out.json] [--budget-tris N] [--humanoid]
Reports triangles, materials, bones, size; exit code 1 when a budget/rule fails. Read-only for the model file."""
import json, sys
from pathlib import Path

import bpy
from mathutils import Vector

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if not argv:
    print("usage: -- <model> [--png f] [--json f] [--budget-tris N] [--humanoid]"); sys.exit(2)
model = Path(argv[0])
def opt(name, default=None):
    return argv[argv.index(name) + 1] if name in argv else default

bpy.ops.wm.read_factory_settings(use_empty=True)
if model.suffix.lower() == ".fbx":
    bpy.ops.import_scene.fbx(filepath=str(model))
elif model.suffix.lower() in (".glb", ".gltf"):
    bpy.ops.import_scene.gltf(filepath=str(model))
else:
    print("unsupported format", model.suffix); sys.exit(2)

meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
arms = [o for o in bpy.context.scene.objects if o.type == "ARMATURE"]
tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
mats = sorted({s.material.name for o in meshes for s in o.material_slots if s.material})
low, high = Vector((1e9,) * 3), Vector((-1e9,) * 3)
for o in meshes:
    for c in o.bound_box:
        w = o.matrix_world @ Vector(c)
        low = Vector(map(min, low, w)); high = Vector(map(max, high, w))
size = (high - low) if meshes else Vector((0, 0, 0))
bones = sorted(b.name for a in arms for b in a.data.bones)
report = {"file": model.name, "meshes": len(meshes), "triangles": tris, "materials": mats, "bones": len(bones),
          "size_m": [round(v, 2) for v in size], "uv_missing": [o.name for o in meshes if not o.data.uv_layers]}
problems = []
budget = opt("--budget-tris")
if budget and tris > int(budget): problems.append(f"triangles {tris} > budget {budget}")
if meshes and max(size) > 60: problems.append("model larger than 60 m: wrong unit scale?")
if meshes and max(size) < 0.05: problems.append("model smaller than 5 cm: wrong unit scale?")
if "--humanoid" in argv:
    need = ["hips", "spine", "head", "upperarm", "thigh", "foot", "hand"]
    low_names = [b.lower().replace("_", "").replace(".", "") for b in bones]
    for key in need:
        if not any(key in n for n in low_names): problems.append(f"humanoid bone missing: {key}")
report["problems"] = problems
print("REPORT " + json.dumps(report))

if opt("--json"): Path(opt("--json")).write_text(json.dumps(report, indent=2), encoding="utf-8")
if opt("--png") and meshes:
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"; scene.display.shading.color_type = "MATERIAL"
    scene.render.resolution_x = scene.render.resolution_y = 768
    center = (low + high) / 2; dist = max(size) * 2.2 + 0.5
    cam = bpy.data.objects.new("Cam", bpy.data.cameras.new("Cam")); scene.collection.objects.link(cam)
    cam.location = center + Vector((dist * 0.7, -dist, dist * 0.55))
    cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
    scene.camera = cam
    scene.render.filepath = str(Path(opt("--png")).resolve()); bpy.ops.render.render(write_still=True)
sys.exit(1 if problems else 0)
