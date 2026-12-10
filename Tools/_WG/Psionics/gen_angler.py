#!/usr/bin/env python3
"""Draws the Angler, the thing Summon calls up out of the Undertow: a shell of black carbon with hex seams and one eye.

    python Tools/_WG/Psionics/gen_angler.py            write Resources/Textures/_WG/Psionics/Echo/angler.rsi
    python Tools/_WG/Psionics/gen_angler.py --sheet p  also write a contact sheet to the path p

The eye is its own white state, so the server can tint it the psion's colour. Drawn large and scaled down. Needs Pillow.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter

REPO = Path(__file__).resolve().parents[3]
OUT = REPO / "Resources/Textures/_WG/Psionics/Echo/angler.rsi"
SIZE = 32
SCALE = 8
BIG = SIZE * SCALE

CARBON = (10, 11, 14)
SHELL = (24, 27, 33)
SEAM = (70, 110, 150)
WHITE = (255, 255, 255)


def pt(x, y):
    return (x * SCALE, y * SCALE)


def hex_points(cx, cy, r):
    return [(cx + r * math.cos(math.radians(30 + 60 * i)), cy + r * math.sin(math.radians(30 + 60 * i)))
            for i in range(6)]


def shell_outline():
    """A hunched, tapering body: broad head, a hooked lure above, a tail that thins into the dark."""
    points = []
    for i in range(48):
        t = i / 48 * math.tau
        rx = 11 - 3 * max(0.0, math.sin(t))
        ry = 10 + 2 * max(0.0, math.sin(t))
        points.append(pt(16 + rx * math.cos(t), 17 + ry * math.sin(t)))
    return points


def body():
    image = Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    outline = shell_outline()
    draw.polygon(outline, fill=CARBON + (255,))

    # The lure: a thin stalk curling over the head.
    stalk = [pt(16 + 6 * math.sin(a), 7 - 4 * math.cos(a)) for a in [i * 0.1 for i in range(0, 24)]]
    draw.line(stalk, fill=SHELL + (255,), width=int(1.2 * SCALE))

    # Hex seams across the shell, clipped to it.
    seams = Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))
    sd = ImageDraw.Draw(seams)
    r = 3.2
    w = math.sqrt(3) * r
    for row in range(-1, 8):
        for col in range(-1, 8):
            cx = col * w + (w / 2 if row % 2 else 0)
            cy = row * 1.5 * r
            sd.polygon([pt(x, y) for x, y in hex_points(cx, cy, r)], outline=SEAM + (150,), width=int(0.35 * SCALE))
    mask = Image.new("L", (BIG, BIG), 0)
    ImageDraw.Draw(mask).polygon(outline, fill=255)
    clipped = Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))
    clipped.paste(seams, (0, 0), mask)
    image.alpha_composite(clipped.filter(ImageFilter.GaussianBlur(SCALE * 0.15)))

    # A rim of slightly lighter carbon.
    draw = ImageDraw.Draw(image)
    draw.line(outline + [outline[0]], fill=SHELL + (255,), width=int(0.8 * SCALE))
    return image.resize((SIZE, SIZE), Image.LANCZOS)


def eye():
    image = Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))
    halo = Image.new("RGBA", (BIG, BIG), (0, 0, 0, 0))
    ImageDraw.Draw(halo).ellipse([pt(11.5, 12.5), pt(20.5, 21.5)], fill=WHITE + (120,))
    image.alpha_composite(halo.filter(ImageFilter.GaussianBlur(SCALE * 1.2)))
    draw = ImageDraw.Draw(image)
    draw.ellipse([pt(13.5, 14.5), pt(18.5, 19.5)], fill=WHITE + (255,))
    draw.ellipse([pt(15.4, 15.2), pt(16.6, 18.8)], fill=(150, 150, 150, 255))
    return image.resize((SIZE, SIZE), Image.LANCZOS)


def main():
    parser = argparse.ArgumentParser()
    parser.add_argument("--sheet", type=Path)
    args = parser.parse_args()

    OUT.mkdir(parents=True, exist_ok=True)
    states = {"body": body(), "eye": eye()}
    for name, image in states.items():
        image.save(OUT / f"{name}.png")

    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": "Made for Wolfgate by Tools/_WG/Psionics/gen_angler.py",
        "size": {"x": SIZE, "y": SIZE},
        "states": [{"name": name} for name in states],
    }
    (OUT / "meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")

    if args.sheet:
        sheet = Image.new("RGBA", (SIZE * 8, SIZE * 4), (24, 28, 36, 255))
        both = states["body"].copy()
        tinted = Image.new("RGBA", (SIZE, SIZE), (111, 182, 255, 255))
        tinted.putalpha(states["eye"].getchannel("A"))
        both.alpha_composite(tinted)
        sheet.alpha_composite(both.resize((SIZE * 4, SIZE * 4), Image.NEAREST), (0, 0))
        sheet.alpha_composite(states["body"].resize((SIZE * 4, SIZE * 4), Image.NEAREST), (SIZE * 4, 0))
        sheet.save(args.sheet)


if __name__ == "__main__":
    main()
