"""Regenerates the package table of THIRD_PARTY_LICENSES.md from Packages/packages-lock.json and the Unity package cache.

Usage (project root):  python -I Tools/generate_license_table.py
Needs the project to have been opened once (Library/PackageCache). Built-in packages are read from the installed Unity editor.
The script only READS the project; it rewrites THIRD_PARTY_LICENSES.md between the AUTO markers.
"""
import glob
import json
import os
import re
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DOC = os.path.join(ROOT, "THIRD_PARTY_LICENSES.md")
BEGIN, END = "<!-- AUTO:packages:begin -->", "<!-- AUTO:packages:end -->"


def unity_builtin_root():
    version = ""
    with open(os.path.join(ROOT, "ProjectSettings", "ProjectVersion.txt"), encoding="utf-8") as f:
        for line in f:
            if line.startswith("m_EditorVersion:"):
                version = line.split(":", 1)[1].strip()
    candidates = [
        os.path.join(os.environ.get("DEADZONE_UNITY_DIR", ""), "Data", "Resources", "PackageManager", "BuiltInPackages"),
        "C:/Program Files/Unity/Hub/Editor/%s/Editor/Data/Resources/PackageManager/BuiltInPackages" % version,
    ]
    return next((c for c in candidates if os.path.isdir(c)), "")


def classify(text):
    head = " ".join(text[:6000].split())
    if "Unity Companion License" in head or "Unity Companion Package License" in head:
        return "Unity Companion License (UCL)"
    if "Unity Package Distribution License" in head:
        return "Unity Package Distribution License"
    if "Unity Terms of Service" in head or "Unity Software Additional Terms" in head:
        return "Unity Terms of Service"
    if "Unity Version Control" in head and "Unity Companion" in head:
        return "Unity Companion License (UCL)"
    if re.search(r"MIT License|Permission is hereby granted, free of charge", head):
        return "MIT"
    if "Apache License" in head:
        return "Apache-2.0"
    first = " ".join(head.split())[:60]
    return "İNCELE: " + first if first else "İNCELE: lisans dosyası boş"


def has_runtime_code(base):
    """True when the package has an assembly that is not limited to the Editor platform."""
    for asmdef in glob.glob(os.path.join(base, "**", "*.asmdef"), recursive=True):
        try:
            with open(asmdef, encoding="utf-8") as f:
                data = json.load(f)
        except (OSError, ValueError):
            continue
        platforms = data.get("includePlatforms", [])
        if platforms != ["Editor"] and "Test" not in os.path.basename(asmdef) and "/Tests/" not in asmdef.replace("\\", "/"):
            return True
    return False


def main():
    with open(os.path.join(ROOT, "Packages", "packages-lock.json"), encoding="utf-8") as f:
        lock = json.load(f)["dependencies"]
    cache = {}
    for path in glob.glob(os.path.join(ROOT, "Library", "PackageCache", "*")):
        pj = os.path.join(path, "package.json")
        if os.path.exists(pj):
            try:
                with open(pj, encoding="utf-8") as f:
                    cache[json.load(f)["name"]] = path
            except (OSError, ValueError):
                pass
    builtin = unity_builtin_root()
    rows = []
    for name, info in sorted(lock.items()):
        if name.startswith("com.unity.modules."):
            continue
        source = info.get("source", "")
        if name in cache:
            base = cache[name]
        elif builtin and os.path.isdir(os.path.join(builtin, name)):
            base = os.path.join(builtin, name)
        elif source == "embedded":
            base = os.path.join(ROOT, "Packages", name)
        else:
            base = ""
        license_text = ""
        notices = False
        if base:
            for candidate in ("LICENSE.md", "License.md", "LICENSE.txt", "LICENSE", "License.txt"):
                path = os.path.join(base, candidate)
                if os.path.exists(path):
                    with open(path, encoding="utf-8", errors="ignore") as f:
                        license_text = f.read()
                    break
            notices = os.path.exists(os.path.join(base, "Third Party Notices.md"))
        license_name = classify(license_text) if license_text else "İNCELE: lisans dosyası bulunamadı"
        if not license_text and base and os.path.exists(os.path.join(base, "package.json")):
            try:
                with open(os.path.join(base, "package.json"), encoding="utf-8") as f:
                    meta = json.load(f)
                if meta.get("licensesUrl") or meta.get("license"):
                    license_name = "İNCELE: " + (meta.get("license") or "") + " " + (meta.get("licensesUrl") or "")
            except (OSError, ValueError):
                pass
        runtime = "evet" if base and has_runtime_code(base) else ("hayır (yalnız Editor)" if base else "?")
        rows.append("| `%s` | %s | %s | %s | %s | %s |" % (name, info.get("version", ""), source, license_name, "var" if notices else "-", runtime))
    table = ["| Paket | Sürüm | Kaynak | Lisans | Üçüncü taraf bildirimi | Çalışma zamanı kodu |", "| --- | --- | --- | --- | --- | --- |"] + rows
    block = "%s\n%s\n%s" % (BEGIN, "\n".join(table), END)
    with open(DOC, encoding="utf-8", newline="") as f:
        doc = f.read()
    if BEGIN not in doc or END not in doc:
        sys.exit("THIRD_PARTY_LICENSES.md has no AUTO markers")
    start, stop = doc.index(BEGIN), doc.index(END) + len(END)
    with open(DOC, "w", encoding="utf-8", newline="") as f:
        f.write(doc[:start] + block + doc[stop:])
    print("package rows:", len(rows), "needing review:", sum(1 for r in rows if "İNCELE" in r))


if __name__ == "__main__":
    main()
