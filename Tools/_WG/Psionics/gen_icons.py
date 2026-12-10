#!/usr/bin/env python3
"""Draws the psionics interface art: the hex gauge of Holds, and an icon for every power and discipline.

    python Tools/_WG/Psionics/gen_icons.py            write the RSIs under Resources/Textures/_WG/Psionics
    python Tools/_WG/Psionics/gen_icons.py --sheet p  also write a contact sheet of everything to the path p

Everything is drawn large and scaled down, so the lines stay smooth at 32 pixels. Needs Pillow.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

REPO = Path(__file__).resolve().parents[3]
OUT = REPO / "Resources/Textures/_WG/Psionics/Interface"
SIZE = 32
SCALE = 8
BIG = SIZE * SCALE

BLUE = (111, 182, 255)
DIM = (29, 53, 80)
FAINT = (20, 30, 44)
RED = (255, 77, 94)
GREY = (86, 94, 106)
DARK = (8, 12, 18)
WHITE = (226, 240, 255)

CAPACITIES = (1, 2, 3, 4, 6)


def canvas():
    return Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))


def pt(x, y):
    """A point given in 32-pixel units, on the big canvas."""
    return (x * SCALE, y * SCALE)


def hex_points(cx, cy, r, flat=False):
    start = 0 if flat else -90
    return [(cx + r * math.cos(math.radians(start + 60 * i)), cy + r * math.sin(math.radians(start + 60 * i)))
            for i in range(6)]


def line(draw, a, b, colour, width, alpha=255):
    draw.line([pt(*a), pt(*b)], fill=(*colour, alpha), width=int(width * SCALE))
    radius = width * SCALE / 2
    for x, y in (pt(*a), pt(*b)):
        draw.ellipse([x - radius, y - radius, x + radius, y + radius], fill=(*colour, alpha))


def poly(draw, points, colour, width, alpha=255, closed=True):
    count = len(points)
    for i in range(count if closed else count - 1):
        line(draw, points[i], points[(i + 1) % count], colour, width, alpha)


def dot(draw, x, y, r, colour, alpha=255):
    cx, cy = pt(x, y)
    draw.ellipse([cx - r * SCALE, cy - r * SCALE, cx + r * SCALE, cy + r * SCALE], fill=(*colour, alpha))


def arc(draw, x, y, r, start, end, colour, width, alpha=255):
    steps = max(8, int(abs(end - start) / 6))
    points = [(x + r * math.cos(math.radians(start + (end - start) * i / steps)),
               y + r * math.sin(math.radians(start + (end - start) * i / steps))) for i in range(steps + 1)]
    poly(draw, points, colour, width, alpha, closed=False)


def glow(layer, radius=1.1, strength=0.7):
    """The layer over a blurred copy of itself."""
    blurred = layer.filter(ImageFilter.GaussianBlur(radius * SCALE))
    alpha = blurred.getchannel("A").point(lambda v: int(v * strength))
    blurred.putalpha(alpha)
    return Image.alpha_composite(blurred, layer)


def finish(image):
    return image.resize((SIZE, SIZE), Image.LANCZOS)


def plate(image, colour=DARK, alpha=215):
    """A dark hex behind an icon, so it reads on any hotbar."""
    back = canvas()
    draw = ImageDraw.Draw(back)
    draw.polygon([pt(*p) for p in hex_points(16, 16, 15.2)], fill=(*colour, alpha))
    poly(draw, hex_points(16, 16, 14.6), DIM, 0.9)
    return Image.alpha_composite(back, image)


# The gauge

def edge(points, index, gap=0.16):
    """One edge of the hex, pulled in from its corners so the six read apart."""
    a, b = points[index], points[(index + 1) % 6]
    return ((a[0] + (b[0] - a[0]) * gap, a[1] + (b[1] - a[1]) * gap),
            (b[0] + (a[0] - b[0]) * gap, b[1] + (a[1] - b[1]) * gap))


def gauge(capacity, holds=0, debt=0, shut=False):
    points = hex_points(16, 16, 12.2)
    base = canvas()
    draw = ImageDraw.Draw(base)
    draw.polygon([pt(*p) for p in hex_points(16, 16, 14.8)], fill=(*DARK, 200))
    lit = canvas()
    lit_draw = ImageDraw.Draw(lit)
    for i in range(6):
        a, b = edge(points, i)
        if shut:
            line(draw, a, b, GREY if i < capacity else FAINT, 2.2)
        elif i >= capacity:
            line(draw, a, b, FAINT, 1.4)
        elif i < debt:
            line(lit_draw, a, b, RED, 2.6)
        elif i < holds:
            line(lit_draw, a, b, BLUE, 2.6)
            line(lit_draw, a, b, WHITE, 0.9, 200)
        else:
            line(draw, a, b, DIM, 2.2)
    if shut:
        line(draw, (12.5, 16), (19.5, 16), GREY, 1.6)
    elif debt:
        dot(lit_draw, 16, 16, 1.7, RED)
    elif holds >= capacity:
        dot(lit_draw, 16, 16, 1.7, BLUE)
        dot(lit_draw, 16, 16, 0.7, WHITE)
    return finish(Image.alpha_composite(base, glow(lit, 1.3, 0.85)))


def gauge_states():
    states = {}
    for capacity in CAPACITIES:
        for holds in range(capacity + 1):
            states[f"c{capacity}h{holds}"] = gauge(capacity, holds)
        states[f"c{capacity}d1"] = gauge(capacity, debt=1)
        states[f"c{capacity}d2"] = gauge(capacity, debt=min(2, capacity) if capacity > 1 else 1)
        states[f"c{capacity}x"] = gauge(capacity, shut=True)
    return states


# Glyphs. Each draws on a lit layer in 32-pixel units; the plate and glow are added after.

def g_be_still(d):
    poly(d, hex_points(16, 16, 9.5), BLUE, 1.6)
    dot(d, 16, 16, 2.4, WHITE)


def g_overdraw(d):
    points = hex_points(16, 15, 9)
    for i in range(6):
        a, b = edge(points, i, 0.12)
        line(d, a, b, RED if i in (2, 3) else BLUE, 1.7)
    d.polygon([pt(16, 17.5), pt(13.6, 22.6), pt(18.4, 22.6)], fill=(*RED, 255))
    dot(d, 16, 23.2, 2.5, RED)


def g_look(d):
    arc(d, 16, 23.5, 12, 232, 308, BLUE, 1.6)
    arc(d, 16, 8.5, 12, 52, 128, BLUE, 1.6)
    poly(d, hex_points(16, 16, 3.6), WHITE, 1.4)
    dot(d, 16, 16, 1.2, WHITE)


def g_sink(d):
    for x in range(5, 27, 1):
        a = (x, 11 + 1.2 * math.sin(x * 0.9))
        b = (x + 1, 11 + 1.2 * math.sin((x + 1) * 0.9))
        line(d, a, b, BLUE, 1.5)
    line(d, (16, 14.5), (16, 24.5), WHITE, 1.6)
    line(d, (16, 24.5), (12.4, 20.6), WHITE, 1.6)
    line(d, (16, 24.5), (19.6, 20.6), WHITE, 1.6)


# Disciplines

def g_hush(d):
    arc(d, 12, 16, 3, 60, 300, BLUE, 1.6)
    arc(d, 12, 16, 7, -40, 40, DIM, 1.6)
    arc(d, 12, 16, 10.5, -40, 40, DIM, 1.6)
    line(d, (8, 24), (25, 8), WHITE, 1.7)


def g_null(d):
    arc(d, 16, 17, 8, -60, 240, BLUE, 1.7)
    line(d, (16, 6.5), (16, 15), BLUE, 1.7)
    line(d, (8.5, 25), (23.5, 9.5), WHITE, 1.5)


def g_stasis(d):
    line(d, (21, 7), (21, 25), BLUE, 1.7)
    for y in (11, 16, 21):
        line(d, (8, y), (15.5, y), WHITE, 1.7)
        dot(d, 16.6, y, 1.3, WHITE)


def g_kinesis(d):
    line(d, (16, 25), (16, 9), BLUE, 1.7)
    line(d, (16, 9), (11.5, 13.5), BLUE, 1.7)
    line(d, (16, 9), (20.5, 13.5), BLUE, 1.7)
    arc(d, 16, 25, 8, 200, 340, WHITE, 1.5)


def g_fold(d):
    poly(d, [(8, 9), (17, 9), (17, 18), (8, 18)], BLUE, 1.6)
    poly(d, [(15, 14), (24, 14), (24, 23), (15, 23)], WHITE, 1.6)


def g_echo(d):
    dot(d, 16, 16, 2, WHITE)
    arc(d, 16, 16, 5.5, 0, 359, BLUE, 1.4)
    arc(d, 16, 16, 9.5, 200, 340, BLUE, 1.3, 190)
    arc(d, 16, 16, 9.5, 20, 160, BLUE, 1.3, 190)


POWERS = {
    "be_still": g_be_still,
    "overdraw": g_overdraw,
    "look": g_look,
    "sink": g_sink,
}

DISCIPLINES = {
    "hush": g_hush,
    "null": g_null,
    "stasis": g_stasis,
    "kinesis": g_kinesis,
    "fold": g_fold,
    "echo": g_echo,
}


def icon(glyph, on=False):
    lit = canvas()
    glyph(ImageDraw.Draw(lit))
    image = plate(glow(lit, 1.0, 0.6))
    if on:
        ring = canvas()
        poly(ImageDraw.Draw(ring), hex_points(16, 16, 14.6), BLUE, 1.5)
        image = Image.alpha_composite(image, glow(ring, 1.0, 0.8))
    return finish(image)


def write_rsi(name, states):
    folder = OUT / f"{name}.rsi"
    folder.mkdir(parents=True, exist_ok=True)
    for stale in folder.glob("*.png"):
        if stale.stem not in states:
            stale.unlink()
    for state, image in states.items():
        image.save(folder / f"{state}.png")
    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": "Made for Wolfgate by Tools/_WG/Psionics/gen_icons.py",
        "size": {"x": SIZE, "y": SIZE},
        "states": [{"name": state} for state in states],
    }
    (folder / "meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")


def sheet(groups, path):
    cell = SIZE * 3 + 8
    width = max(len(states) for states in groups.values())
    image = Image.new("RGBA", (width * cell + 8, len(groups) * cell + 8), (40, 44, 52, 255))
    for row, states in enumerate(groups.values()):
        for column, state in enumerate(states.values()):
            big = state.resize((SIZE * 3, SIZE * 3), Image.NEAREST)
            image.alpha_composite(big, (8 + column * cell, 8 + row * cell))
    image.save(path)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sheet", help="also write a contact sheet here")
    args = parser.parse_args()

    holds = gauge_states()
    powers = {}
    for name, glyph in POWERS.items():
        powers[name] = icon(glyph)
        powers[f"{name}_on"] = icon(glyph, on=True)
    disciplines = {name: icon(glyph) for name, glyph in DISCIPLINES.items()}

    write_rsi("holds", holds)
    write_rsi("powers", powers)
    write_rsi("disciplines", disciplines)
    if args.sheet:
        rows = {f"c{c}": {k: v for k, v in holds.items() if k.startswith(f"c{c}")} for c in CAPACITIES}
        rows["powers"] = powers
        rows["disciplines"] = disciplines
        sheet(rows, args.sheet)


if __name__ == "__main__":
    main()
