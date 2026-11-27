"""PHASE 09.5 quality sample: DEADZONE Headquarters ('Command Bastion'). Front faces -Y. Contract: Core + Tier1..Tier7.
Usage: blender --background --python Tools/Blender/build_hq.py -- <out_dir>"""
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bpy
import dz_lib as dz

out = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else Path("Logs/art/hq_q")
bpy.ops.wm.read_factory_settings(use_empty=True)
k = dz.Kit("Headquarters_Q", ["Core"] + [f"Tier{i}" for i in range(1, 8)])

# ---------------------------------------------------------------- Tier1: foundation and yard
k.group = "Tier1"
k.box("Foundation", 0, 0, 0, 6.4, 6.4, 0.2, "Concrete", 0.05)
k.box("Front curb", 0, -3.05, 0.2, 5.6, 0.22, 0.1, "ConcreteDark")
k.box("Entrance ramp", 0, -2.75, 0.2, 2.0, 1.1, 0.06, "Asphalt", 0.02)
for x in (-2.2, 2.2):
    k.box("Yard stripe", x, -2.3, 0.2, 0.16, 1.6, 0.02, "Hazard", 0.005)
k.box("Rear service apron", 0, 2.9, 0.2, 5.2, 0.5, 0.04, "ConcreteDark", 0.01)

# ---------------------------------------------------------------- Core: bunker + command tower
k.group = "Core"
k.box("Bunker hall", 0, 0.6, 0.2, 5.0, 3.5, 2.5, "ConcreteDark", 0.07)
k.box("Bunker plinth", 0, 0.6, 0.2, 5.25, 3.75, 0.45, "Concrete", 0.05)
k.prism_x("Sloped glacis", 0, 5.0, [(-1.15, 0.65), (-1.15, 2.7), (-2.05, 0.65)], "PaintOlive", 0.04)
k.box("Roof slab", 0, 0.6, 2.7, 5.3, 3.8, 0.22, "PaintOlive", 0.06)
for name, x, y, w, d in (("Parapet N", 0, 2.42, 5.3, 0.18), ("Parapet W", -2.56, 0.6, 0.18, 3.8), ("Parapet E", 2.56, 0.6, 0.18, 3.8)):
    k.box(name, x, y, 2.92, w, d, 0.32, "ConcreteDark", 0.03)
k.box("Parapet S", 0, -1.22, 2.92, 5.3, 0.18, 0.32, "ConcreteDark", 0.03)
# command tower
k.box("Tower body", -0.9, 1.0, 2.92, 2.5, 2.0, 1.55, "PaintOlive", 0.06)
k.box("Tower window band", -0.9, -0.06, 3.5, 2.2, 0.12, 0.6, "SteelDark", 0.02)
for i in range(4):
    k.box("Tower window", -1.65 + 0.5 * i, -0.14, 3.58, 0.38, 0.06, 0.42, "WindowGlow", 0.015)
k.box("Tower roof", -0.9, 1.0, 4.47, 2.8, 2.3, 0.2, "SteelDark", 0.05)
k.box("Tower cornice", -0.9, 1.0, 4.4, 2.65, 2.15, 0.08, "Hazard", 0.01)
# entrance vestibule
k.box("Vestibule", 0.0, -1.85, 0.2, 1.9, 0.9, 1.5, "SteelGray", 0.05)
k.box("Vestibule roof", 0.0, -1.85, 1.7, 2.2, 1.15, 0.14, "SteelDark", 0.04)
k.box("Blast door", 0.0, -2.33, 0.26, 1.2, 0.08, 1.25, "SteelDark", 0.02)
for i in range(5):
    k.box("Door rib", 0.0, -2.4, 0.4 + i * 0.22, 1.1, 0.04, 0.05, "SteelGray", 0.01)
k.box("Door hazard header", 0.0, -2.36, 1.52, 1.5, 0.06, 0.12, "Hazard", 0.01)
for x in (-0.55, 0.55):
    k.box("Entrance lamp", x, -2.38, 1.35, 0.14, 0.1, 0.14, "WindowGlow", 0.01)
# hall side windows
for sx in (-1, 1):
    for i in range(3):
        k.box("Side window frame", sx * 2.5, 0.0 + 1.0 * i, 1.24, 0.05, 0.62, 0.62, "SteelDark", 0.01)
        k.box("Side window", sx * 2.53, 0.0 + 1.0 * i, 1.3, 0.04, 0.5, 0.5, "WindowGlow", 0.01)
# glacis slits
for x in (-2.0, -1.2, 1.2, 2.0):
    k.box("Glacis slit", x, -1.55, 1.5, 0.5, 0.08, 0.16, "Glass", 0.01)
# roof equipment
for x in (1.1, 1.95):
    k.box("Roof AC unit", x, 1.5, 2.92, 0.75, 0.9, 0.55, "SteelGray", 0.04)
    k.cyl("AC fan", x, 1.5, 3.46, 0.26, 0.03, "SteelDark", verts=12, bevel=0)
k.box("Roof vent", 1.5, 0.3, 2.92, 1.2, 0.5, 0.3, "MetalLight", 0.03)
k.cyl("Fuel drum", -2.0, -0.7, 2.92, 0.24, 0.55, "WarningRed", verts=14)
k.cyl("Fuel drum", -1.55, -0.85, 2.92, 0.24, 0.55, "Rust", verts=14)
# generator shed + tank beside the hall (east)
k.box("Generator shed", 2.95, -0.3, 0.2, 0.7, 1.6, 1.05, "PaintOlive", 0.05)
k.box("Generator vent", 3.3, -0.3, 0.55, 0.03, 1.1, 0.4, "SteelDark", 0.01)
k.cyl("Fuel tank", 2.95, 1.2, 0.7, 0.5, 1.5, "SteelGray", verts=18, axis="Y")
k.box("Tank cradle", 2.95, 1.9, 0.2, 0.9, 0.12, 0.3, "SteelDark", 0.02)

# ---------------------------------------------------------------- Tier2: sandbag line + crates
k.group = "Tier2"
for row in range(2):
    for i in range(14):
        x = -2.8 + i * 0.43 + (0.2 if row else 0)
        if abs(x) < 1.2:
            continue
        k.box("Sandbag", x, -3.0, 0.3 + row * 0.2, 0.4, 0.26, 0.18, "Sandbag", 0.07, rot=(i * 7 % 9) - 4)
for i in range(7):
    k.box("Side sandbag", -2.95, -2.6 + i * 0.4 + 0.1, 0.3, 0.26, 0.38, 0.18, "Sandbag", 0.07)
    k.box("Side sandbag", 2.95, -2.6 + i * 0.4, 0.3, 0.26, 0.38, 0.18, "Sandbag", 0.07)
k.box("Ammo crate", 2.2, -2.25, 0.2, 0.55, 0.4, 0.38, "PaintOlive", 0.03, rot=12)
k.box("Ammo crate", 2.62, -2.05, 0.2, 0.5, 0.4, 0.34, "Fabric", 0.03, rot=-8)
k.box("Ammo crate", 2.4, -2.1, 0.58, 0.46, 0.36, 0.3, "Hazard", 0.03, rot=20)

# ---------------------------------------------------------------- Tier3: corner guard posts with searchlights
k.group = "Tier3"
for sx in (-1, 1):
    for sy in (-1, 1):
        x, y = sx * 2.95, sy * 2.95
        k.box("Post shaft", x, y, 0.2, 0.55, 0.55, 1.5, "ConcreteDark", 0.05)
        k.box("Post cab", x, y, 1.7, 0.75, 0.75, 0.5, "PaintOlive", 0.05)
        k.box("Post slit", x, y + (0.39 if sy > 0 else -0.39), 1.9, 0.5, 0.03, 0.1, "Glass", 0.005)
        k.box("Post roof", x, y, 2.2, 0.9, 0.9, 0.1, "SteelDark", 0.03)

# ---------------------------------------------------------------- Tier4: radar
k.group = "Tier4"
k.cyl("Radar pedestal", -0.9, 1.0, 4.67, 0.28, 0.35, "SteelGray", verts=12)
k.cyl("Radar arm", -0.9, 1.0, 5.0, 0.07, 0.4, "MetalLight", verts=10, bevel=0)
k.cyl("Radar dish", -0.9, 0.78, 5.25, 0.08, 0.1, "MetalLight", top=0.62, verts=24, bevel=0, axis="Y")
k.sphere("Radar feed", -0.9, 0.7, 5.25, 0.07, 0.07, 0.07, "WarningRed", 8, 6)

# ---------------------------------------------------------------- Tier5: communications mast
k.group = "Tier5"
k.cyl("Mast", -1.7, 1.55, 4.67, 0.06, 3.0, "MetalLight", verts=10, bevel=0)
for z, w in ((6.0, 0.9), (6.35, 0.65), (6.7, 0.4)):
    k.box("Mast yagi", -1.7, 1.55, z, w, 0.05, 0.05, "MetalLight", 0.005)
k.cyl("Mast beacon", -1.7, 1.55, 7.6, 0.07, 0.12, "WarningRed", verts=10, bevel=0)
k.cyl("Satellite dish", 0.5, 1.9, 4.7, 0.06, 0.05, "SteelGray", top=0.5, verts=20, bevel=0)

# ---------------------------------------------------------------- Tier6: armour plating
k.group = "Tier6"
for x in (-1.9, -0.65, 0.65, 1.9):
    k.box("Glacis plate", x, -1.78, 1.0, 1.1, 0.07, 1.0, "SteelDark", 0.025)
for sx in (-1, 1):
    k.box("Side armour", sx * 2.64, 0.6, 0.7, 0.12, 3.1, 1.6, "SteelGray", 0.03)
k.box("Hazard line", 0, -2.12, 0.78, 5.0, 0.06, 0.1, "Hazard", 0.005)

# ---------------------------------------------------------------- Tier7: banner, floodlights, crest
k.group = "Tier7"
k.cyl("Flagpole", 2.0, 2.0, 2.92, 0.04, 2.6, "MetalLight", verts=8, bevel=0)
k.box("Banner", 2.38, 2.0, 4.7, 0.7, 0.03, 0.75, "Banner", 0.01)
k.box("Banner stripe", 2.38, 1.98, 5.0, 0.7, 0.01, 0.1, "Accent", 0.002)
for sx in (-1, 1):
    k.cyl("Floodlight pole", sx * 2.0, -1.1, 2.92, 0.04, 1.2, "SteelGray", verts=8, bevel=0)
    k.box("Floodlight", sx * 2.0, -1.2, 4.0, 0.42, 0.14, 0.26, "WindowGlow", 0.02)
k.box("Crest plate", 0, -2.05, 2.1, 1.3, 0.05, 0.42, "Accent", 0.01)
k.box("Crest inset", 0, -2.09, 2.18, 1.0, 0.03, 0.26, "SteelDark", 0.005)

joined = k.finish(out, size=1024)
tris = dz.triangle_count(list(joined.values()))
print("HQ_Q groups:", {n: len(o.data.polygons) for n, o in joined.items()}, "tris", tris, flush=True)
if "--preview" in sys.argv:
    dz.preview(list(joined.values()), out / "preview.png", views=((-0.7, -1.0, 0.75), (0.9, -0.6, 0.5), (0.0, 1.0, 0.6)), dist=16, lens=60)
dz.export_fbx(out / "Headquarters_Q.fbx", list(joined.values()))
print("EXPORTED", out / "Headquarters_Q.fbx")
