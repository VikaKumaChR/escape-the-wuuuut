#!/usr/bin/env python3
"""Draw the README art from the game's own files. No image here comes from an AI model.

Writes docs/images/hero.png, docs/images/chapters.png and docs/images/icons/*.png.

Inputs (all in this repository except Batang):
  Assets/DepthLab/Minecraft/*.png                  block textures copied from the given pack (Texture/minecraft)
  Assets/DepthLab/Minecraft/Final/widgets.png      the pack's UI sheet (terminal frame, CRT strip, bars, lamps)
  Assets/DepthLab/Minecraft/Final/ascii.png        the pack's bitmap font (headers)
  Assets/Localization/Fonts/unifont-18.0.02.otf    GNU Unifont (Chinese, small Latin)
  C:/Windows/Fonts/batang.ttc                      Batang, for Korean (Windows system font, not shipped)
  docs/images/final-round/*.png                    screenshots captured in the Unity editor

Every sprite, diagram and layout below is drawn by this script; the colours are the console
colours of docs/en/final-round.md (UI style spec).

Run from anywhere:  python Tools/make_readme_art.py
"""
import math
import os

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))


def path(*parts):
    return os.path.join(ROOT, *parts)


MC = path("Assets", "DepthLab", "Minecraft")
OUT = path("docs", "images")
SHOTS = path("docs", "images", "final-round")
UNIFONT = path("Assets", "Localization", "Fonts", "unifont-18.0.02.otf")
BATANG = os.path.join(os.environ.get("WINDIR", "C:/Windows"), "Fonts", "batang.ttc")

GREEN = (0x7D, 0xFF, 0x6B)
BODY = (0xD1, 0xF5, 0xC7)
AMBER = (0xFF, 0xB0, 0x1A)
RED = (0xE0, 0x30, 0x1F)
DIM = (0x5C, 0x5C, 0x4F)
INK = (10, 13, 9)
FACE = (11, 15, 10)


def block(name):
    return Image.open(os.path.join(MC, name + ".png")).convert("RGBA")


WIDGETS = Image.open(os.path.join(MC, "Final", "widgets.png")).convert("RGBA")
ASCII = Image.open(os.path.join(MC, "Final", "ascii.png")).convert("RGBA")
CRT = WIDGETS.crop((0, 3, 546, 63))          # green CRT header strip
FRAME = WIDGETS.crop((0, 65, 73, 137))       # framed square, gold corners, hollow
BAR_DARK = WIDGETS.crop((0, 138, 598, 198))
BAR_BLUE = WIDGETS.crop((0, 198, 598, 258))  # button: blue bar, gold edge
LAMP = {
    "red": WIDGETS.crop((576, 3, 621, 48)),
    "green": WIDGETS.crop((624, 0, 669, 45)),
    "grey": WIDGETS.crop((672, 0, 717, 45)),
}


# ---------------------------------------------------------------- helpers

def over(dst, src, x, y):
    """Alpha-composite src onto dst at (x, y); src may hang over any edge."""
    x, y = int(round(x)), int(round(y))
    cx, cy = max(0, -x), max(0, -y)
    if cx or cy:
        src = src.crop((cx, cy, src.width, src.height))
        x, y = x + cx, y + cy
    if x >= dst.width or y >= dst.height or src.width <= 0 or src.height <= 0:
        return
    src = src.crop((0, 0, min(src.width, dst.width - x), min(src.height, dst.height - y)))
    dst.alpha_composite(src, (x, y))


def tile(tex, w, h, scale):
    t = tex.resize((tex.width * scale, tex.height * scale), Image.NEAREST)
    out = Image.new("RGBA", (w, h))
    for y in range(0, h, t.height):
        for x in range(0, w, t.width):
            out.paste(t, (x, y))
    return out


def shade(img, factor):
    """Multiply RGB by factor (a number, or an L image of 0-255 per pixel)."""
    if isinstance(factor, (int, float)):
        factor = Image.new("L", img.size, int(255 * factor))
    r, g, b, a = img.split()
    rgb = Image.merge("RGB", (r, g, b))
    rgb = ImageChops.multiply(rgb, Image.merge("RGB", (factor, factor, factor)))
    return Image.merge("RGBA", (*rgb.split(), a))


def vgrad(w, h, top, bottom):
    col = np.linspace(top, bottom, h).reshape(h, 1).repeat(w, 1)
    return Image.fromarray((col * 255).clip(0, 255).astype("uint8"), "L")


def tint(img, color, lift=0.5):
    """Colour a white/grey glyph; lift keeps the font's shading but stops it going muddy."""
    v = img.convert("L").point(lambda p: int(255 * (lift + (1 - lift) * p / 255)))
    solid = Image.new("RGBA", img.size, color + (255,))
    out = ImageChops.multiply(Image.merge("RGBA", (v, v, v, img.getchannel("A"))), solid)
    out.putalpha(img.getchannel("A"))
    return out


def nine(src, border, w, h, scale=1, tile_edges=False):
    """9-slice src (border in source pixels) to w x h, nearest-neighbour.

    tile_edges repeats the edge pieces instead of stretching them (the frame's rivets)."""
    if scale != 1:
        src = src.resize((src.width * scale, src.height * scale), Image.NEAREST)
        border *= scale
    b, sw, sh = border, src.width, src.height
    out = Image.new("RGBA", (w, h))
    xs = [(0, b, 0, b), (b, sw - b, b, w - b), (sw - b, sw, w - b, w)]
    ys = [(0, b, 0, b), (b, sh - b, b, h - b), (sh - b, sh, h - b, h)]
    for i, (sx0, sx1, dx0, dx1) in enumerate(xs):
        for j, (sy0, sy1, dy0, dy1) in enumerate(ys):
            if dx1 <= dx0 or dy1 <= dy0:
                continue
            piece = src.crop((sx0, sy0, sx1, sy1))
            edge = (i == 1) != (j == 1)
            if tile_edges and edge:
                part = Image.new("RGBA", (dx1 - dx0, dy1 - dy0))
                if i == 1:
                    piece = piece.resize((piece.width, dy1 - dy0), Image.NEAREST)
                    for x in range(0, part.width, piece.width):
                        part.paste(piece, (x, 0))
                else:
                    piece = piece.resize((dx1 - dx0, piece.height), Image.NEAREST)
                    for y in range(0, part.height, piece.height):
                        part.paste(piece, (0, y))
                out.paste(part, (dx0, dy0))
            else:
                out.paste(piece.resize((dx1 - dx0, dy1 - dy0), Image.NEAREST), (dx0, dy0))
    return out


def framed(w, h, scale=1):
    """The pack's console frame around a w x h box."""
    return nine(FRAME, 17, w, h, scale=scale, tile_edges=True)


def shadow(img, radius=10, offset=(8, 10), strength=170):
    a = img.getchannel("A").point(lambda v: strength if v else 0)
    s = Image.new("RGBA", (img.width + radius * 4, img.height + radius * 4))
    s.paste(Image.new("RGBA", img.size, (0, 0, 0, 255)), (radius * 2, radius * 2), a)
    s = s.filter(ImageFilter.GaussianBlur(radius))
    return s, (offset[0] - radius * 2, offset[1] - radius * 2)


def scanlines(img, every=3, factor=0.86):
    m = Image.new("L", img.size, 255)
    d = ImageDraw.Draw(m)
    for y in range(0, img.height, every):
        d.line((0, y, img.width, y), fill=int(255 * factor))
    return shade(img, m)


# ---------------------------------------------------------------- text

def _glyph(ch):
    code = ord(ch) if ord(ch) < 256 else ord("?")
    x, y = (code % 16) * 8, (code // 16) * 8
    g = ASCII.crop((x, y, x + 8, y + 8))
    bb = g.getchannel("A").getbbox()
    width = 3 if ch == " " else (bb[2] if bb else 3)
    return g, width


def btext_width(s, scale):
    return sum((_glyph(c)[1] + 1) * scale for c in s) - scale


def btext(img, x, y, s, scale, color, drop=True):
    """Pack bitmap font (ascii.png), Minecraft-style drop shadow."""
    for ch in s:
        g, w = _glyph(ch)
        if ch != " ":
            big = g.resize((8 * scale, 8 * scale), Image.NEAREST)
            if drop:
                over(img, tint(big, tuple(c // 4 for c in color)), x + scale, y + scale)
            over(img, tint(big, color), x, y)
        x += (w + 1) * scale
    return x


def _unifont_layer(s):
    f = ImageFont.truetype(UNIFONT, 16)
    w = int(f.getlength(s)) + 2
    layer = Image.new("L", (w, 18))
    d = ImageDraw.Draw(layer)
    d.fontmode = "1"
    d.text((0, 0), s, font=f, fill=255)
    return layer


def utext_width(s, scale):
    return (_unifont_layer(s).width - 2) * scale


def utext(img, x, y, s, scale, color, drop=True):
    """GNU Unifont, crisp 16 px cells, whole-number scale."""
    layer = _unifont_layer(s)
    layer = layer.resize((layer.width * scale, layer.height * scale), Image.NEAREST)
    if drop:
        sh = Image.new("RGBA", layer.size, tuple(c // 4 for c in color) + (255,))
        sh.putalpha(layer)
        over(img, sh, x + scale, y + scale)
    fg = Image.new("RGBA", layer.size, color + (255,))
    fg.putalpha(layer)
    over(img, fg, x, y)
    return x + layer.width


def ktext_width(s, size):
    return int(ImageFont.truetype(BATANG, size, index=0).getlength(s))


def ktext(img, x, y, s, size, color, drop=True):
    """Batang, for Korean (the game's Korean font)."""
    f = ImageFont.truetype(BATANG, size, index=0)
    d = ImageDraw.Draw(img)
    if drop:
        d.text((x + 2, y + 2), s, font=f, fill=tuple(c // 4 for c in color) + (255,))
    d.text((x, y), s, font=f, fill=color + (255,))
    return x + ktext_width(s, size)


# ---------------------------------------------------------------- sprites

PALETTE = {
    "k": INK, "g": GREEN, "G": (0x2E, 0x8A, 0x26), "a": AMBER, "A": (0xB8, 0x6E, 0x08),
    "w": (0xF2, 0xF2, 0xE6), "W": (0xA9, 0xB0, 0xA0), "y": (0xFF, 0xD8, 0x3A), "o": (0xFF, 0x7A, 0x1A),
    "r": RED, "b": (0x4A, 0x90, 0xE2), "B": (0x1E, 0x4E, 0x8C), "n": (0x9A, 0x64, 0x30),
    "N": (0x5A, 0x38, 0x18), "c": (0x45, 0xE0, 0xF0), "p": (0xA0, 0x7C, 0xF0),
}


def sprite(rows, outline=True):
    h, w = len(rows), len(rows[0])
    assert all(len(r) == w for r in rows), rows
    img = Image.new("RGBA", (w + 2, h + 2))
    px = img.load()
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                px[x + 1, y + 1] = PALETTE[ch] + (255,)
    if outline:
        a = img.getchannel("A")
        ring = a.filter(ImageFilter.MaxFilter(3))
        base = Image.new("RGBA", img.size, INK + (255,))
        base.putalpha(ring)
        base.alpha_composite(img)
        img = base
    return img


def big(img, scale):
    return img.resize((img.width * scale, img.height * scale), Image.NEAREST)


DUCK = sprite([
    "................",
    "................",
    ".....yyyy.......",
    "....yyyyyy......",
    "...yykyyyy......",
    ".ooyyyyyyy......",
    ".ooyyyyyy.......",
    "....yyyyy.......",
    "....yyyyyyyy..y.",
    "...yyyyyyyyyyyy.",
    "...yyyyyAAAyyyy.",
    "...yyyyyyAAyyy..",
    "....yyyyyyyyy...",
    ".....yyyyyyy....",
    "................",
    "................",
])

ICONS = {
    "complete": [
        "................",
        "................",
        ".............kk.",
        "............kggk",
        "...........kgggk",
        "..........kgggk.",
        ".kk......kgggk..",
        "kggk....kgggk...",
        "kgggk..kgggk....",
        ".kgggkkgggk.....",
        "..kgggggggk.....",
        "...kgggggk......",
        "....kgggk.......",
        ".....kkk........",
        "................",
        "................",
    ],
    "door": [
        "................",
        "...kkkkkkkkkk...",
        "...kNNNNNNNNk...",
        "...kNnnnnnnNk...",
        "...kNnNNNNnNk...",
        "...kNnNnnNnNk...",
        "...kNnNnnNnNk...",
        "...kNnNNNNnNk...",
        "...kNnnnnnyNk...",
        "...kNnNNNNnNk...",
        "...kNnNnnNnNk...",
        "...kNnNNNNnNk...",
        "...kNnnnnnnNk...",
        "...kNNNNNNNNk...",
        "..kkkkkkkkkkkk..",
        "................",
    ],
    "hint": [
        "................",
        ".a....kkkk....a.",
        "..a..kyyyyk..a..",
        "....kyywyyyk....",
        "...kyywyyyyyk...",
        "a..kywyyyyyyk..a",
        "...kyyyyyyyyk...",
        "...kyyyyyyyyk...",
        "....kyyyyyyk....",
        ".....kyyyyk.....",
        ".....kWWWWk.....",
        ".....kWkkWk.....",
        ".....kWWWWk.....",
        "......kWWk......",
        ".......kk.......",
        "................",
    ],
    "observe": [
        "................",
        "................",
        "................",
        ".....kkkkkk.....",
        "...kkwwwwwwkk...",
        "..kwwwcccccwwk..",
        ".kwwwcckkkccwwk.",
        "kwwwwckkkwkcwwwk",
        "kwwwwckkkkkcwwwk",
        ".kwwwcckkkccwwk.",
        "..kwwwcccccwwk..",
        "...kkwwwwwwkk...",
        ".....kkkkkk.....",
        "................",
        "................",
        "................",
    ],
    "play": [
        "................",
        "................",
        "...kk...........",
        "...kgk..........",
        "...kggk.........",
        "...kgggk........",
        "...kggggk.......",
        "...kgggggk......",
        "...kggggggk.....",
        "...kgggggk......",
        "...kggggk.......",
        "...kgggk........",
        "...kggk.........",
        "...kgk..........",
        "...kk...........",
        "................",
    ],
    "headset": [
        "................",
        "................",
        "................",
        "....kkkkkkkk....",
        "...k........k...",
        ".kkkkkkkkkkkkkk.",
        "kWWWWWWWWWWWWWWk",
        "kWkkkkkkkkkkkkWk",
        "kWkcckkkkkkcckWk",
        "kWkcckkkkkkcckWk",
        "kWkkkkkkkkkkkkWk",
        "kWWWWWWkkWWWWWWk",
        ".kkkkkkk.kkkkkk.",
        "................",
        "................",
        "................",
    ],
    "lang": [
        "................",
        "..kkkkkkkkkkkk..",
        ".kwwwwwwwwwwwwk.",
        "kwwwwwwwwwwwwwwk",
        "kwwwwwwwwwwwwwwk",
        "kwwggwwaawwccwwk",
        "kwwggwwaawwccwwk",
        "kwwwwwwwwwwwwwwk",
        "kwwwwwwwwwwwwwwk",
        ".kwwwwwwwwwwwwk.",
        "..kkkkkwwkkkkk..",
        "......kwwk......",
        ".....kwwk.......",
        "....kwk.........",
        "....kk..........",
        "................",
    ],
    "nova": [
        ".......a........",
        ".......k........",
        "...kkkkkkkkkk...",
        "..kWWWWWWWWWWk..",
        "..kWkkkkkkkkWk..",
        "..kWkgkkkkgkWk..",
        "..kWkgkkkkgkWk..",
        "..kWkkkkkkkkWk..",
        "..kWkkggggkkWk..",
        "..kWWWWWWWWWWk..",
        "...kkkkkkkkkk...",
        ".....kWWWWk.....",
        "...kkWWWWWWkk...",
        "..kWWWWWWWWWWk..",
        "..kWWWWWWWWWWk..",
        "................",
    ],
}


def icon_reset():
    s = Image.new("RGBA", (16, 16))
    d = ImageDraw.Draw(s)
    d.arc((2, 2, 13, 13), start=-40, end=250, fill=AMBER + (255,), width=2)
    d.polygon([(9, 0), (14, 3), (9, 7)], fill=AMBER + (255,))
    return _outline(s)


def icon_rod():
    s = Image.new("RGBA", (16, 16))
    d = ImageDraw.Draw(s)
    d.line((1, 15, 12, 1), fill=PALETTE["n"] + (255,), width=2)
    d.line((12, 1, 13, 1), fill=PALETTE["w"] + (255,))
    d.line((13, 1, 13, 9), fill=PALETTE["w"] + (255,))
    d.rectangle((3, 10, 5, 12), fill=PALETTE["W"] + (255,))
    d.rectangle((12, 9, 14, 10), fill=RED + (255,))
    d.rectangle((12, 11, 14, 12), fill=PALETTE["w"] + (255,))
    d.point([(13, 13), (14, 14), (12, 14)], fill=PALETTE["W"] + (255,))
    return _outline(s)


def _outline(s):
    img = Image.new("RGBA", (18, 18))
    img.paste(s, (1, 1))
    ring = img.getchannel("A").filter(ImageFilter.MaxFilter(3))
    base = Image.new("RGBA", img.size, INK + (255,))
    base.putalpha(ring)
    base.alpha_composite(img)
    return base


def make_icon(glyph18):
    """72 x 72: a console bevel (ink, gold, chamfered corners), scanline face, 18-px sprite at 3x."""
    out = Image.new("RGBA", (72, 72))
    d = ImageDraw.Draw(out)
    gold, gold_hi, gold_lo = (0xC8, 0x96, 0x32), (0xFF, 0xE0, 0x7A), (0x6E, 0x4E, 0x14)
    d.rectangle((0, 0, 71, 71), fill=INK + (255,))
    d.rectangle((3, 3, 68, 68), fill=gold + (255,))
    d.line((3, 3, 68, 3), fill=gold_hi + (255,), width=2)
    d.line((3, 3, 3, 68), fill=gold_hi + (255,), width=2)
    d.line((3, 68, 68, 68), fill=gold_lo + (255,), width=2)
    d.line((68, 3, 68, 68), fill=gold_lo + (255,), width=2)
    d.rectangle((6, 6, 65, 65), fill=INK + (255,))
    face = Image.new("RGBA", (56, 56), FACE + (255,))
    out.paste(scanlines(face, every=3, factor=0.7), (8, 8))
    for cx, cy in ((0, 0), (71, 0), (0, 71), (71, 71)):   # chamfered corners
        for i in range(4):
            for j in range(4 - i):
                out.putpixel((abs(cx - i), abs(cy - j)), (0, 0, 0, 0))
    g = big(glyph18, 3)
    over(out, g, (72 - g.width) // 2, (72 - g.height) // 2)
    return out


# ---------------------------------------------------------------- panels

def terminal(w, h, code, lamp="green", right=None):
    """The in-game console: framed square 9-sliced, dark face with scanlines, CRT header."""
    out = Image.new("RGBA", (w, h))
    face = Image.new("RGBA", (w - 12, h - 12), FACE + (245,))
    out.paste(scanlines(face, every=3, factor=0.78), (6, 6))
    over(out, framed(w, h), 0, 0)
    hdr_h = 40
    over(out, nine(CRT, 10, w - 40, hdr_h), 20, 18)
    btext(out, 34, 18 + (hdr_h - 16) // 2, code, 2, GREEN)
    lamp_img = LAMP[lamp].resize((24, 24), Image.LANCZOS)
    over(out, lamp_img, w - 20 - 32, 18 + (hdr_h - 24) // 2)
    if right:
        rw = btext_width(right, 2)
        btext(out, w - 20 - 42 - rw, 18 + (hdr_h - 16) // 2, right, 2, AMBER)
    return out


def button(w, h, label, kind="latin"):
    out = nine(BAR_BLUE, 10, w, h)
    if kind == "latin":
        tw = btext_width(label, 2)
        btext(out, (w - tw) // 2, (h - 16) // 2, label, 2, (0xF2, 0xF2, 0xE6))
    elif kind == "ko":
        tw = ktext_width(label, 20)
        ktext(out, (w - tw) // 2, (h - 24) // 2, label, 20, (0xF2, 0xF2, 0xE6))
    else:
        tw = utext_width(label, 1)
        utext(out, (w - tw) // 2, (h - 18) // 2, label, 1, (0xF2, 0xF2, 0xE6))
    return out


def monitor(shot, w, h, caption, angle, box=None):
    img = Image.open(os.path.join(SHOTS, shot)).convert("RGBA")
    if box:
        img = img.crop(box)
    scale = max(w / img.width, h / img.height)
    img = img.resize((round(img.width * scale), round(img.height * scale)), Image.LANCZOS)
    img = img.crop(((img.width - w) // 2, (img.height - h) // 2, (img.width - w) // 2 + w, (img.height - h) // 2 + h))
    img = scanlines(img, every=3, factor=0.9)
    pad, hdr = 17, 30
    m = Image.new("RGBA", (w + pad * 2, h + pad * 2 + hdr + 4))
    ImageDraw.Draw(m).rectangle((4, 4, m.width - 5, m.height - 5), fill=FACE + (255,))
    over(m, nine(CRT, 10, w, hdr), pad, pad)
    btext(m, pad + 10, pad + (hdr - 16) // 2, caption, 2, GREEN)
    m.paste(img, (pad, pad + hdr + 4))
    over(m, framed(m.width, m.height), 0, 0)
    return m.rotate(angle, resample=Image.BICUBIC, expand=True)


def wobble(text, sizes, color):
    """'wuuuut': every letter a size bigger, like a prop you hold against a farther wall."""
    parts = []
    for ch, s in zip(text, sizes):
        g, w = _glyph(ch)
        cell = Image.new("RGBA", (8 * s + s, 8 * s + s))
        btext(cell, 0, 0, ch, s, color)
        parts.append((cell, (w + 1) * s, s))
    width = sum(p[1] for p in parts) + 8
    height = max(p[0].height for p in parts) + 8
    out = Image.new("RGBA", (width, height))
    x = 0
    for i, (cell, adv, s) in enumerate(parts):
        rot = cell.rotate((-1) ** i * 4, resample=Image.NEAREST, expand=False)
        over(out, rot, x, height - 8 - 8 * s)
        x += adv
    return out


# ---------------------------------------------------------------- hero

def perspective(src, size, src_quad):
    w, h = size
    dst = [(0, 0), (w, 0), (w, h), (0, h)]
    a, b = [], []
    for (x, y), (X, Y) in zip(dst, src_quad):
        a.append([x, y, 1, 0, 0, 0, -X * x, -X * y])
        a.append([0, 0, 0, x, y, 1, -Y * x, -Y * y])
        b += [X, Y]
    coeffs = np.linalg.solve(np.array(a, float), np.array(b, float))
    return src.transform(size, Image.PERSPECTIVE, tuple(coeffs), Image.BILINEAR)


def hero():
    W, H, FLOOR = 1280, 760, 590
    canvas = Image.new("RGBA", (W, H), (0, 0, 0, 255))
    wall = shade(tile(block("Bricks"), W, FLOOR, 4), 0.42)
    canvas.paste(shade(wall, vgrad(W, FLOOR, 0.55, 1.0)), (0, 0))
    flat = tile(block("Tiles"), 4800, 900, 6)
    floor = perspective(flat, (W, H - FLOOR), [(0, 0), (4800, 0), (3300, 900), (1500, 900)])
    canvas.paste(shade(floor, vgrad(W, H - FLOOR, 0.30, 0.80)), (0, FLOOR))
    ImageDraw.Draw(canvas).rectangle((0, FLOOR - 3, W, FLOOR + 1), fill=(6, 6, 6, 255))

    # three monitors on the right, hung crooked
    for shot, (x, y), cap, ang, box in [
        ("36-hub-party.png", (760, 14), "HUB PARTY", 3, (560, 400, 1860, 1063)),
        ("41-duck-reveal.png", (846, 196), "DUCKS THAT LIE", -4, None),
        ("10-hall-explosion.png", (744, 380), "TANK. POND. BOOM.", 2, None),
    ]:
        m = monitor(shot, 380, 194, cap, ang, box)
        sh, (ox, oy) = shadow(m)
        over(canvas, sh, x + ox, y + oy)
        over(canvas, m, x, y)

    # the terminal
    px, py, pw, ph = 36, 34, 690, 580
    t = terminal(pw, ph, "TERMINAL WUT-01", lamp="red", right="v1.0.0")
    sh, (ox, oy) = shadow(t, radius=14, offset=(10, 14), strength=200)
    over(canvas, sh, px + ox, py + oy)
    over(canvas, t, px, py)
    x0 = px + 40
    btext(canvas, x0, py + 76, "VAMR  /  FINAL PROJECT  /  UNITY 6 + OPENXR", 2, GREEN)
    btext(canvas, x0, py + 108, "ESCAPE THE", 6, AMBER)
    btext(canvas, x0, py + 164, "DISTORTED SPACE", 6, AMBER)
    wob = wobble("wuuuuuuuuut~?!", [4, 3, 3, 4, 4, 5, 5, 6, 6, 7, 7, 8, 8, 8], GREEN)
    over(canvas, wob, x0 - 4, py + 222)
    y = py + 222 + wob.height + 4
    btext(canvas, x0, y, "A VR lab for depth perception", 3, BODY)
    btext(canvas, x0, y + 30, "that fools you. On purpose.", 3, BODY)
    ktext(canvas, x0, y + 66, "왜곡된 공간 탈출 · 깊이 지각을 배우는 VR 실험실", 24, BODY)
    utext(canvas, x0, y + 100, "逃离扭曲空间 · 会骗你眼睛的 VR 实验室", 2, BODY)
    bx, by = x0, py + ph - 78
    for label, kind, w in [("EN", "latin", 66), ("한국어", "ko", 96), ("中文", "zh", 74),
                           ("DESKTOP", "latin", 132), ("META QUEST 3", "latin", 196)]:
        over(canvas, button(w, 44, label, kind), bx, by)
        bx += w + 10

    # the annex crate gets heavier the bigger it looks (m0 * r^3)
    for size, x, kg in [(36, 70, "10 KG"), (54, 150, "34 KG"), (76, 252, "60 KG")]:
        c = shade(block("Crate").resize((size, size), Image.NEAREST), 0.95)
        cy = H - 42 - size
        ImageDraw.Draw(canvas).rectangle((x + 4, cy + size - 4, x + size + 6, cy + size + 3), fill=(0, 0, 0, 200))
        over(canvas, c, x, cy)
        btext(canvas, x + (size - btext_width(kg, 2)) // 2, cy - 22, kg, 2, AMBER)
    btext(canvas, 344, H - 86, "<- SAME CRATE.", 2, GREEN)
    btext(canvas, 344, H - 64, "   LOOK AT IT HARDER", 2, GREEN)

    # five ducks, far to near: which one is the biggest?
    for scale, x, y in [(2, 724, 636), (3, 800, 630), (4, 896, 622), (6, 1010, 600), (8, 1130, 576)]:
        d = big(DUCK, scale)
        ImageDraw.Draw(canvas).ellipse((x + 3 * scale, y + d.height - 3 * scale, x + d.width - 2 * scale,
                                        y + d.height), fill=(0, 0, 0, 210))
        over(canvas, d, x, y)

    # footer band
    d = ImageDraw.Draw(canvas)
    d.rectangle((0, H - 34, W, H), fill=(6, 8, 6, 255))
    d.line((0, H - 34, W, H - 34), fill=AMBER + (255,), width=2)
    foot = "4 PERCEPTION LABS  +  1 ABSURD ANNEX  /  FISHING RODS  /  TANKS IN PONDS  /  DUCKS THAT LIE"
    btext(canvas, (W - btext_width(foot, 2)) // 2, H - 25, foot, 2, AMBER)
    return canvas.convert("RGB")


# ---------------------------------------------------------------- lab cards

def lab_art(kind, w, h, bg):
    """Each lab's idea as a tiny pixel diagram (drawn at 1/4 size, then 4x)."""
    sw, sh = w // 4, h // 4
    s = Image.new("RGBA", (sw, sh))
    d = ImageDraw.Draw(s)
    C = lambda name: PALETTE[name] + (255,)
    if kind == 1:  # binocular disparity
        eyes = [(sw // 2 - 8, sh - 6), (sw // 2 + 8, sh - 6)]
        shapes = [(10, 30), (sw // 2, 16), (sw - 10, 6)]
        for ex, ey in eyes:
            for sx, sy in shapes:
                d.line((ex, ey, sx, sy), fill=(0x2E, 0x70, 0x78, 255))
        d.rectangle((6, 27, 14, 34), outline=C("b"))
        d.ellipse((sw // 2 - 5, 11, sw // 2 + 5, 21), outline=C("p"))
        d.polygon([(sw - 10, 1), (sw - 16, 11), (sw - 4, 11)], outline=C("c"))
        for ex, ey in eyes:
            d.ellipse((ex - 4, ey - 2, ex + 4, ey + 2), fill=C("w"))
            d.rectangle((ex - 1, ey - 1, ex, ey), fill=C("c"))
    elif kind == 2:  # motion parallax
        def tree(cx, base, size, col):
            d.polygon([(cx, base - size * 2), (cx - size, base), (cx + size, base)], fill=col)
            d.rectangle((cx, base, cx + max(0, size // 4), base + max(1, size // 3)), fill=C("n"))
        for cx in (8, 18, 28):
            tree(cx, 12, 3, (0x3F, 0x8F, 0x55, 255))
        for cx in (10, 26):
            tree(cx, 26, 5, (0x55, 0xC0, 0x6A, 255))
        tree(17, sh - 8, 8, C("g"))
        for y0, ln in ((9, 4), (21, 8), (sh - 14, 14)):
            d.line((sw - 18, y0, sw - 18 + ln, y0), fill=C("g"))
            d.point([(sw - 19 + ln, y0 - 1), (sw - 19 + ln, y0 + 1)], fill=C("g"))
        d.line((sw // 2 - 6, sh - 2, sw // 2 + 6, sh - 2), fill=C("w"))
    elif kind == 3:  # Ponzo
        d.line((6, sh - 2, sw // 2 - 4, 2), fill=C("W"))
        d.line((sw - 7, sh - 2, sw // 2 + 3, 2), fill=C("W"))
        d.rectangle((sw // 2 - 6, 9, sw // 2 + 5, 11), fill=C("p"))
        d.rectangle((sw // 2 - 6, 27, sw // 2 + 5, 29), fill=C("p"))
        d.line((sw // 2 - 14, sh - 6, sw // 2 + 13, sh - 6), fill=C("w"))
        for sx in (sw // 2 - 14, sw // 2 + 13):
            dx = -2 if sx < sw // 2 else 2
            d.line((sx, sh - 6, sx + dx, sh - 9), fill=C("w"))
            d.line((sx, sh - 6, sx + dx, sh - 3), fill=C("w"))
    elif kind == 4:  # reflection
        d.ellipse((5, 5, 11, 11), fill=C("a"))
        for ang in range(0, 360, 45):
            r = math.radians(ang)
            d.point((8 + round(math.cos(r) * 6), 8 + round(math.sin(r) * 6)), fill=C("a"))
        mx, my = sw // 2 + 4, sh - 10
        d.line((8, 8, mx, my), fill=C("a"))
        d.line((mx - 7, my + 3, mx + 7, my - 3), fill=C("w"), width=2)
        d.line((mx, my, sw - 8, 9), fill=C("g"))
        d.ellipse((sw - 12, 5, sw - 4, 13), outline=C("g"))
        d.text((4, sh - 10), "", fill=C("W"))
    elif kind == 5:  # annex: a rod has caught a duck. wut.
        d.line((3, sh - 3, sw - 14, 4), fill=C("n"), width=2)
        d.line((sw - 14, 4, sw - 12, 4), fill=C("w"))
        d.line((sw - 12, 4, sw - 12, 20), fill=C("w"))
        d.rectangle((6, sh - 10, 9, sh - 7), fill=C("W"))
        duck = DUCK.transpose(Image.ROTATE_180).crop((0, 2, 18, 16))
        s.alpha_composite(duck, (sw - 20, 20))
        d.text((6, 4), "?!", fill=C("r"))
    s = big(s, 4)
    out = shade(tile(block(bg), w, h, 2), 0.30)
    out = scanlines(out, every=4, factor=0.85)
    over(out, s, 0, 0)
    return out


def chapters():
    W, H = 1280, 520
    canvas = shade(tile(block("Bricks"), W, H, 3), 0.28)
    cards = [
        ("LAB 01", ("STEREO", "ROOM"), "시차의 방", 1, "Prismarine", "Binocular disparity", "양안 시차", "green", GREEN),
        ("LAB 02", ("PARALLAX", "FOREST"), "패럴랙스 숲", 2, "Dirt", "Motion parallax", "운동 시차", "green", GREEN),
        ("LAB 03", ("ILLUSION", "CORRIDOR"), "착시의 회랑", 3, "Obsidian", "Ponzo & Müller-Lyer", "폰조 · 뮐러-라이어 착시", "green", GREEN),
        ("LAB 04", ("LIGHT", "MAZE"), "빛의 미로", 4, "Gold", "Reflection & materials", "반사와 재질", "green", GREEN),
        ("ANNEX ??", ("ABSURD", "ANNEX"), "황당 별관", 5, "Bricks", "Forced perspective", "강제 원근법 + 오리", "red", RED),
    ]
    cw, gap = 236, 12
    x = (W - (cw * 5 + gap * 4)) // 2
    for code, title, ko, kind, bg, cue, cue_ko, lamp, accent in cards:
        card = terminal(cw, H - 28, code, lamp=lamp)
        btext(card, 26, 72, title[0], 3, AMBER)
        btext(card, 26, 100, title[1], 3, AMBER)
        ktext(card, 26, 132, ko, 18, BODY)
        art = lab_art(kind, cw - 52, 192, bg)
        card.paste(art, (26, 164))
        ImageDraw.Draw(card).rectangle((25, 163, 26 + art.width, 164 + art.height), outline=accent + (255,))
        utext(card, 26, 370, cue, 1, accent)
        ktext(card, 26, 394, cue_ko, 15, BODY)
        note = "UNLOCKS AFTER LAB 04" if kind == 5 else "UNLOCKS IN ORDER"
        btext(card, 26, 432, note, 1, (0x9A, 0x9A, 0x80), drop=False)
        s, (ox, oy) = shadow(card, radius=8, offset=(6, 8))
        over(canvas, s, x + ox, 12 + oy)
        over(canvas, card, x, 12)
        x += cw + gap
    return canvas.convert("RGB")


# ---------------------------------------------------------------- main

def main():
    os.makedirs(os.path.join(OUT, "icons"), exist_ok=True)
    hero().save(os.path.join(OUT, "hero.png"), optimize=True)
    chapters().save(os.path.join(OUT, "chapters.png"), optimize=True)
    glyphs = {name: sprite(rows, outline=False) for name, rows in ICONS.items()}
    glyphs["reset"] = icon_reset()
    glyphs["rod"] = icon_rod()
    glyphs["duck"] = DUCK
    for name, g in glyphs.items():
        if g.size != (18, 18):
            pad = Image.new("RGBA", (18, 18))
            pad.paste(g, ((18 - g.width) // 2, (18 - g.height) // 2))
            g = pad
        make_icon(g).save(os.path.join(OUT, "icons", name + ".png"), optimize=True)
    print("wrote hero.png, chapters.png and", len(glyphs), "icons to", OUT)


if __name__ == "__main__":
    main()
