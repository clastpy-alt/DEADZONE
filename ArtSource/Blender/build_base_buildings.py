"""Blender 5.x background entry point for the seven playable DEADZONE buildings."""
from math import cos, pi, sin
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[2]
EXPORT = ROOT / "Assets/_Game/Art/Models/BlenderBuildings"
SOURCE = Path(__file__).resolve().parent
COLORS = {
    "Concrete": "6B7078", "ConcreteDark": "3C4249", "PaintOlive": "465744",
    "SteelGray": "5A6470", "SteelDark": "2B3138", "MetalLight": "ADB8C4",
    "Rust": "7A4B3A", "Glass": "27384A", "WindowGlow": "E6C46E",
    "WarningRed": "D94B4B", "Hazard": "D4AF63", "Solar": "1D3557",
    "MedWhite": "D8DDE2", "MedRed": "C23B3B", "LabGlow": "4C9FE8",
    "HeatGlow": "E8822E", "Crop": "4F7A3A", "Soil": "4A3B2A",
    "PaintSteelBlue": "3D5568", "Fabric": "5B6650"
}


def material(key):
    name = "Mil_" + key
    existing = bpy.data.materials.get(name)
    if existing:
        return existing
    value = COLORS[key]
    rgb = [int(value[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    rgba = tuple(c / 12.92 if c < 0.04045 else ((c + 0.055) / 1.055) ** 2.4 for c in rgb) + (1,)
    result = bpy.data.materials.new(name)
    result.diffuse_color = rgba
    result.use_nodes = True
    shader = result.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = rgba
    shader.inputs["Roughness"].default_value = 0.6
    return result


class Building:
    def __init__(self, name):
        self.name = name
        self.collection = bpy.data.collections.new(name)
        bpy.context.scene.collection.children.link(self.collection)
        self.parts = {name: [] for name in ["Core", *(f"Tier{i}" for i in range(1, 8))]}
        self.group = "Core"

    def add(self, obj, name, paint):
        obj.name = name
        obj.data.materials.append(material(paint))
        for collection in list(obj.users_collection):
            collection.objects.unlink(obj)
        self.collection.objects.link(obj)
        self.parts[self.group].append(obj)
        return obj

    def box(self, name, x, y, z, w, d, h, paint, bevel=0.04):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(x, y, z + h / 2))
        obj = bpy.context.object
        obj.dimensions = (w, d, h)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
        if bevel:
            modifier = obj.modifiers.new("Rounded edges", "BEVEL")
            modifier.width = min(bevel, min(w, d, h) * 0.22)
            modifier.segments = 1
            bpy.ops.object.modifier_apply(modifier=modifier.name)
        return self.add(obj, name, paint)

    def tube(self, name, x, y, z, radius, height, paint, top=None):
        bpy.ops.mesh.primitive_cone_add(vertices=12, radius1=radius,
                                       radius2=radius if top is None else top,
                                       depth=height, location=(x, y, z + height / 2))
        return self.add(bpy.context.object, name, paint)

    def prism(self, name, y, depth, profile, paint):
        """Extrude an X/Z profile along the depth axis."""
        vertices = [(x, y + offset, z) for offset in (-depth / 2, depth / 2)
                    for x, z in profile]
        count = len(profile)
        faces = [tuple(range(count)), tuple(range(count * 2 - 1, count - 1, -1))]
        faces.extend((i, i + count, (i + 1) % count + count, (i + 1) % count)
                     for i in range(count))
        mesh = bpy.data.meshes.new(name)
        mesh.from_pydata(vertices, [], faces)
        mesh.update()
        obj = bpy.data.objects.new(name, mesh)
        return self.add(obj, name, paint)

    def facade(self, y, width, height, color, light, count):
        for i in range(count):
            x = width * ((i + 0.5) / count - 0.5)
            self.box("Window frame", x, y, height, width / count * 0.73, 0.12, 0.56, color)
            self.box("Window glazing", x, y - 0.065, height + 0.095,
                     width / count * 0.57, 0.065, 0.37, light)

    def shutter(self, x, y, width, height):
        self.box("Loading bay frame", x, y, 0.2, width + 0.26, 0.15, height + 0.13, "SteelDark")
        for i in range(6):
            self.box("Roller door", x, y - 0.09, 0.25 + i * height / 6,
                     width, 0.08, height / 6 - 0.035, "SteelGray", 0.015)


def headquarters(b):
    b.box("Armored bunker", 0, 0.2, 0.16, 5.6, 4.6, 2.45, "ConcreteDark")
    b.box("Armored apron", 0, -0.12, 2.42, 5.95, 5.12, 0.33, "PaintOlive")
    b.prism("Sloped front armor", 0.7, 4.05,
            [(-2.55, 2.7), (2.55, 2.7), (2.13, 3.7), (-2.13, 3.7)], "PaintOlive")
    b.box("Observation tower", -0.7, 0.8, 3.62, 2.35, 1.78, 1.12, "SteelGray")
    b.box("Tower roof", -0.7, 0.8, 4.66, 2.7, 2.1, 0.26, "SteelDark")
    b.facade(-2.17, 4.8, 1.45, "SteelDark", "WindowGlow", 4)
    b.shutter(0, -2.2, 1.28, 1.05)
    b.box("Command stripe", 0, -2.67, 2.52, 5.4, 0.06, 0.11, "Hazard")
    b.tube("Antenna mast", -0.7, 0.8, 4.91, 0.065, 1.15, "MetalLight")
    b.box("Antenna dipole", -0.7, 0.8, 5.7, 1.1, 0.08, 0.08, "MetalLight")


def barracks(b):
    b.box("Barracks shell", 0, 0.15, 0.16, 6.5, 2.7, 1.82, "PaintOlive")
    b.prism("Pitched roof", 0.15, 3.02,
            [(-3.43, 1.91), (3.43, 1.91), (3.43, 2.06), (0, 2.87), (-3.43, 2.06)], "SteelDark")
    b.facade(-1.24, 5.9, 1.02, "SteelDark", "WindowGlow", 6)
    b.shutter(0, -1.26, 0.76, 0.8)
    b.box("Front step", 0, -1.54, 0.16, 2.0, 0.46, 0.15, "Concrete")
    for x in (-3.17, -1.75, 1.75, 3.17):
        b.box("Reinforcing rib", x, -1.24, 0.25, 0.16, 0.17, 1.72, "SteelGray")


def hospital(b):
    b.box("Clinic wing", 0, 0.48, 0.16, 4.7, 3.55, 2.47, "MedWhite")
    b.box("Emergency intake", -0.84, -1.45, 0.16, 2.51, 1.55, 1.5, "PaintSteelBlue")
    b.box("Intake awning", -0.84, -1.65, 1.58, 2.85, 1.45, 0.18, "MedWhite")
    b.box("Medical stripe", 0, -1.33, 1.96, 4.65, 0.06, 0.14, "MedRed")
    b.facade(-1.34, 4.15, 1.36, "SteelGray", "Glass", 5)
    b.box("Roof landing pad", 0, 0.52, 2.61, 3.19, 3.12, 0.22, "SteelDark")
    for x in (-1.43, 1.43):
        b.box("Pad edge", x, 0.52, 2.83, 0.08, 2.88, 0.025, "Hazard")
    b.box("Roof cross east-west", 0, 0.52, 2.84, 1.72, 0.44, 0.045, "MedRed")
    b.box("Roof cross north-south", 0, 0.52, 2.86, 0.44, 1.72, 0.045, "MedRed")


def laboratory(b):
    b.box("Sealed laboratory", 0, 0.22, 0.16, 4.65, 4.0, 1.47, "PaintSteelBlue")
    profile = [(-2.2, 1.6), (2.2, 1.6)]
    profile.extend((2.2 * cos(i * pi / 8), 1.6 + 1.48 * sin(i * pi / 8)) for i in range(1, 8))
    b.prism("Observation barrel vault", 0.21, 3.63, profile, "Glass")
    for y in (-1.59, -0.65, 0.34, 1.33, 1.99):
        rib = [(-2.22, 1.63), (2.22, 1.63)]
        rib.extend((2.29 * cos(i * pi / 8), 1.6 + 1.58 * sin(i * pi / 8)) for i in range(1, 8))
        b.prism("Vault rib", y, 0.105, rib, "SteelGray")
    b.box("Research light strip", 0, -1.82, 1.38, 4.45, 0.11, 0.14, "LabGlow")
    b.facade(-1.82, 4.1, 0.64, "SteelDark", "Glass", 4)


def farm(b):
    for x in (-1.85, -0.42):
        b.box("Raised bed", x, -0.24, 0.16, 1.2, 3.17, 0.29, "Soil")
        for offset in (-0.32, 0, 0.32):
            b.box("Crop row", x + offset, -0.24, 0.42, 0.17, 2.87, 0.29, "Crop")
    profile = [(0.52, 0.21), (2.55, 0.21), (2.55, 1.45), (1.54, 2.18), (0.52, 1.45)]
    for y in (-1.8, -0.68, 0.44, 1.52):
        for x in (0.59, 2.49):
            b.box("Greenhouse column", x, y, 0.18, 0.13, 0.12, 1.32, "MetalLight")
        b.prism("Greenhouse roof truss", y, 0.10,
                [(0.52, 1.43), (2.55, 1.43), (1.54, 2.18)], "MetalLight")
    b.prism("Greenhouse shell", -0.07, 3.25, profile, "Glass")
    b.tube("Water silo", -1.11, 1.74, 0.16, 0.55, 1.73, "PaintSteelBlue")
    b.tube("Silo cap", -1.11, 1.74, 1.89, 0.55, 0.43, "MetalLight", 0.16)


def factory(b):
    b.box("Foundry hall", 0.4, 0.23, 0.16, 4.7, 3.95, 2.12, "SteelDark")
    b.prism("Sawtooth roof", 0.23, 4.05,
            [(-2, 2.24), (2.8, 2.24), (2.8, 2.53), (1.92, 3.03), (1.77, 2.54),
             (0.48, 3.03), (0.31, 2.54), (-0.91, 3.03), (-1.09, 2.54), (-2, 2.87)], "SteelGray")
    b.shutter(0.68, -1.8, 1.56, 1.67)
    b.box("Furnace grille", -1.1, -1.82, 0.86, 1.14, 0.16, 0.7, "HeatGlow")
    for x in (-1.47, -1.11, -0.75):
        b.box("Grille strut", x, -1.93, 0.86, 0.09, 0.12, 0.7, "SteelDark")
    for x, height in ((-2.48, 3.87), (-1.2, 4.27)):
        b.tube("Exhaust stack", x, 1.48, 0.18, 0.32, height, "Rust", 0.24)
        for z in (height - 0.22, height - 0.63):
            b.tube("Stack collar", x, 1.48, z, 0.35, 0.14, "MetalLight")
    b.box("Front hazard beam", 0.52, -1.87, 1.97, 4.19, 0.09, 0.14, "Hazard")


def warehouse(b):
    b.box("Distribution hangar", 0, 0.43, 0.16, 5.6, 3.3, 1.79, "SteelGray")
    b.prism("Raised hangar roof", 0.43, 3.56,
            [(-2.91, 1.92), (2.91, 1.92), (2.91, 2.09), (2.09, 2.57), (-2.09, 2.57), (-2.91, 2.09)], "SteelDark")
    for x in (-1.57, 0, 1.57):
        b.shutter(x, -1.27, 1.14, 1.22)
        b.box("Dock step", x, -1.55, 0.16, 1.33, 0.66, 0.14, "Concrete")
        b.box("Dock lamp", x, -1.37, 1.56, 0.32, 0.11, 0.16, "WindowGlow")
    for x in (-2.32, -0.84, 0.84, 2.32):
        b.box("Gold safety post", x, -1.74, 0.16, 0.1, 0.1, 0.47, "Hazard")


SPECS = [
    ("Headquarters", headquarters, 6.8, 6.8, 3.72, 1.5, 1.7, "PaintOlive", "Hazard"),
    ("Barracks", barracks, 7.5, 4.35, 2.08, 2.15, 0.65, "PaintOlive", "WindowGlow"),
    ("Hospital", hospital, 5.9, 5.8, 2.65, 1.92, 0.45, "MedWhite", "MedRed"),
    ("ResearchLab", laboratory, 5.8, 5.8, 1.66, 2.04, 1.24, "PaintSteelBlue", "LabGlow"),
    ("FoodFarm", farm, 6.9, 5.25, 0.18, -2.66, 1.3, "PaintOlive", "Crop"),
    ("SteelFactory", factory, 6.85, 5.7, 2.56, 2.24, 0.85, "SteelGray", "HeatGlow"),
    ("Warehouse", warehouse, 6.8, 5.2, 2.59, 1.76, 0.75, "SteelGray", "Hazard"),
]


def upgrades(b, width, depth, height, x, y, main, accent):
    b.group = "Tier1"
    b.box("Concrete foundation", 0, 0, 0, width, depth, 0.18, "Concrete")
    b.box("Recessed service ramp", 0, -depth / 2 + 0.25, 0.16, 1.42, 0.48, 0.08, "SteelGray")
    b.group = "Tier2"
    for side in (-1, 1):
        b.box("Restored path", side * (width / 2 - 0.32), 0, 0.18, 0.34, depth - 0.64, 0.1, "ConcreteDark")
    b.group = "Tier3"
    for side in (-1, 1):
        for post in (-1, 1):
            b.box("Reinforced corner", side * (width / 2 - 0.36),
                  post * (depth / 2 - 0.36), 0.18, 0.27, 0.27, 0.76, "SteelGray")
    b.group = "Tier4"
    b.box("Service housing", x, y, height, 0.81, 0.8, 0.49, main)
    b.box("Service housing cap", x, y, height + 0.44, 0.9, 0.88, 0.13, "SteelDark")
    b.group = "Tier5"
    b.tube("Monitoring signal pole", x, y, height + 0.56, 0.045, 0.63, "MetalLight")
    b.tube("Signal marker", x, y, height + 1.15, 0.12, 0.12, accent)
    b.group = "Tier6"
    b.box("Service housing armor", x, y - 0.411, height + 0.08, 0.75, 0.09, 0.28, "SteelGray")
    b.box("Armor designation strip", x, y - 0.47, height + 0.20, 0.61, 0.045, 0.06, "Hazard")
    b.group = "Tier7"
    for side in (-1, 1):
        b.box("Perimeter light", side * (width / 2 - 0.36), -depth / 2 + 0.36,
              0.93, 0.19, 0.19, 0.15, accent)


def export_model(b):
    joined = []
    for name, parts in b.parts.items():
        bpy.ops.object.select_all(action="DESELECT")
        for obj in parts:
            obj.select_set(True)
            bpy.context.view_layer.objects.active = obj
        bpy.ops.object.duplicate()
        bpy.ops.object.join()
        obj = bpy.context.object
        bpy.context.scene.cursor.location = (0, 0, 0)
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
        obj.name = name
        obj.data.name = b.name + "_" + name
        joined.append(obj)
        obj.data.calc_loop_triangles()
    triangles = sum(len(obj.data.loop_triangles) for obj in joined)
    bpy.ops.object.select_all(action="DESELECT")
    for obj in joined:
        obj.select_set(True)
    bpy.ops.export_scene.fbx(filepath=str(EXPORT / (b.name + ".fbx")),
                             use_selection=True, add_leaf_bones=False, bake_anim=False)
    for obj in joined:
        bpy.data.objects.remove(obj, do_unlink=True)
    print(f"{b.name}: {triangles} triangles across eight groups", flush=True)


def main():
    EXPORT.mkdir(parents=True, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    for index, (name, build, width, depth, height, x, y, main_color, accent) in enumerate(SPECS):
        b = Building(name)
        build(b)
        upgrades(b, width, depth, height, x, y, main_color, accent)
        export_model(b)
        offset = Vector(((index % 4 - 1.5) * 9, (index // 4 - 0.5) * 9, 0))
        for part in b.collection.objects:
            part.location += offset
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.mesh.primitive_plane_add(size=180, location=(0, 0, -0.02))
    bpy.context.object.name = "Preview ground"
    bpy.context.object.data.materials.append(material("ConcreteDark"))
    bpy.ops.object.camera_add(location=(9, -27, 31))
    camera = bpy.context.object
    camera.rotation_euler = (Vector((0, 0, 0.8)) - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera.data.type = "ORTHO"
    camera.data.ortho_scale = 40
    scene.camera = camera
    for name, location, energy, size, color in [
        ("Key", (-10, -12, 22), 5500, 14, (1, 0.84, 0.65)),
        ("Fill", (10, -2, 15), 2800, 13, (0.61, 0.78, 1)),
        ("Rim", (4, 11, 20), 4800, 12, (0.83, 0.93, 1))
    ]:
        bpy.ops.object.light_add(type="AREA", location=location)
        light = bpy.context.object
        light.name = name
        light.rotation_euler = (-light.location).to_track_quat("-Z", "Y").to_euler()
        light.data.energy, light.data.size, light.data.color = energy, size, color
    scene.world = bpy.data.worlds.new("Preview atmosphere")
    scene.world.use_nodes = True
    scene.world.node_tree.nodes.get("Background").inputs["Strength"].default_value = 0.22
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 16
    scene.cycles.use_denoising = True
    scene.render.resolution_x, scene.render.resolution_y = 1500, 820
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.filepath = "//BaseBuildings.png"
    bpy.context.preferences.filepaths.save_version = 0
    for screen in bpy.data.screens:
        for area in screen.areas:
            if area.type == "VIEW_3D":
                area.spaces.active.region_3d.view_perspective = "CAMERA"
    bpy.ops.wm.save_as_mainfile(filepath=str(SOURCE / "BaseBuildings.blend"))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    main()
