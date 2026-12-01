#!/usr/bin/env python3
"""Convert the project's Paradox Clausewitz models (binary pdxasset .mesh + DXT .dds) into DepthLab reference models.

Writes <out>/Meshes/<model>.bytes (the "DLRM" layout read by DepthLab.Models.ReferenceModelData) and
<out>/Textures/<stem>.png (RGB, at most 1024 px), plus Unity .meta files for files that do not have one yet.
Unity then builds meshes, materials and prefabs with DEPTHLAB > Reference Models > Build Prefabs.

    python Tools/pdx_to_unity.py [--models Models] [--out Assets/DepthLab/ReferenceModels]

Only static geometry is converted (bind pose): .anim files and "Collision" parts are skipped. Needs numpy and Pillow.
"""
import argparse
import os
import struct
import uuid

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
FOLDER_META = ("fileFormatVersion: 2\nguid: {}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n"
               "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")
# Clausewitz models are Y-up and face -Z. Negating x and z turns them 180 degrees about Y (winding unchanged) to face +Z.
TURN = np.array([-1, 1, -1], np.float32)


def parse(path):
    """Parses a binary pdxasset into nested {name, props, children} nodes."""
    with open(path, "rb") as handle:
        data = handle.read()
    if data[:4] != b"@@b@":
        raise ValueError("not a binary pdxasset: " + path)
    pos = 4
    root = {"name": "file", "props": {}, "children": []}
    stack = [root]
    while pos < len(data):
        tag = data[pos:pos + 1]
        if tag == b"!":
            length = data[pos + 1]
            name = data[pos + 2:pos + 2 + length].decode("latin-1")
            pos += 2 + length
            kind = data[pos:pos + 1].decode()
            count = struct.unpack_from("<i", data, pos + 1)[0]
            if kind == "i":
                value = np.frombuffer(data, "<i4", count, pos + 5)
                pos += 5 + 4 * count
            elif kind == "f":
                value = np.frombuffer(data, "<f4", count, pos + 5)
                pos += 5 + 4 * count
            elif kind == "s":
                size = struct.unpack_from("<i", data, pos + 5)[0]
                value = data[pos + 9:pos + 9 + size].rstrip(b"\0").decode("latin-1")
                pos += 9 + size
            else:
                raise ValueError("unknown property type %r in %s" % (kind, path))
            stack[-1]["props"][name] = value
        elif tag == b"[":
            depth = 0
            while data[pos:pos + 1] == b"[":
                depth += 1
                pos += 1
            end = data.index(b"\0", pos)
            node = {"name": data[pos:end].decode("latin-1"), "props": {}, "children": []}
            pos = end + 1
            del stack[depth:]
            stack[-1]["children"].append(node)
            stack.append(node)
        else:
            raise ValueError("unexpected byte at %d in %s" % (pos, path))
    return root


def mesh_parts(path):
    """Returns the textured mesh parts of a .mesh file: texture stem, positions, normals, UVs and triangles."""
    def meshes(node):
        for child in node["children"]:
            if child["name"] == "mesh":
                yield child
            else:
                yield from meshes(child)

    parts = []
    for mesh in meshes(parse(path)):
        material = next((child for child in mesh["children"] if child["name"] == "material"), None)
        if material is None or material["props"].get("shader") == "Collision":
            continue
        props = mesh["props"]
        parts.append({
            "texture": os.path.splitext(material["props"]["diff"])[0],
            "positions": props["p"].reshape(-1, 3).astype(np.float32),
            "normals": props["n"].reshape(-1, 3).astype(np.float32),
            "uvs": props["u0"].reshape(-1, 2).astype(np.float32),
            "triangles": props["tri"].reshape(-1, 3).astype(np.int32),
        })
    return parts


def encode(parts, path):
    data = bytearray(b"DLRM") + struct.pack("<ii", 1, len(parts))
    for part in parts:
        positions = part["positions"] * TURN
        normals = part["normals"] * TURN
        uvs = part["uvs"].copy()
        uvs[:, 1] = 1 - uvs[:, 1]  # D3D top-left UV origin to Unity bottom-left
        triangles = part["triangles"]
        if triangles.min() < 0 or triangles.max() >= len(positions):
            raise ValueError("index out of range in " + path)
        stem = part["texture"].encode("utf-8")
        data += struct.pack("<i", len(stem)) + stem + struct.pack("<ii", len(positions), triangles.size)
        for array, kind in ((positions, "<f4"), (normals, "<f4"), (uvs, "<f4"), (triangles, "<i4")):
            data += array.astype(kind).tobytes()
    return bytes(data)


def write_meta(path, folder=False):
    meta = path + ".meta"
    if os.path.exists(meta):
        return
    text = FOLDER_META.format(uuid.uuid4().hex) if folder else "fileFormatVersion: 2\nguid: " + uuid.uuid4().hex
    with open(meta, "w", encoding="utf-8", newline="") as handle:
        handle.write(text)


def ensure_folder(path):
    os.makedirs(path, exist_ok=True)
    write_meta(path.rstrip("\\/"), folder=True)


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--models", default=os.path.join(ROOT, "Models"), help="folder with .mesh and .dds files")
    parser.add_argument("--out", default=os.path.join(ROOT, "Assets", "DepthLab", "ReferenceModels"))
    parser.add_argument("--max-texture", type=int, default=1024, help="longest texture side in pixels")
    args = parser.parse_args()

    mesh_folder = os.path.join(args.out, "Meshes")
    texture_folder = os.path.join(args.out, "Textures")
    for folder in (args.out, mesh_folder, texture_folder):
        ensure_folder(folder)
    files = {}
    for folder, _, names in os.walk(args.models):
        for name in names:
            files[name.lower()] = os.path.join(folder, name)

    textures = set()
    for key in sorted(name for name in files if name.endswith(".mesh")):
        path = files[key]
        model = os.path.splitext(os.path.basename(path))[0]
        parts = mesh_parts(path)
        if not parts:
            continue
        target = os.path.join(mesh_folder, model + ".bytes")
        with open(target, "wb") as handle:
            handle.write(encode(parts, path))
        write_meta(target)
        textures.update(part["texture"] for part in parts)
        print("mesh    %-40s parts=%d vertices=%d" % (model, len(parts), sum(len(p["positions"]) for p in parts)))

    for stem in sorted(textures):
        source = files.get(stem.lower() + ".dds")
        if source is None:
            print("texture %s.dds not found" % stem)
            continue
        image = Image.open(source).convert("RGB")
        scale = min(1.0, args.max_texture / max(image.size))
        if scale < 1:
            image = image.resize((int(image.width * scale), int(image.height * scale)), Image.LANCZOS)
        target = os.path.join(texture_folder, stem + ".png")
        image.save(target, optimize=True)
        write_meta(target)
        print("texture %-40s %dx%d" % (stem, image.width, image.height))


if __name__ == "__main__":
    main()
