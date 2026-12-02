"""Base dressing prop set for DEADZONE: crate, barrel, sandbags, generator, antenna,
ammo box, fuel pump and workbench. One baked atlas, one material, metre scale.

Usage: blender --background --python ArtSource/Blender/build_base_props.py -- <out_dir>
"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[2] / "Tools" / "Blender"))
import bpy
import dz_lib as dz

out = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else Path("ArtSource/Blender/out_base_props")
out.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
k = dz.Kit("BaseProps", ["Crate", "Barrel", "Sandbags", "Generator", "Antenna", "AmmoBox", "FuelPump", "Bench"])

# ---------------------------------------------------------------- crate
k.group = "Crate"
k.box("Crate body", 0, 0, 0, 0.62, 0.5, 0.46, "PaintOlive", 0.02)
for x in (-0.26, 0.26):
    k.box("Crate end", x, 0, 0.02, 0.07, 0.54, 0.42, "SteelDark", 0.012)
for y in (-0.21, 0.21):
    k.box("Crate slat", 0, y, 0.46, 0.56, 0.06, 0.04, "SteelDark", 0.008)
k.box("Crate lid", 0, 0, 0.46, 0.58, 0.46, 0.05, "PaintOlive", 0.012)
k.box("Crate stripe", 0, -0.255, 0.22, 0.2, 0.02, 0.1, "Hazard", 0.0)

# ---------------------------------------------------------------- barrel
k.group = "Barrel"
k.cyl("Barrel body", 0, 0, 0, 0.29, 0.82, "Rust", verts=18, bevel=0.02)
for z in (0.08, 0.4, 0.72):
    k.cyl("Barrel ring", 0, 0, z, 0.305, 0.05, "SteelDark", verts=18, bevel=0.008)
k.cyl("Barrel cap", 0, 0, 0.82, 0.27, 0.03, "SteelGray", verts=18, bevel=0.006)
k.box("Barrel label", 0, -0.29, 0.33, 0.2, 0.01, 0.16, "Hazard", 0.0)

# ---------------------------------------------------------------- sandbags
k.group = "Sandbags"
for index, (x, y, z, r) in enumerate(((-0.18, 0.0, 0.0, 4), (0.18, 0.02, 0.0, -6), (0.0, 0.0, 0.14, 2), (0.36, 0.0, 0.14, -3), (0.18, 0.0, 0.28, 1))):
    k.box("Sandbag", x, y, z, 0.36, 0.24, 0.14, "Fabric", 0.05, rot=r)

# ---------------------------------------------------------------- generator
k.group = "Generator"
k.box("Gen skid", 0, 0, 0, 1.0, 0.52, 0.08, "SteelDark", 0.02)
k.box("Gen block", 0, 0, 0.08, 0.84, 0.46, 0.38, "SteelGray", 0.03)
k.cyl("Gen drum", 0.18, 0, 0.2, 0.22, 0.34, "SteelGray", verts=16, axis="X", bevel=0.015)
k.cyl("Gen exhaust", -0.28, 0.12, 0.46, 0.045, 0.34, "SteelDark", verts=10, bevel=0.006)
k.box("Gen panel", -0.28, -0.24, 0.2, 0.22, 0.02, 0.16, "Hazard", 0.0)
k.box("Gen handle", 0.4, 0.3, 0.46, 0.1, 0.04, 0.05, "SteelDark", 0.008)

# ---------------------------------------------------------------- antenna
k.group = "Antenna"
k.box("Ant base", 0, 0, 0, 0.5, 0.5, 0.1, "ConcreteDark", 0.02)
k.cyl("Ant mast", 0, 0, 0.1, 0.05, 2.3, "SteelGray", verts=10, bevel=0.008)
for z in (0.6, 1.1, 1.6):
    k.box("Ant crossbar", 0, 0, z, 0.56, 0.05, 0.05, "SteelDark", 0.006)
k.sphere("Ant dish", 0.0, 0.16, 2.35, 0.24, 0.12, 0.24, "MetalLight", seg=14, rings=8)
k.box("Ant box", 0.18, 0.18, 0.1, 0.16, 0.12, 0.18, "WarningRed", 0.008)

# ---------------------------------------------------------------- ammo box
k.group = "AmmoBox"
k.box("Ammo body", 0, 0, 0, 0.46, 0.3, 0.24, "PaintOlive", 0.015)
k.box("Ammo lid", 0, 0, 0.24, 0.5, 0.34, 0.06, "PaintOlive", 0.012)
for x in (-0.15, 0.15):
    k.box("Ammo latch", x, -0.18, 0.16, 0.07, 0.03, 0.1, "Hazard", 0.004)
k.box("Ammo stripe", 0, -0.155, 0.1, 0.34, 0.01, 0.035, "Hazard", 0.0)

# ---------------------------------------------------------------- fuel pump
k.group = "FuelPump"
k.box("Pump base", 0, 0, 0, 0.5, 0.4, 0.1, "ConcreteDark", 0.02)
k.box("Pump body", 0, 0, 0.1, 0.34, 0.3, 0.5, "WarningRed", 0.02)
k.box("Pump panel", 0, -0.16, 0.3, 0.26, 0.02, 0.2, "SteelDark", 0.0)
k.cyl("Pump hose", 0.18, 0.14, 0.32, 0.035, 0.55, "SteelDark", verts=8, bevel=0.004)
k.cyl("Pump nozzle", 0.18, 0.35, 0.12, 0.05, 0.2, "Hazard", verts=8, axis="Y", bevel=0.006)
k.box("Pump sign", 0, -0.17, 0.44, 0.16, 0.01, 0.06, "WindowGlow", 0.0)

# ---------------------------------------------------------------- workbench
k.group = "Bench"
k.box("Bench top", 0, 0, 0.78, 1.2, 0.5, 0.07, "Concrete", 0.015)
k.box("Bench shelf", 0, 0, 0.2, 1.1, 0.42, 0.05, "SteelDark", 0.012)
for x in (-0.5, 0.5):
    for y in (-0.18, 0.18):
        k.box("Bench leg", x, y, 0, 0.08, 0.08, 0.78, "SteelGray", 0.01)
k.box("Bench vise", 0.36, 0.08, 0.85, 0.14, 0.16, 0.12, "SteelDark", 0.012)
k.box("Bench toolbox", -0.3, -0.02, 0.85, 0.3, 0.2, 0.14, "MetalLight", 0.012)

joined = k.finish(out, size=1024, ao_samples=32, emission=True)
bpy.ops.object.select_all(action="DESELECT")
for obj in joined.values():
    obj.select_set(True)
bpy.context.view_layer.objects.active = list(joined.values())[0]
bpy.ops.export_scene.fbx(
    filepath=str(out / "BaseProps.fbx"),
    use_selection=True,
    add_leaf_bones=False,
    bake_anim=False,
    apply_scale_options="FBX_SCALE_ALL",
    bake_space_transform=True,
)
print("BASE_PROPS_OK", len(joined), "objects", flush=True)
