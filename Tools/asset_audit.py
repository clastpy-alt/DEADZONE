#!/usr/bin/env python3
"""Static asset audit for DEADZONE (7.txt FINAL.01).

Scans Assets/ and Packages/ without opening Unity:
- duplicate or missing .meta GUIDs
- unresolved script references in prefabs/scenes (would show as "missing script")
- unresolved material/shader references (pink materials / missing shaders)
- renderers with an empty material slot
- placeholder files (_PH / [PLACEHOLDER])
- files above 10 MB (5 GB budget review)

Usage: python -I Tools/asset_audit.py [--json]
Writes Reports/asset_audit.md unless --json is given.
"""
import json
import os
import re
import sys
from collections import defaultdict

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCAN_ROOTS = [os.path.join(ROOT, "Assets"), os.path.join(ROOT, "Packages")]
INDEX_ROOTS = SCAN_ROOTS + [os.path.join(ROOT, "Library", "PackageCache")]
YAML_EXT = (".unity", ".prefab", ".mat", ".asset", ".controller", ".anim", ".overrideController")
GUID_RE = re.compile(r"^guid:\s*([0-9a-f]{32})\s*$", re.M)
REF_RE = re.compile(r"guid:\s*([0-9a-f]{32})")
SCRIPT_RE = re.compile(r"m_Script:\s*\{[^}]*guid:\s*([0-9a-f]{32})")
BUILTIN_SHADER_RE = re.compile(
    r"m_Shader:\s*\{fileID:\s*4800000,\s*guid:\s*([0-9a-f]{32}),\s*type:\s*3\}"
)
BUILTIN_PREFIX = "0000000000000000"
LARGE_BYTES = 10 * 1024 * 1024


def meta_guid(path):
    try:
        with open(path, "r", encoding="utf-8", errors="ignore") as handle:
            match = GUID_RE.search(handle.read(4096))
            return match.group(1) if match else None
    except OSError:
        return None


def scan_metas():
    by_guid = {}
    duplicates = []
    for base in INDEX_ROOTS:
        if not os.path.isdir(base):
            continue
        for folder, _dirs, files in os.walk(base):
            for name in files:
                if not name.endswith(".meta"):
                    continue
                guid = meta_guid(os.path.join(folder, name))
                if guid is None:
                    continue
                if guid in by_guid:
                    duplicates.append((guid, by_guid[guid], os.path.join(folder, name)))
                else:
                    by_guid[guid] = os.path.join(folder, name)
    return by_guid, duplicates


def inspect_yaml(by_guid):
    missing_scripts = []
    missing_refs = []
    builtin_shaders = set()
    empty_materials = 0
    for base in SCAN_ROOTS:
        if not os.path.isdir(base):
            continue
        for folder, _dirs, files in os.walk(base):
            for name in files:
                if not name.endswith(YAML_EXT):
                    continue
                path = os.path.join(folder, name)
                try:
                    with open(path, "r", encoding="utf-8", errors="ignore") as handle:
                        text = handle.read()
                except OSError:
                    continue
                rel = os.path.relpath(path, ROOT)
                builtin = set(BUILTIN_SHADER_RE.findall(text))
                builtin_shaders.update(guid for guid in builtin if guid not in by_guid)
                for guid in set(SCRIPT_RE.findall(text)):
                    if not guid.startswith(BUILTIN_PREFIX) and guid not in by_guid:
                        missing_scripts.append((rel, guid))
                for guid in set(REF_RE.findall(text)):
                    if guid.startswith(BUILTIN_PREFIX) or guid in by_guid or guid in builtin:
                        continue
                    missing_refs.append((rel, guid))
                empty_materials += len(re.findall(r"m_Materials:\s*\n\s*- \{fileID: 0\}", text))
    return missing_scripts, missing_refs, empty_materials, sorted(builtin_shaders)


def placeholders_and_size():
    placeholders = []
    large = []
    total = 0
    for base in SCAN_ROOTS[:1]:
        for folder, _dirs, files in os.walk(base):
            for name in files:
                path = os.path.join(folder, name)
                rel = os.path.relpath(path, ROOT)
                try:
                    size = os.path.getsize(path)
                except OSError:
                    continue
                total += size
                if "_PH" in name or "PLACEHOLDER" in rel.upper():
                    placeholders.append(rel)
                if size > LARGE_BYTES:
                    large.append((rel, size))
    return placeholders, sorted(large, key=lambda item: -item[1]), total


def main():
    by_guid, duplicates = scan_metas()
    missing_scripts, missing_refs, empty_materials, builtin_shaders = inspect_yaml(by_guid)
    placeholders, large, total = placeholders_and_size()

    result = {
        "metaGuids": len(by_guid),
        "duplicateGuids": duplicates,
        "missingScripts": missing_scripts,
        "missingReferences": missing_refs,
        "builtinShaders": builtin_shaders,
        "emptyMaterialSlots": empty_materials,
        "placeholders": len(placeholders),
        "placeholderFiles": sorted(placeholders)[:40],
        "largeFiles": large,
        "assetsBytes": total,
    }
    if "--json" in sys.argv:
        print(json.dumps(result, indent=2))
        return 0 if not (duplicates or missing_scripts or missing_refs) else 1

    lines = [
        "# Varlık denetimi (statik)",
        "",
        f"- Taranan meta GUID: {len(by_guid)}",
        f"- Yinelenen GUID: {len(duplicates)}",
        f"- Çözülemeyen script referansı: {len(missing_scripts)}",
        f"- Çözülemeyen materyal/doku referansı: {len(missing_refs)}",
        f"- Yerleşik (built-in) shader referansı: {len(builtin_shaders)}",
        f"- Boş materyal yuvası: {empty_materials}",
        f"- Placeholder dosya: {len(placeholders)}",
        f"- Assets toplam boyut: {total / (1024 * 1024):.1f} MB",
        f"- 10 MB üzeri dosya: {len(large)}",
        "",
    ]
    if duplicates:
        lines.append("## Yinelenen GUID")
        lines += [f"- `{guid}`: {a} ↔ {b}" for guid, a, b in duplicates[:20]]
        lines.append("")
    if missing_scripts:
        lines.append("## Çözülemeyen script referansları")
        lines += [f"- `{path}` → {guid}" for path, guid in missing_scripts[:40]]
        lines.append("")
    if missing_refs:
        lines.append("## Çözülemeyen materyal/doku referansları")
        lines += [f"- `{path}` → {guid}" for path, guid in missing_refs[:40]]
        lines.append("")
    if large:
        lines.append("## 10 MB üzeri dosyalar")
        lines += [f"- `{path}`: {size / (1024 * 1024):.1f} MB" for path, size in large[:40]]
        lines.append("")
    out_dir = os.path.join(ROOT, "Reports")
    os.makedirs(out_dir, exist_ok=True)
    out_path = os.path.join(out_dir, "asset_audit.md")
    with open(out_path, "w", encoding="utf-8") as handle:
        handle.write("\n".join(lines))
    print("\n".join(lines[:12]))
    print(f"\nRapor: {os.path.relpath(out_path, ROOT)}")
    problems = duplicates or missing_scripts or missing_refs
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
