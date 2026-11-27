"""PHASE 09.5 quality sample: a 22 x 22 m map tile 'Dead Road Checkpoint' (terrain + props, one atlas, one material).
Usage: blender --background --python Tools/Blender/build_tile.py -- <out_dir> [--preview]"""
import math
import random
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bmesh
import bpy
import dz_lib as dz
from mathutils import Vector, noise

out = Path(sys.argv[sys.argv.index("--") + 1]) if "--" in sys.argv else Path("Logs/art/tile_q")
bpy.ops.wm.read_factory_settings(use_empty=True)
rnd = random.Random(7)
k = dz.Kit("Tile_Q", ["Tile"])
HALF = 11.0


def road_x(y):
    return 1.4 * math.sin(y * 0.22)


def height(x, y):
    d = abs(x - road_x(y))
    flat = min(1.0, max(0.0, (d - 2.0) / 3.0))  # flat road corridor
    base = (noise.noise(Vector((x * 0.16, y * 0.16, 0.0))) * 0.5 + 0.5) * 0.5 + (noise.noise(Vector((x * 0.5, y * 0.5, 3.0))) * 0.5 + 0.5) * 0.08  # always >= 0
    edge = min(1.0, max(0.0, (HALF - max(abs(x), abs(y))) / 2.5))  # fade the border so tiles can sit next to each other
    return base * flat * edge


def ground_material():
    """One procedural surface: dirt + dry grass patches (noise), asphalt road following road_x(y), worn concrete shoulder."""
    mat = bpy.data.materials.new("DZ_Ground")
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out_node = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out_node.inputs["Surface"])
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    nt.links.new(geo.outputs["Position"], sep.inputs["Vector"])

    def math_node(op, a=None, b=None, clamp=False):
        n = nt.nodes.new("ShaderNodeMath")
        n.operation = op
        n.use_clamp = clamp
        if a is not None:
            n.inputs[0].default_value = a if not hasattr(a, "outputs") else 0
        if b is not None:
            n.inputs[1].default_value = b if not hasattr(b, "outputs") else 0
        return n

    def link(src, node, idx):
        nt.links.new(src.outputs[0] if hasattr(src, "outputs") else src, node.inputs[idx])
        return node

    # road centre x = 1.4 * sin(y * 0.22); distance = |x - centre|
    ymul = link(sep.outputs["Y"], math_node("MULTIPLY", None, 0.22), 0)
    sine = link(ymul, math_node("SINE"), 0)
    centre = link(sine, math_node("MULTIPLY", None, 1.4), 0)
    diff = nt.nodes.new("ShaderNodeMath")
    diff.operation = "SUBTRACT"
    nt.links.new(sep.outputs["X"], diff.inputs[0])
    nt.links.new(centre.outputs[0], diff.inputs[1])
    dist = link(diff, math_node("ABSOLUTE"), 0)
    wobble = nt.nodes.new("ShaderNodeTexNoise")
    wobble.inputs["Scale"].default_value = 1.6
    nt.links.new(geo.outputs["Position"], wobble.inputs["Vector"])
    wob = link(wobble.outputs["Fac"], math_node("MULTIPLY", None, 0.7), 0)
    edge_dist = nt.nodes.new("ShaderNodeMath")
    edge_dist.operation = "ADD"
    nt.links.new(dist.outputs[0], edge_dist.inputs[0])
    nt.links.new(wob.outputs[0], edge_dist.inputs[1])
    road = nt.nodes.new("ShaderNodeMapRange")
    road.inputs["From Min"].default_value = 2.0
    road.inputs["From Max"].default_value = 1.55
    road.clamp = True
    nt.links.new(edge_dist.outputs[0], road.inputs["Value"])
    shoulder = nt.nodes.new("ShaderNodeMapRange")
    shoulder.inputs["From Min"].default_value = 2.9
    shoulder.inputs["From Max"].default_value = 2.0
    shoulder.clamp = True
    nt.links.new(edge_dist.outputs[0], shoulder.inputs["Value"])

    # dirt/grass patches
    patch = nt.nodes.new("ShaderNodeTexNoise")
    patch.inputs["Scale"].default_value = 0.35
    patch.inputs["Detail"].default_value = 4.0
    nt.links.new(geo.outputs["Position"], patch.inputs["Vector"])
    grass_mask = nt.nodes.new("ShaderNodeMapRange")
    grass_mask.inputs["From Min"].default_value = 0.46
    grass_mask.inputs["From Max"].default_value = 0.6
    grass_mask.clamp = True
    nt.links.new(patch.outputs["Fac"], grass_mask.inputs["Value"])
    fine = nt.nodes.new("ShaderNodeTexNoise")
    fine.inputs["Scale"].default_value = 14.0
    fine.inputs["Detail"].default_value = 8.0
    nt.links.new(geo.outputs["Position"], fine.inputs["Vector"])
    shade = nt.nodes.new("ShaderNodeMapRange")
    shade.inputs["To Min"].default_value = 0.7
    shade.inputs["To Max"].default_value = 1.15
    nt.links.new(fine.outputs["Fac"], shade.inputs["Value"])

    def color_mix(a_col, b_col, fac_node):
        m = nt.nodes.new("ShaderNodeMix")
        m.data_type = "RGBA"
        m.inputs[6].default_value = a_col
        m.inputs[7].default_value = b_col
        nt.links.new(fac_node.outputs[0], m.inputs[0])
        return m

    base = color_mix(dz.srgb("5E4D3A"), dz.srgb("6E6A3E"), grass_mask)
    with_shoulder = color_mix((0, 0, 0, 1), dz.srgb("7B7F82"), shoulder)
    nt.links.new(base.outputs[2], with_shoulder.inputs[6])
    with_road = color_mix((0, 0, 0, 1), dz.srgb("2F3236"), road)
    nt.links.new(with_shoulder.outputs[2], with_road.inputs[6])
    shaded = nt.nodes.new("ShaderNodeMix")
    shaded.data_type = "RGBA"
    shaded.blend_type = "MULTIPLY"
    shaded.inputs[0].default_value = 1.0
    nt.links.new(with_road.outputs[2], shaded.inputs[6])
    shade_col = nt.nodes.new("ShaderNodeCombineColor")
    for ch in ("Red", "Green", "Blue"):
        nt.links.new(shade.outputs[0], shade_col.inputs[ch])
    nt.links.new(shade_col.outputs["Color"], shaded.inputs[7])
    nt.links.new(shaded.outputs[2], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 1.0
    return mat


# ------------------------------------------------------------------ terrain (one procedural material)
N = 34
bm = bmesh.new()
grid = [[bm.verts.new((-HALF + 2 * HALF * i / N, -HALF + 2 * HALF * j / N, 0)) for j in range(N + 1)] for i in range(N + 1)]
for i in range(N + 1):
    for j in range(N + 1):
        v = grid[i][j]
        v.co.z = height(v.co.x, v.co.y)
for i in range(N):
    for j in range(N):
        bm.faces.new((grid[i][j], grid[i + 1][j], grid[i + 1][j + 1], grid[i][j + 1]))
mesh = bpy.data.meshes.new("Terrain")
bm.normal_update()
bm.to_mesh(mesh)
bm.free()
terrain = bpy.data.objects.new("Terrain", mesh)
bpy.context.scene.collection.objects.link(terrain)
mesh.materials.append(ground_material())
k.parts["Tile"].append(terrain)
mesh.polygons.foreach_set("use_smooth", [True] * len(mesh.polygons))


def ground(x, y):
    return height(x, y)


# ------------------------------------------------------------------ road details: dashed centre line, edge cracks, patches
for i in range(-9, 10, 2):
    y = i + 0.0
    k.box("Road dash", road_x(y), y, ground(road_x(y), y) + 0.005, 0.14, 1.0, 0.02, "Hazard", 0.004)
for i in range(7):
    y = rnd.uniform(-9, 9)
    k.box("Road patch", road_x(y) + rnd.uniform(-1.0, 1.0), y, ground(road_x(y), y) + 0.004, rnd.uniform(0.7, 1.3), rnd.uniform(0.7, 1.4), 0.02, "ConcreteDark", 0.01, rot=rnd.uniform(-20, 20))

# ------------------------------------------------------------------ checkpoint: barriers, booth, boom gate, flag
cy = -2.0
for side in (-1, 1):
    for i in range(3):
        x = road_x(cy) + side * (2.6 + i * 1.55)
        k.prism("Jersey barrier", 0, 0.55, [(-0.75, 0.0), (0.75, 0.0), (0.62, 0.35), (0.32, 0.8), (-0.32, 0.8), (-0.62, 0.35)], "Concrete", 0.02)
        k.parts["Tile"][-1].location = (x, cy, ground(x, cy))
        k.parts["Tile"][-1].rotation_euler.z = math.radians(rnd.uniform(-6, 6))
bx = road_x(cy) - 3.1
k.box("Guard booth", bx, cy + 1.7, ground(bx, cy + 1.7), 1.6, 1.4, 1.5, "PaintOlive", 0.05)
k.box("Booth roof", bx, cy + 1.7, ground(bx, cy + 1.7) + 1.5, 1.9, 1.7, 0.14, "SteelDark", 0.04)
k.box("Booth window", bx + 0.82, cy + 1.7, ground(bx, cy + 1.7) + 0.85, 0.04, 0.9, 0.45, "WindowGlow", 0.01)
k.box("Booth door", bx, cy + 0.98, ground(bx, cy + 1.7) + 0.05, 0.6, 0.04, 1.2, "SteelDark", 0.01)
for i in range(6):
    k.box("Boom arm", road_x(cy) - 1.5 + i * 0.55, cy, ground(road_x(cy), cy) + 1.05, 0.55, 0.12, 0.12, "WarningRed" if i % 2 else "Concrete", 0.01)
k.box("Boom post", road_x(cy) - 1.9, cy, ground(road_x(cy), cy), 0.28, 0.28, 1.2, "SteelGray", 0.03)
k.cyl("Flag pole", bx - 1.2, cy + 2.4, ground(bx, cy), 0.04, 3.6, "MetalLight", verts=8, bevel=0)
k.box("Flag", bx - 1.55, cy + 2.4, ground(bx, cy) + 2.7, 0.7, 0.03, 0.5, "Banner", 0.005)
k.box("Warning sign", road_x(cy) + 1.2, cy - 1.4, ground(road_x(cy), cy), 0.08, 0.08, 1.3, "SteelGray", 0.01)
k.box("Warning plate", road_x(cy) + 1.2, cy - 1.45, ground(road_x(cy), cy) + 0.95, 0.7, 0.04, 0.55, "Hazard", 0.01)
k.box("Warning mark", road_x(cy) + 1.2, cy - 1.49, ground(road_x(cy), cy) + 1.1, 0.4, 0.02, 0.25, "WarningRed", 0.005)

# ------------------------------------------------------------------ wrecked truck
tx, ty = 4.4, 4.6
g = ground(tx, ty)
ca, sa = math.cos(math.radians(18)), math.sin(math.radians(18))


def tl(lx, ly):
    return tx + lx * ca - ly * sa, ty + lx * sa + ly * ca


k.box("Truck chassis", tx, ty, g + 0.35, 1.7, 4.2, 0.22, "SteelDark", 0.03, rot=18)
for name, ly, h, w, d, key in (("Truck cab", -1.3, 1.1, 1.6, 1.3, "Rust"), ("Truck bed", 0.9, 0.7, 1.7, 2.4, "PaintOlive")):
    x, y = tl(0, ly)
    k.box(name, x, y, g + 0.55, w, d, h, key, 0.05, rot=18)
for lx, ly in ((-0.9, -1.4), (0.9, -1.4), (-0.9, 1.4), (0.9, 1.4)):
    px, py = tl(lx, ly)
    k.cyl("Truck wheel", px - 0.16, py, g + 0.38, 0.38, 0.32, "SteelDark", verts=14, axis="X")
wx, wy = tl(0, -1.98)
k.box("Truck windshield", wx, wy, g + 1.15, 1.2, 0.05, 0.5, "Glass", 0.01, rot=18)
tx2, ty2 = tl(0, 1.3)
k.box("Truck cargo tarp", tx2, ty2, g + 1.2, 1.4, 1.9, 0.35, "Fabric", 0.1, rot=18)

# ------------------------------------------------------------------ ruined building corner
rx, ry = -6.2, 4.4
g = ground(rx, ry)
k.box("Ruin slab", rx, ry, g, 6.0, 5.0, 0.2, "Concrete", 0.03)
k.box("Ruin wall north", rx, ry + 2.3, g + 0.2, 5.6, 0.3, 2.6, "Concrete", 0.04)
k.box("Ruin wall west", rx - 2.7, ry, g + 0.2, 0.3, 4.6, 1.9, "Concrete", 0.04)
k.box("Ruin wall broken", rx - 2.7, ry - 1.1, g + 2.0, 0.3, 2.0, 0.7, "Concrete", 0.04, rot=0)
for wx in (-1.6, 0.6):  # window holes (dark frames) on the north wall
    k.box("Ruin window", rx + wx, ry + 2.13, g + 1.3, 1.0, 0.1, 1.0, "SteelDark", 0.02)
k.box("Ruin lintel", rx, ry + 2.3, g + 2.8, 5.6, 0.3, 0.2, "ConcreteDark", 0.03)
k.box("Fallen slab", rx + 1.3, ry - 0.9, g + 0.2, 2.6, 2.0, 0.18, "ConcreteDark", 0.03, rot=-14)
k.box("Fallen slab", rx + 1.9, ry - 1.2, g + 0.35, 2.2, 1.7, 0.16, "Concrete", 0.03, rot=9)
for i in range(7):
    a = (rx - 2.4 + i * 0.55, ry + 2.3, g + 2.8)
    k.branch("Rebar", a, (a[0] + rnd.uniform(-0.15, 0.15), a[1], a[2] + rnd.uniform(0.4, 0.9)), 0.015, 0.012, "Rust", 5)
for i in range(14):
    k.box("Rubble", rx + rnd.uniform(-2.8, 2.4), ry + rnd.uniform(-2.3, 1.8), g + 0.2, rnd.uniform(0.15, 0.45), rnd.uniform(0.15, 0.4), rnd.uniform(0.1, 0.3), rnd.choice(["Concrete", "ConcreteDark", "Rust"]), 0.03, rot=rnd.uniform(0, 90))

# ------------------------------------------------------------------ outpost: tent, sandbag nest, crates, barrels
ox, oy = 6.6, -5.2
g = ground(ox, oy)
k.prism("Tent", oy, 2.6, [(ox - 1.5, g), (ox + 1.5, g), (ox, g + 1.5)], "Fabric", 0.03)
k.box("Tent door", ox, oy - 1.31, g, 0.8, 0.04, 1.0, "SteelDark", 0.01)
for row in range(2):
    for i in range(9):
        a = math.radians(i * 20 - 80)
        x, y = ox - 4.2 + math.cos(a) * 1.6, oy + 0.4 + math.sin(a) * 1.6
        k.box("Sandbag", x, y, ground(x, y) + row * 0.19, 0.42, 0.28, 0.18, "Sandbag", 0.07, rot=math.degrees(a) + 90 + rnd.uniform(-5, 5))
for i, (dx, dy, key) in enumerate(((0.0, 0.0, "PaintOlive"), (0.5, 0.2, "Fabric"), (0.2, 0.1, "Hazard"))):
    k.box("Crate", ox + 2.4 + dx, oy + 0.8 + dy, ground(ox, oy) + (0 if i < 2 else 0.4), 0.55, 0.45, 0.4, key, 0.03, rot=rnd.uniform(-15, 15))
for i, (dx, dy, key) in enumerate(((0, 0, "WarningRed"), (0.55, 0.1, "Rust"), (0.25, 0.55, "SteelGray"))):
    k.cyl("Barrel", -3.6 + dx, -7.4 + dy, ground(-3.6, -7.4), 0.27, 0.85, key, verts=12)
k.box("Fire pit", ox - 2.2, oy - 1.6, g, 0.7, 0.7, 0.12, "ConcreteDark", 0.03)
k.cyl("Fire embers", ox - 2.2, oy - 1.6, g + 0.1, 0.22, 0.04, "WindowGlow", verts=10, bevel=0)

# ------------------------------------------------------------------ dead trees, rocks, tufts, tyres, lamp post
def dead_tree(x, y, s):
    g0 = ground(x, y)
    k.tube("Trunk", [(Vector((x, y, g0)), 0.2 * s, 0.2 * s), (Vector((x + 0.1 * s, y, g0 + 1.6 * s)), 0.13 * s, 0.13 * s), (Vector((x + 0.2 * s, y + 0.1 * s, g0 + 3.1 * s)), 0.07 * s, 0.07 * s)], "Tree", 7)
    for i in range(4):
        z = g0 + (1.4 + i * 0.4) * s
        ang = rnd.uniform(0, 6.28)
        k.branch("Branch", (x + 0.1 * s, y, z), (x + 0.1 * s + math.cos(ang) * 0.9 * s, y + math.sin(ang) * 0.9 * s, z + 0.7 * s), 0.05 * s, 0.015 * s, "Tree", 5)


for x, y, s in ((-8.0, -1.5, 1.2), (8.3, 1.0, 1.0), (-3.0, 9.0, 1.3), (9.0, 8.5, 0.9), (-9.0, -8.0, 1.1), (1.0, -9.5, 0.8)):
    dead_tree(x, y, s)
for i in range(16):
    x, y = rnd.uniform(-10, 10), rnd.uniform(-10, 10)
    if abs(x - road_x(y)) < 2.6:
        continue
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1, radius=1, location=(x, y, ground(x, y)))
    r = bpy.context.object
    r.scale = (rnd.uniform(0.25, 0.7), rnd.uniform(0.25, 0.6), rnd.uniform(0.15, 0.4))
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    k._register(r, "Rock", rnd.choice(["Concrete", "ConcreteDark"]), 0)
for i in range(70):
    x, y = rnd.uniform(-10.5, 10.5), rnd.uniform(-10.5, 10.5)
    if abs(x - road_x(y)) < 2.4:
        continue
    k.cyl("Dry tuft", x, y, ground(x, y), 0.09, 0.32, "DryGrass", top=0.0, verts=4, bevel=0)
for i in range(4):
    k.cyl("Tyre", 2.0 + (i % 2) * 0.55, 8.2 + (i // 2) * 0.5, ground(2.0, 8.2) + (i // 2) * 0.22, 0.38, 0.22, "SteelDark", verts=14)
k.cyl("Lamp post", -1.0, 6.6, ground(-1.0, 6.6), 0.07, 4.2, "SteelGray", verts=8, bevel=0)
k.box("Lamp head", -0.6, 6.6, ground(-1.0, 6.6) + 4.15, 0.9, 0.22, 0.18, "SteelDark", 0.03)
k.box("Lamp glow", -0.6, 6.6, ground(-1.0, 6.6) + 3.98, 0.7, 0.16, 0.05, "WindowGlow", 0.01)

joined = k.finish(out, size=2048, ao_samples=48, emission=True)
tris = dz.triangle_count(list(joined.values()))
print("TILE_Q tris", tris, flush=True)
if "--preview" in sys.argv:
    dz.preview(list(joined.values()), out / "preview.png", views=((0.7, -1.0, 0.8), (-0.8, -0.9, 0.6)), dist=30, lens=50)
dz.export_fbx(out / "Tile_Q.fbx", list(joined.values()))
print("EXPORTED", out / "Tile_Q.fbx")
