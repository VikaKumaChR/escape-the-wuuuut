#!/usr/bin/env python3
"""Convert the project's Paradox Clausewitz models (binary pdxasset .mesh + DXT .dds) into DepthLab reference models.

Writes <out>/Meshes/<model>.bytes (the "DLRM" layout read by DepthLab.Models.ReferenceModelData) and
<out>/Textures/<stem>.png (RGB, at most 1024 px), plus Unity .meta files for files that do not have one yet.
Unity then builds meshes, materials and prefabs with DEPTHLAB > Reference Models > Build Prefabs.

    python Tools/pdx_to_unity.py [--models Models] [--out Assets/DepthLab/ReferenceModels]

Only static geometry is converted (bind pose): .anim files and "Collision" parts are skipped. Needs numpy and Pillow.

For the human models (--skinned) the skeleton and skin weights are also written to <out>/Skins/<model>.bytes
("DLSK" layout read by DepthLab.Models.ReferenceModelSkin), so Unity can pose them in code; no .anim is used.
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
# Diffuse maps no mesh names but a builder uses as an alternative uniform (the marines wear their own).
EXTRA_TEXTURES = ["tno_ENG_marine_diffuse"]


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


def bone_matrix(tx):
    """A Clausewitz bone "tx" (3x4, column-major) is the bone's inverse bind matrix; returns it as 4x4."""
    tx = np.asarray(tx, np.float64)
    matrix = np.eye(4)
    for column in range(4):
        matrix[:3, column] = tx[3 * column:3 * column + 3]
    return matrix


def skin_data(path):
    """Skeleton and per-vertex weights of a skinned .mesh, in the same vertex order as mesh_parts(), or None."""
    def find(node, name):
        for child in node["children"]:
            if child["name"] == name:
                yield child
            else:
                yield from find(child, name)

    root = parse(path)
    skeleton = next(find(root, "skeleton"), None)
    if skeleton is None:
        return None
    bones = []
    for bone in skeleton["children"]:
        props = bone["props"]
        bones.append({
            "name": bone["name"],
            "index": int(props["ix"][0]),
            "parent": int(props["pa"][0]) if "pa" in props else -1,
            "inverse_bind": bone_matrix(props["tx"]),
        })
    bones.sort(key=lambda b: b["index"])
    if [b["index"] for b in bones] != list(range(len(bones))):
        raise ValueError("bone indices are not 0..n-1 in " + path)
    indices, weights = [], []
    for mesh in find(root, "mesh"):
        material = next((child for child in mesh["children"] if child["name"] == "material"), None)
        if material is None or material["props"].get("shader") == "Collision":
            continue
        count = len(mesh["props"]["p"]) // 3
        skin = next((child for child in mesh["children"] if child["name"] == "skin"), None)
        if skin is None:
            ix = np.zeros((count, 4), np.int32)
            w = np.zeros((count, 4), np.float32)
            w[:, 0] = 1
        else:
            per = int(skin["props"]["bones"][0])
            ix = skin["props"]["ix"].reshape(-1, per).astype(np.int32)
            w = skin["props"]["w"].reshape(-1, per).astype(np.float32)
            if per < 4:
                ix = np.pad(ix, ((0, 0), (0, 4 - per)), constant_values=-1)
                w = np.pad(w, ((0, 0), (0, 4 - per)))
            ix, w = ix[:, :4], w[:, :4]
            w = np.where(ix < 0, 0, w)
            ix = np.where(ix < 0, 0, ix)
            total = w.sum(axis=1, keepdims=True)
            w = np.where(total > 0, w / np.maximum(total, 1e-8), np.array([1, 0, 0, 0], np.float32))
        if len(ix) != count:
            raise ValueError("skin does not match the vertex count in " + path)
        indices.append(ix)
        weights.append(w)
    if not indices:
        return None
    return {"bones": bones, "indices": np.concatenate(indices), "weights": np.concatenate(weights)}


def encode_skin(skin):
    """DLSK v1: bones (name, parent, Unity-space inverse bind 4x4 row-major), then 4 bone indices + 4 weights per vertex."""
    turn = np.diag([-1.0, 1.0, -1.0, 1.0])  # the same 180-degree turn about Y as the positions (self-inverse)
    data = bytearray(b"DLSK") + struct.pack("<ii", 1, len(skin["bones"]))
    for bone in skin["bones"]:
        name = bone["name"].encode("utf-8")
        matrix = turn @ bone["inverse_bind"] @ turn
        data += struct.pack("<i", len(name)) + name + struct.pack("<i", bone["parent"])
        data += matrix.astype("<f4").tobytes(order="C")
    indices, weights = skin["indices"], skin["weights"]
    if indices.max() >= len(skin["bones"]):
        raise ValueError("bone index out of range")
    data += struct.pack("<i", len(indices))
    for row_indices, row_weights in zip(indices.astype("<i4"), weights.astype("<f4")):
        data += row_indices.tobytes() + row_weights.tobytes()
    return bytes(data)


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
    parser.add_argument("--skinned", default="AGL_militia_infantry,TAI_militia_infantry",
                        help="comma-separated models whose skeleton and skin weights are also written")
    args = parser.parse_args()

    mesh_folder = os.path.join(args.out, "Meshes")
    texture_folder = os.path.join(args.out, "Textures")
    skin_folder = os.path.join(args.out, "Skins")
    skinned = {name.strip().lower() for name in args.skinned.split(",") if name.strip()}
    for folder in (args.out, mesh_folder, texture_folder) + ((skin_folder,) if skinned else ()):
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
        if model.lower() in skinned:
            skin = skin_data(path)
            if skin is None or len(skin["indices"]) != sum(len(p["positions"]) for p in parts):
                print("skin    %-40s skipped (no skeleton or vertex mismatch)" % model)
            else:
                target = os.path.join(skin_folder, model + ".bytes")
                with open(target, "wb") as handle:
                    handle.write(encode_skin(skin))
                write_meta(target)
                print("skin    %-40s bones=%d" % (model, len(skin["bones"])))

    # Skins with no mesh of their own (another uniform for the same body) are converted too.
    textures.update(EXTRA_TEXTURES)
    for stem in sorted(textures):
        source = files.get(stem.lower() + ".dds")
        if source is None:
            # A diffuse shipped only as a camouflage variant (Type20_CHI_diffuse for Type20_diffuse): use that.
            prefix = stem.lower()[:-len("_diffuse")] + "_" if stem.lower().endswith("_diffuse") else None
            variants = sorted(k for k in files if prefix and k.startswith(prefix) and k.endswith("_diffuse.dds"))
            if variants:
                source = files[variants[0]]
                print("texture %s.dds not found, using variant %s" % (stem, variants[0]))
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
