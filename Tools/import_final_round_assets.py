#!/usr/bin/env python3
"""Bring the given assets for the final round into Assets/ without creating new content.

* Sounds/*.ogg are Ogg **Opus**, which Unity cannot import: each is transcoded (ffmpeg, lossless container change to
  16-bit PCM WAV at the source's 48 kHz decode rate) into Assets/DepthLab/Audio/Sounds/<name>.wav.
* Sounds/*.wav are copied as they are.
* A short list of Minecraft sounds (Ogg Vorbis, importable) and textures is copied from the project's
  [VAMR-BaseResource] pack (Texture/minecraft) into Assets/DepthLab/Audio/Minecraft and Assets/DepthLab/Minecraft/Final.

Every copied or transcoded file is listed in docs/asset-sources.csv (source, target, method). Run from the project root:

    python Tools/import_final_round_assets.py
"""
import csv
import os
import shutil
import subprocess
import sys

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SOUNDS = os.path.join(ROOT, "Sounds")
PACK = os.path.join(ROOT, "Texture", "minecraft")
AUDIO_OUT = os.path.join(ROOT, "Assets", "DepthLab", "Audio")
TEXTURE_OUT = os.path.join(ROOT, "Assets", "DepthLab", "Minecraft", "Final")
MANIFEST = os.path.join(ROOT, "docs", "asset-sources.csv")

MINECRAFT_SOUNDS = [
    "random/explode1.ogg", "random/explode2.ogg", "random/explode3.ogg", "random/explode4.ogg",
    "random/fuse.ogg", "random/bow.ogg", "random/click.ogg", "random/orb.ogg", "random/lever.ogg",
    "damage/hit1.ogg", "damage/hit2.ogg", "damage/hit3.ogg", "damage/fallsmall.ogg", "damage/fallbig.ogg",
    "liquid/splash.ogg", "note/bass.ogg", "note/pling.ogg",
    "mob/villager/haggle1.ogg", "mob/villager/haggle2.ogg", "mob/villager/haggle3.ogg",
    "ambient/cave/cave1.ogg", "ambient/cave/cave3.ogg", "ambient/cave/cave7.ogg", "ambient/cave/cave11.ogg",
    "fire/ignite.ogg",
    # Round 2: the hub core's rare distant rumble; pond splashes.
    "ambient/weather/thunder1.ogg", "ambient/weather/thunder3.ogg",
    "liquid/splash1.ogg", "liquid/splash2.ogg",
]
MINECRAFT_TEXTURES = [
    "textures/gui/widgets.png", "textures/particle/particles.png", "textures/font/ascii.png",
    "textures/blocks/redstone_lamp_on.png", "textures/blocks/redstone_lamp_off.png",
    # Round 2: the annex double doors, and the low-poly pond (lily pads, reeds, mossy rocks, sandy bed).
    "textures/blocks/alt doors/altdoortop2.png", "textures/blocks/alt doors/altdoorbottom2.png",
    "textures/blocks/waterlily.png", "textures/blocks/reeds.png",
    "textures/blocks/cobblestone_mossy.png", "textures/blocks/sand.png",
    # Round 3: the comfort vignette (its brightness is the mask: dark centre, light edges).
    "textures/misc/vignette.png",
]


def is_vorbis(path):
    with open(path, "rb") as handle:
        head = handle.read(64)
    return head[:4] == b"OggS" and b"\x01vorbis" in head


def main():
    ffmpeg = shutil.which("ffmpeg")
    if ffmpeg is None:
        sys.exit("ffmpeg is required to transcode the Opus files in Sounds/.")
    rows = []
    os.makedirs(os.path.join(AUDIO_OUT, "Sounds"), exist_ok=True)
    os.makedirs(os.path.join(AUDIO_OUT, "Minecraft"), exist_ok=True)
    os.makedirs(TEXTURE_OUT, exist_ok=True)

    for name in sorted(os.listdir(SOUNDS)):
        source = os.path.join(SOUNDS, name)
        stem, ext = os.path.splitext(name)
        if ext.lower() == ".ogg":
            target = os.path.join(AUDIO_OUT, "Sounds", stem + ".wav")
            subprocess.run([ffmpeg, "-v", "error", "-y", "-i", source, "-c:a", "pcm_s16le", target], check=True)
            rows.append(("Sounds/" + name, rel(target), "ffmpeg Opus -> PCM WAV (Unity cannot import Opus)"))
        elif ext.lower() == ".wav":
            target = os.path.join(AUDIO_OUT, "Sounds", name)
            shutil.copy2(source, target)
            rows.append(("Sounds/" + name, rel(target), "copied"))

    for item in MINECRAFT_SOUNDS:
        source = os.path.join(PACK, "sounds", item)
        if not os.path.isfile(source) or not is_vorbis(source):
            print("skipped (missing or not Vorbis):", item)
            continue
        target = os.path.join(AUDIO_OUT, "Minecraft", item.replace("/", "_"))
        shutil.copy2(source, target)
        rows.append(("Texture/minecraft/sounds/" + item, rel(target), "copied"))

    for item in MINECRAFT_TEXTURES:
        source = os.path.join(PACK, item)
        if not os.path.isfile(source):
            print("skipped (missing):", item)
            continue
        target = os.path.join(TEXTURE_OUT, os.path.basename(item))
        shutil.copy2(source, target)
        rows.append(("Texture/minecraft/" + item, rel(target), "copied"))

    # Rows this script does not write (other tools record their outputs here too) are kept after its own.
    own = {row[1] for row in rows}
    kept = []
    if os.path.isfile(MANIFEST):
        with open(MANIFEST, newline="", encoding="utf-8") as handle:
            kept = [row for row in list(csv.reader(handle))[1:] if len(row) == 3 and row[1] not in own and
                    not row[1].startswith(("Assets/DepthLab/Audio/", "Assets/DepthLab/Minecraft/Final/"))]
    os.makedirs(os.path.dirname(MANIFEST), exist_ok=True)
    with open(MANIFEST, "w", newline="", encoding="utf-8") as handle:
        writer = csv.writer(handle)
        writer.writerow(["source", "target", "method"])
        writer.writerows(rows)
        writer.writerows(kept)
    print(len(rows), "files ->", rel(MANIFEST), "(" + str(len(kept)) + " rows from other tools kept)")


def rel(path):
    return os.path.relpath(path, ROOT).replace("\\", "/")


if __name__ == "__main__":
    main()
