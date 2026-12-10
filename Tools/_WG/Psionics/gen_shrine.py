#!/usr/bin/env python3
"""Draws the shrines: a dark plinth, the relic that turns above one kind and the phantom that stands on the other.

    python Tools/_WG/Psionics/gen_shrine.py            write Resources/Textures/_WG/Psionics/Structures/shrine.rsi
    python Tools/_WG/Psionics/gen_shrine.py --sheet p  also write every frame, enlarged, to the path p

Everything is drawn large and scaled down, so the lines stay smooth. Needs Pillow.
"""
from __future__ import annotations

import argparse
import json
import math
from pathlib import Path

from PIL import Image, ImageChops, ImageDraw, ImageFilter

REPO = Path(__file__).resolve().parents[3]
OUT = REPO / "Resources/Textures/_WG/Psionics/Structures/shrine.rsi"
WIDTH = 32
HEIGHT = 48
SCALE = 8

BLUE = (111, 182, 255)
DIM = (29, 53, 80)
WHITE = (226, 240, 255)
STONE_TOP = (17, 22, 31)
STONE_LEFT = (7, 9, 14)
STONE_FRONT = (10, 13, 20)
STONE_RIGHT = (13, 17, 25)
VOID = (3, 5, 9)

# The plinth's top face: a hexagon seen from above and a little in front.
TOP = (16, 34.5)
TOP_RX = 11.5
TOP_RY = 5.2
DROP = 9.5

RELIC = (16, 15.5)
RELIC_R = 8.2
RELIC_FRAMES = 6
PHANTOM_FRAMES = 6


def canvas():
    return Image.new("RGBA", (WIDTH * SCALE, HEIGHT * SCALE), (0, 0, 0, 0))


def big(points):
    return [(x * SCALE, y * SCALE) for x, y in points]


def top_corners(scale=1.0):
    return [(TOP[0] + TOP_RX * scale * math.cos(math.radians(60 * k)), TOP[1] + TOP_RY * scale * math.sin(math.radians(60 * k)))
            for k in range(6)]


def glow(layer, radius, strength):
    """The layer over a blurred copy of itself."""
    halo = layer.filter(ImageFilter.GaussianBlur(radius * SCALE))
    halo.putalpha(halo.getchannel("A").point(lambda a: int(a * strength)))
    return Image.alpha_composite(halo, layer)


def finish(image):
    return image.resize((WIDTH, HEIGHT), Image.LANCZOS)


def plinth():
    image = canvas()
    draw = ImageDraw.Draw(image)
    corners = top_corners()
    # The three faces that show: right, front and left, between corners 0-1, 1-2 and 2-3.
    for (a, b), colour in (((0, 1), STONE_RIGHT), ((1, 2), STONE_FRONT), ((2, 3), STONE_LEFT)):
        face = [corners[a], corners[b], (corners[b][0], corners[b][1] + DROP), (corners[a][0], corners[a][1] + DROP)]
        draw.polygon(big(face), fill=colour + (255,))

    draw.polygon(big(corners), fill=STONE_TOP + (255,))
    for k in (0, 1, 2, 3):
        x, y = corners[k]
        draw.line(big([(x, y), (x, y + DROP)]), fill=DIM + (150,), width=round(0.5 * SCALE))

    draw.line(big(corners + corners[:1]), fill=DIM + (255,), width=round(0.6 * SCALE))
    return finish(image)


def plinth_seams():
    layer = canvas()
    draw = ImageDraw.Draw(layer)
    inner = top_corners(0.55)
    draw.line(big(inner + inner[:1]), fill=BLUE + (200,), width=round(0.55 * SCALE))
    outer = top_corners()
    for k in range(6):
        draw.line(big([inner[k], ((inner[k][0] + outer[k][0]) / 2, (inner[k][1] + outer[k][1]) / 2)]),
                  fill=BLUE + (120,), width=round(0.45 * SCALE))

    return finish(glow(layer, 1.0, 0.8))


def relic(frame):
    """A ring of six edges with one of them lit, which goes round."""
    layer = canvas()
    draw = ImageDraw.Draw(layer)
    bob = 0.7 * math.sin(math.tau * frame / RELIC_FRAMES)
    cx, cy = RELIC[0], RELIC[1] + bob
    corners = [(cx + RELIC_R * math.cos(math.radians(60 * k - 90)), cy + RELIC_R * math.sin(math.radians(60 * k - 90)))
               for k in range(6)]
    draw.polygon(big(corners), fill=VOID + (215,))
    for k in range(6):
        a, b = corners[k], corners[(k + 1) % 6]
        # Leave the corners open, as the gauge of Holds does.
        a2 = (a[0] + (b[0] - a[0]) * 0.14, a[1] + (b[1] - a[1]) * 0.14)
        b2 = (b[0] + (a[0] - b[0]) * 0.14, b[1] + (a[1] - b[1]) * 0.14)
        behind = (frame - k) % RELIC_FRAMES
        alpha = (255, 150, 90, 60, 60, 60)[behind]
        colour = WHITE if behind == 0 else BLUE
        draw.line(big([a2, b2]), fill=colour + (alpha,), width=round(1.15 * SCALE))

    r = 1.5
    draw.ellipse(big([(cx - r, cy - r), (cx + r, cy + r)]), fill=BLUE + (220,))
    return finish(glow(layer, 1.3, 0.85))


def phantom(frame):
    """A hooded shape that is not quite there: it thins towards the ground and breaks up for a frame now and then."""
    shape = Image.new("L", (WIDTH * SCALE, HEIGHT * SCALE), 0)
    draw = ImageDraw.Draw(shape)
    sway = 0.35 * math.sin(math.tau * frame / PHANTOM_FRAMES)
    cx = 16 + sway
    draw.ellipse(big([(cx - 5.6, 3.5), (cx + 5.6, 16.5)]), fill=255)
    draw.polygon(big([(cx - 4.6, 12), (cx + 4.6, 12), (cx + 7.4, 19), (cx + 5.2, 36), (cx - 5.2, 36), (cx - 7.4, 19)]), fill=255)
    shape = shape.filter(ImageFilter.GaussianBlur(0.5 * SCALE))

    # Thinner towards the ground.
    fade = Image.new("L", shape.size, 0)
    fade_draw = ImageDraw.Draw(fade)
    for y in range(shape.size[1]):
        t = y / SCALE
        level = 1.0 if t < 17 else max(0.0, 1.0 - (t - 17) / 19.0)
        fade_draw.line([(0, y), (shape.size[0], y)], fill=int(255 * level))

    flicker = (0.62, 0.5, 0.58, 0.36, 0.6, 0.52)[frame]
    alpha = ImageChops.multiply(shape, fade).point(lambda a: int(a * flicker))
    body = Image.new("RGBA", shape.size, DIM + (0,))
    body.putalpha(alpha)

    face = canvas()
    face_draw = ImageDraw.Draw(face)
    face_draw.ellipse(big([(cx - 3.5, 6.4), (cx + 3.5, 15)]), fill=VOID + (235,))
    face = face.filter(ImageFilter.GaussianBlur(0.4 * SCALE))

    eyes = canvas()
    eyes_draw = ImageDraw.Draw(eyes)
    for side in (-1, 1):
        ex = cx + side * 1.65
        eyes_draw.ellipse(big([(ex - 0.75, 10.1), (ex + 0.75, 11.2)]), fill=WHITE + (255,))

    rim = canvas()
    rim_draw = ImageDraw.Draw(rim)
    rim_draw.arc(big([(cx - 5.6, 3.5), (cx + 5.6, 16.5)]), 200, 340, fill=BLUE + (int(170 * flicker / 0.62),), width=round(0.5 * SCALE))

    image = Image.alpha_composite(body, face)
    image = Image.alpha_composite(image, glow(rim, 0.8, 0.7))
    image = Image.alpha_composite(image, glow(eyes, 0.9, 0.9))

    if frame == 3:
        # One frame in six a band of it slips sideways.
        band = image.crop((0, 18 * SCALE, image.size[0], 22 * SCALE))
        image.paste((0, 0, 0, 0), (0, 18 * SCALE, image.size[0], 22 * SCALE))
        image.alpha_composite(band, (2 * SCALE, 18 * SCALE))

    return finish(image)


def strip(frames):
    sheet = Image.new("RGBA", (WIDTH * len(frames), HEIGHT), (0, 0, 0, 0))
    for index, frame in enumerate(frames):
        sheet.paste(frame, (WIDTH * index, 0))

    return sheet


def main():
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("--sheet", help="also write every frame, enlarged, to this path")
    args = parser.parse_args()

    states = [
        ("plinth", [plinth()], None),
        ("plinth_seams", [plinth_seams()], None),
        ("relic", [relic(f) for f in range(RELIC_FRAMES)], 0.3),
        ("phantom", [phantom(f) for f in range(PHANTOM_FRAMES)], 0.35),
    ]

    OUT.mkdir(parents=True, exist_ok=True)
    meta_states = []
    for name, frames, delay in states:
        strip(frames).save(OUT / f"{name}.png")
        state = {"name": name}
        if delay is not None:
            state["delays"] = [[delay] * len(frames)]

        meta_states.append(state)

    meta = {
        "version": 1,
        "license": "CC-BY-SA-3.0",
        "copyright": "Made for Wolfgate by Tools/_WG/Psionics/gen_shrine.py",
        "size": {"x": WIDTH, "y": HEIGHT},
        "states": meta_states,
    }
    (OUT / "meta.json").write_text(json.dumps(meta, indent=2) + "\n", encoding="utf-8", newline="\n")

    if args.sheet:
        zoom = 6
        columns = max(len(frames) for _, frames, _ in states)
        sheet = Image.new("RGBA", (WIDTH * zoom * columns, HEIGHT * zoom * (len(states) + 1)), (24, 28, 36, 255))
        for row, (_, frames, _) in enumerate(states):
            for column, frame in enumerate(frames):
                sheet.alpha_composite(frame.resize((WIDTH * zoom, HEIGHT * zoom), Image.NEAREST), (column * WIDTH * zoom, row * HEIGHT * zoom))

        # Both shrines as they stand in the game: plinth, its seams, then what is on it.
        for column, top in enumerate(("relic", "phantom")):
            whole = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))
            for name in ("plinth", "plinth_seams", top):
                whole.alpha_composite(next(frames for n, frames, _ in states if n == name)[0])

            sheet.alpha_composite(whole.resize((WIDTH * zoom, HEIGHT * zoom), Image.NEAREST), (column * WIDTH * zoom, len(states) * HEIGHT * zoom))

        sheet.save(args.sheet)


if __name__ == "__main__":
    main()
