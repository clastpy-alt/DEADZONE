"""DEADZONE shared Blender helpers (PHASE 09.5 quality pipeline). Runs inside Blender 5.x (background).

Workflow of every showcase asset:
  1. build geometry with Kit.box/cyl/wedge/... (each part gets a palette key = look of the surface)
  2. Kit.finish(): smart-UV + pack all parts into ONE atlas, bake colour (with procedural grime, edge wear,
     ground dirt), ambient occlusion and emission into 1K textures -> a single URP/Lit material in Unity.
Palette keys are physical surfaces, never raw colours, so the whole game keeps one art language.
"""
import math
from pathlib import Path

import bmesh
import bpy
from mathutils import Euler, Vector

# key: (base colour hex, roughness, edge-wear colour hex, grime strength, emission hex or None)
PALETTE = {
    "Concrete":     ("7B7F82", 0.9, "B2B5B2", 0.55, None),
    "ConcreteDark": ("4A4F55", 0.9, "7C8187", 0.55, None),
    "PaintOlive":   ("4F5D45", 0.7, "8A8F6B", 0.45, None),
    "PaintSand":    ("A08F68", 0.8, "C9BA8E", 0.45, None),
    "SteelGray":    ("5F6870", 0.5, "A5AEB6", 0.35, None),
    "SteelDark":    ("2C3239", 0.5, "6B747C", 0.35, None),
    "MetalLight":   ("A9B4BF", 0.4, "E0E6EB", 0.2, None),
    "Rust":         ("85503A", 0.9, "B97B52", 0.7, None),
    "Hazard":       ("D1A62F", 0.6, "F2D679", 0.4, None),
    "WarningRed":   ("B93A32", 0.6, "E0786A", 0.4, None),
    "Glass":        ("1E2E3D", 0.1, "5A7288", 0.1, None),
    "WindowGlow":   ("3A2F1B", 0.2, "8F7A47", 0.1, "FFC866"),
    "Sandbag":      ("8C7E5E", 1.0, "B3A57E", 0.6, None),
    "Fabric":       ("55604A", 0.95, "7D8869", 0.4, None),
    "Banner":       ("8C2B26", 0.9, "C0564C", 0.3, None),
    "Asphalt":      ("2F3236", 1.0, "4C5056", 0.6, None),
    "Dirt":         ("5E4D3A", 1.0, "7E6B51", 0.5, None),
    "DryGrass":     ("6E6A3E", 1.0, "98935A", 0.4, None),
    "Skin":         ("B98563", 0.7, "D8A584", 0.1, None),
    "SkinDark":     ("8A5C42", 0.7, "A97A5E", 0.1, None),
    "Hair":         ("2A211B", 0.8, "4B3C30", 0.1, None),
    "Leather":      ("40322A", 0.7, "75604F", 0.45, None),
    "Cloth":        ("5A6650", 0.95, "848F75", 0.4, None),
    "Vest":         ("3D4A3A", 0.9, "6B7A66", 0.4, None),
    "Visor":        ("1B2330", 0.05, "64809C", 0.0, None),
    "Accent":       ("C9A54B", 0.5, "F0D789", 0.2, None),
    "Tree":         ("3B3128", 1.0, "6A5A48", 0.5, None),
    "Foliage":      ("4C5B2F", 1.0, "7D8F4C", 0.4, None),
    "Blood":        ("5A1B18", 0.5, "7C2B26", 0.2, None),
}


def srgb(hex_value):
    rgb = [int(hex_value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    return tuple(c / 12.92 if c < 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb) + (1.0,)


_materials = {}


def material(key):
    if key in _materials:
        return _materials[key]
    base, rough, wear, grime, emit = PALETTE[key]
    mat = bpy.data.materials.new("DZ_" + key)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    bsdf = nt.nodes.new("ShaderNodeBsdfPrincipled")
    nt.links.new(bsdf.outputs["BSDF"], out.inputs["Surface"])

    # grime: large + fine noise darkens the colour
    coord = nt.nodes.new("ShaderNodeTexCoord")
    noise = nt.nodes.new("ShaderNodeTexNoise")
    noise.inputs["Scale"].default_value = 7.0
    noise.inputs["Detail"].default_value = 9.0
    noise.inputs["Roughness"].default_value = 0.65
    nt.links.new(coord.outputs["Object"], noise.inputs["Vector"])
    ramp = nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].position = 0.35
    ramp.color_ramp.elements[1].position = 0.75
    nt.links.new(noise.outputs["Fac"], ramp.inputs["Fac"])
    dark = nt.nodes.new("ShaderNodeMix")
    dark.data_type = "RGBA"
    dark.inputs[6].default_value = srgb(base)
    dark.inputs[7].default_value = tuple(c * 0.45 for c in srgb(base)[:3]) + (1.0,)
    grime_sep = nt.nodes.new("ShaderNodeSeparateColor")
    grime_mul = nt.nodes.new("ShaderNodeMath")
    grime_mul.operation = "MULTIPLY"
    grime_mul.inputs[1].default_value = grime
    nt.links.new(ramp.outputs["Color"], grime_sep.inputs["Color"])
    nt.links.new(grime_sep.outputs["Red"], grime_mul.inputs[0])
    nt.links.new(grime_mul.outputs["Value"], dark.inputs[0])

    # ground dirt: darker near the floor (world Z)
    sep = nt.nodes.new("ShaderNodeSeparateXYZ")
    geo = nt.nodes.new("ShaderNodeNewGeometry")
    nt.links.new(geo.outputs["Position"], sep.inputs["Vector"])
    dirt_ramp = nt.nodes.new("ShaderNodeMapRange")
    dirt_ramp.inputs["From Min"].default_value = 0.0
    dirt_ramp.inputs["From Max"].default_value = 0.9
    dirt_ramp.inputs["To Min"].default_value = grime * 0.7
    dirt_ramp.inputs["To Max"].default_value = 0.0
    dirt_ramp.clamp = True
    nt.links.new(sep.outputs["Z"], dirt_ramp.inputs["Value"])
    dirt = nt.nodes.new("ShaderNodeMix")
    dirt.data_type = "RGBA"
    dirt.inputs[7].default_value = srgb("2A241C")
    nt.links.new(dirt_ramp.outputs["Result"], dirt.inputs[0])
    nt.links.new(dark.outputs[2], dirt.inputs[6])

    # edge wear: convex edges (pointiness) show the lighter bare material
    point = nt.nodes.new("ShaderNodeNewGeometry")
    edge_ramp = nt.nodes.new("ShaderNodeValToRGB")
    edge_ramp.color_ramp.elements[0].position = 0.52
    edge_ramp.color_ramp.elements[1].position = 0.62
    nt.links.new(point.outputs["Pointiness"], edge_ramp.inputs["Fac"])
    edge = nt.nodes.new("ShaderNodeMix")
    edge.data_type = "RGBA"
    edge.inputs[7].default_value = srgb(wear)
    mask = nt.nodes.new("ShaderNodeMath")
    mask.operation = "MULTIPLY"
    mask.inputs[1].default_value = 0.8
    sep_color = nt.nodes.new("ShaderNodeSeparateColor")
    nt.links.new(edge_ramp.outputs["Color"], sep_color.inputs["Color"])
    nt.links.new(sep_color.outputs["Red"], mask.inputs[0])
    nt.links.new(mask.outputs["Value"], edge.inputs[0])
    nt.links.new(dirt.outputs[2], edge.inputs[6])

    nt.links.new(edge.outputs[2], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = rough
    if emit:
        bsdf.inputs["Emission Color"].default_value = srgb(emit)
        bsdf.inputs["Emission Strength"].default_value = 1.0
    mat.diffuse_color = srgb(base)
    _materials[key] = mat
    return mat


class Kit:
    """Collects parts per group (Core, Tier1..Tier7 or any names) and bakes them into one atlas."""

    def __init__(self, name, groups=("Core",)):
        self.name = name
        self.parts = {g: [] for g in groups}
        self.group = groups[0]

    # ---- primitives -----------------------------------------------------------------
    def _register(self, obj, name, key, bevel, segments=2):
        obj.name = name
        obj.data.materials.clear()
        obj.data.materials.append(material(key))
        for col in list(obj.users_collection):
            col.objects.unlink(obj)
        bpy.context.scene.collection.objects.link(obj)
        if bevel:
            bpy.context.view_layer.objects.active = obj
            mod = obj.modifiers.new("bevel", "BEVEL")
            mod.width = bevel
            mod.segments = segments
            mod.limit_method = "ANGLE"
            mod.angle_limit = math.radians(35)
            bpy.ops.object.modifier_apply(modifier=mod.name)
        self.parts[self.group].append(obj)
        return obj

    def box(self, name, x, y, z, w, d, h, key, bevel=0.035, rot=0.0, base=True):
        """Box with its bottom at z (when base) and centre at x,y; w along X, d along Y, h along Z."""
        bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z + (h / 2 if base else 0)))
        obj = bpy.context.object
        obj.dimensions = (w, d, h)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        if rot:
            obj.rotation_euler.z = math.radians(rot)
        return self._register(obj, name, key, min(bevel, min(w, d, h) * 0.3) if bevel else 0, 1 if min(w, d, h) < 0.09 else 2)

    def cyl(self, name, x, y, z, radius, height, key, top=None, verts=16, bevel=0.02, axis="Z"):
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=radius, radius2=radius if top is None else top,
                                        depth=height, location=(x, y, z + height / 2))
        obj = bpy.context.object
        if axis == "X":
            obj.rotation_euler.y = math.radians(90)
            obj.location = (x + height / 2, y, z)
        elif axis == "Y":
            obj.rotation_euler.x = math.radians(90)
            obj.location = (x, y + height / 2, z)
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=False)
        return self._register(obj, name, key, bevel)

    def sphere(self, name, x, y, z, rx, ry, rz, key, seg=16, rings=10):
        bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, radius=1, location=(x, y, z))
        obj = bpy.context.object
        obj.scale = (rx, ry, rz)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        bpy.ops.object.shade_smooth()
        return self._register(obj, name, key, 0)

    def mesh(self, name, verts, faces, key, bevel=0.0, smooth=False):
        me = bpy.data.meshes.new(name)
        me.from_pydata(verts, [], faces)
        me.update()
        bm = bmesh.new()
        bm.from_mesh(me)
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
        bm.to_mesh(me)
        bm.free()
        obj = bpy.data.objects.new(name, me)
        bpy.context.scene.collection.objects.link(obj)
        bpy.context.view_layer.objects.active = obj
        if smooth:
            me.polygons.foreach_set("use_smooth", [True] * len(me.polygons))
        return self._register(obj, name, key, bevel)

    def prism(self, name, y, depth, profile, key, bevel=0.03):
        """Extrude an X/Z profile along Y (profile points are (x, z), counter-clockwise seen from -Y)."""
        n = len(profile)
        v = [(x, y - depth / 2, z) for x, z in profile] + [(x, y + depth / 2, z) for x, z in profile]
        f = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
        f += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
        return self.mesh(name, v, f, key, bevel)

    def prism_x(self, name, x, width, profile, key, bevel=0.03):
        """Extrude a Y/Z profile along X (profile points are (y, z), counter-clockwise seen from +X)."""
        n = len(profile)
        v = [(x - width / 2, y, z) for y, z in profile] + [(x + width / 2, y, z) for y, z in profile]
        f = [tuple(range(n - 1, -1, -1)), tuple(range(n, 2 * n))]
        f += [(i, (i + 1) % n, (i + 1) % n + n, i + n) for i in range(n)]
        return self.mesh(name, v, f, key, bevel)

    def tube(self, name, path, key, n=10, smooth=True):
        """Loft elliptical rings along a path of (point, rx, ry) triples."""
        rings = []
        for i, (pt, rx, ry) in enumerate(path):
            a = (path[min(i + 1, len(path) - 1)][0] - path[max(i - 1, 0)][0]).normalized()
            side = Vector((1, 0, 0)) - a * a.x
            if side.length < 1e-4:
                side = Vector((0, 1, 0))
            side.normalize()
            fwd = a.cross(side).normalized()
            rings.append([pt + side * math.cos(t) * rx + fwd * math.sin(t) * ry for t in [2 * math.pi * j / n for j in range(n)]])
        return self.hull(name, rings, key, smooth=smooth)

    def branch(self, name, a, b, ra, rb, key, n=6):
        return self.tube(name, [(Vector(a), ra, ra), (Vector(b), rb, rb)], key, n, smooth=False)

    def hull(self, name, rings, key, bevel=0.0, smooth=True):
        """Loft closed rings (each a list of 3D points, same count) into a capped tube."""
        n = len(rings[0])
        verts = [p for ring in rings for p in ring]
        faces = []
        for r in range(len(rings) - 1):
            for i in range(n):
                a, b = r * n + i, r * n + (i + 1) % n
                faces.append((a, b, b + n, a + n))
        faces.append(tuple(range(n - 1, -1, -1)))
        faces.append(tuple(range((len(rings) - 1) * n, len(rings) * n)))
        return self.mesh(name, verts, faces, key, bevel, smooth)

    # ---- finishing: uv, bake, export ------------------------------------------------------
    def objects(self):
        return [o for g in self.parts.values() for o in g]

    def join_groups(self):
        """One mesh object per group (Core, Tier1..), origin at 0."""
        joined = {}
        for group, parts in self.parts.items():
            if not parts:
                continue
            bpy.ops.object.select_all(action="DESELECT")
            for o in parts:
                o.select_set(True)
            bpy.context.view_layer.objects.active = parts[0]
            bpy.ops.object.join()
            obj = bpy.context.object
            bpy.context.scene.cursor.location = (0, 0, 0)
            bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
            obj.name = group
            obj.data.name = f"{self.name}_{group}"
            joined[group] = obj
        return joined

    def finish(self, out_dir, size=1024, ao_samples=48, emission=True):
        out_dir = Path(out_dir).resolve()
        out_dir.mkdir(parents=True, exist_ok=True)
        joined = self.join_groups()
        pack_and_bake(list(joined.values()), out_dir, self.name, size, ao_samples, emission)
        unify_material(list(joined.values()), "DZ_" + self.name, out_dir / f"{self.name}_BaseMap.png")
        return joined


def unwrap_all(objs, margin=0.004):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=margin, correct_aspect=True, scale_to_bounds=False)
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(margin=margin, rotate=True)
    bpy.ops.object.mode_set(mode="OBJECT")


def pack_and_bake(objs, out_dir, name, size, ao_samples, emission):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.use_denoising = False
    unwrap_all(objs)

    images = {}
    for kind in ("albedo", "ao", "emit"):
        img = bpy.data.images.new(f"{name}_{kind}", size, size, alpha=False)
        images[kind] = img

    def prepare(image):
        for obj in objs:
            for slot in obj.material_slots:
                nt = slot.material.node_tree
                node = nt.nodes.get("BakeTarget") or nt.nodes.new("ShaderNodeTexImage")
                node.name = "BakeTarget"
                node.image = image
                nt.nodes.active = node
                node.select = True

    def bake(bake_type, samples, **kw):
        scene.cycles.samples = samples
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        bpy.ops.object.bake(type=bake_type, margin=6, margin_type="EXTEND", use_clear=True, **kw)

    prepare(images["albedo"])
    bake("DIFFUSE", 1, pass_filter={"COLOR"})
    prepare(images["ao"])
    bake("AO", ao_samples)
    if emission:
        prepare(images["emit"])
        bake("EMIT", 1)

    for kind, img in images.items():
        if kind == "emit" and not emission:
            continue
        img.filepath_raw = str(out_dir / f"{name}_{kind}.png")
        img.file_format = "PNG"
        img.save()
    combine_albedo_ao(out_dir, name, size, emission)


def combine_albedo_ao(out_dir, name, size, emission):
    """Multiplies the AO into the albedo (baked lighting in colour, mobile friendly) and writes the final maps."""
    import numpy as np
    def load(kind):
        img = bpy.data.images.load(str(out_dir / f"{name}_{kind}.png"), check_existing=False)
        arr = np.array(img.pixels[:], dtype=np.float32).reshape(size, size, 4)
        bpy.data.images.remove(img)
        return arr
    albedo, ao = load("albedo"), load("ao")
    result = albedo.copy()
    strength = 0.85
    result[..., :3] = albedo[..., :3] * (1 - strength + strength * ao[..., :1])
    result[..., 3] = 1
    img = bpy.data.images.new(f"{name}_final", size, size, alpha=False)
    img.pixels = result.flatten().tolist()
    img.filepath_raw = str(out_dir / f"{name}_BaseMap.png")
    img.file_format = "PNG"
    img.save()
    if emission:
        em = load("emit")
        e = bpy.data.images.new(f"{name}_em", size, size, alpha=False)
        e.pixels = em.flatten().tolist()
        e.filepath_raw = str(out_dir / f"{name}_Emission.png")
        e.file_format = "PNG"
        e.save()
    for kind in ("albedo", "ao", "emit"):  # intermediates are not needed in the project
        p = out_dir / f"{name}_{kind}.png"
        if p.exists():
            p.unlink()


def triangle_count(objs):
    return sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs)


def export_fbx(path, objs, armature=False, anims=False):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(path), use_selection=True, add_leaf_bones=False, apply_scale_options="FBX_SCALE_ALL",
                             bake_space_transform=False, mesh_smooth_type="FACE", bake_anim=anims, bake_anim_use_all_actions=anims,
                             bake_anim_use_nla_strips=False, path_mode="STRIP",
                             object_types={"ARMATURE", "MESH"} if armature else {"MESH"})


def unify_material(objs, name, base_map):
    """After baking: ONE material (shared atlas) on every part, ready for a single URP/Lit material in Unity."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(str(base_map), check_existing=False)
    nt.links.new(tex.outputs["Color"], nt.nodes["Principled BSDF"].inputs["Base Color"])
    nt.nodes.active = tex
    for o in objs:
        o.data.materials.clear()
        o.data.materials.append(mat)
        for p in o.data.polygons:
            p.material_index = 0
    return mat


def preview(objs, png, size=900, views=((0.7, -1.0, 0.55),), target=None, dist=None, lens=50, ground=False):
    """Workbench render of the textured model for quick visual iteration (several camera directions -> png, png_1, ...)."""
    scene = bpy.context.scene
    scene.render.engine = "BLENDER_WORKBENCH"
    scene.display.shading.light = "STUDIO"
    scene.display.shading.color_type = "TEXTURE"
    scene.display.shading.show_cavity = False
    scene.render.resolution_x = scene.render.resolution_y = size
    scene.render.film_transparent = False
    scene.world = bpy.data.worlds.new("w")
    scene.world.color = (0.55, 0.62, 0.7)
    pts = [o.matrix_world @ Vector(c) for o in objs for c in o.bound_box]
    low = Vector((min(p.x for p in pts), min(p.y for p in pts), min(p.z for p in pts)))
    high = Vector((max(p.x for p in pts), max(p.y for p in pts), max(p.z for p in pts)))
    center = target or (low + high) / 2
    dist = dist or (high - low).length * 1.35
    cam = bpy.data.objects.new("PreviewCam", bpy.data.cameras.new("PreviewCam"))
    bpy.context.scene.collection.objects.link(cam)
    cam.data.lens = lens
    scene.camera = cam
    for i, v in enumerate(views):
        cam.location = center + Vector(v).normalized() * dist
        cam.rotation_euler = (center - cam.location).to_track_quat("-Z", "Y").to_euler()
        scene.render.filepath = str(Path(png).resolve().with_name(Path(png).stem + (f"_{i}" if i else "") + ".png"))
        bpy.ops.render.render(write_still=True)
