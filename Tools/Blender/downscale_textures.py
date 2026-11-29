"""Downscale every .tga/.png under a folder to at most MAX px and store it as PNG, keeping Unity .meta files (GUIDs).

Run headless (no GUI, no scene changes):
  blender -b --factory-startup --python Tools/Blender/downscale_textures.py -- <folder> [max_px=1024]
A .tga becomes .png of the same base name and its .meta is renamed, so materials keep their references.
Alpha is kept as a packed channel (metallic/smoothness maps), colour data is not transformed.
"""
import os
import sys

import bpy


def downscale(path, max_px):
    img = bpy.data.images.load(path, check_existing=False)
    try:
        img.alpha_mode = "CHANNEL_PACKED"
        img.colorspace_settings.is_data = True  # raw bytes in, raw bytes out
        w, h = img.size
        scale = min(1.0, max_px / float(max(w, h)))
        nw, nh = max(1, int(w * scale)), max(1, int(h * scale))
        if (nw, nh) != (w, h):
            img.scale(nw, nh)
        base, ext = os.path.splitext(path)
        out = base + ".png"
        img.filepath_raw = out
        img.file_format = "PNG"
        img.save()
        if ext.lower() != ".png":
            os.remove(path)
            if os.path.exists(path + ".meta"):
                os.replace(path + ".meta", out + ".meta")
        return w, h, nw, nh
    finally:
        bpy.data.images.remove(img)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if not argv:
        sys.exit(__doc__)
    root, max_px = argv[0], int(argv[1]) if len(argv) > 1 else 1024
    count = 0
    for folder, _, files in os.walk(root):
        for name in sorted(files):
            if name.lower().endswith((".tga", ".png")):
                path = os.path.join(folder, name)
                w, h, nw, nh = downscale(path, max_px)
                count += 1
                print(f"DZ_TEX {w}x{h} -> {nw}x{nh} {os.path.relpath(path, root)}")
    print(f"DZ_TEX_DONE {count}")


main()
