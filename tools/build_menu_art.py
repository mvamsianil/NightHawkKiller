"""Draws the pictures behind and on the menus: moon, hills, mist, brush strokes, panels and icons.

Everything is made from shapes and noise here, so nothing is borrowed. Run from the repository root:

    python tools/build_menu_art.py

Pictures are white with an opacity, so the game can give them any colour. Only the moon has its own shading.
"""
import math
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parent.parent / "NightHawkKiller/Assets/NightHawkKiller/Art/Menu"
RNG = np.random.default_rng(20261225)


def noise(width, height, cells_x, cells_y, octaves=4):
    """Smooth noise from 0 to 1."""
    total, weight = np.zeros((height, width)), 0.0
    for octave in range(octaves):
        cx, cy = max(2, int(cells_x * 2 ** octave)), max(2, int(cells_y * 2 ** octave))
        grid = Image.fromarray((RNG.random((cy + 1, cx + 1)) * 255).astype(np.uint8))
        total += np.asarray(grid.resize((width, height), Image.BICUBIC), float) / 255 * 0.5 ** octave
        weight += 0.5 ** octave
    total /= weight
    low, high = np.percentile(total, (1, 99))
    return np.clip((total - low) / (high - low), 0, 1)


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def field(width, height):
    """x and y from -1 to 1, with y pointing up."""
    x = (np.arange(width) + 0.5) / width * 2 - 1
    y = 1 - (np.arange(height) + 0.5) / height * 2
    return np.meshgrid(x, y)


def save(name, alpha, shade=None):
    alpha = np.clip(alpha, 0, 1)
    shade = np.ones_like(alpha) if shade is None else np.clip(shade, 0, 1)
    grey = (shade * 255).round().astype(np.uint8)
    pixels = np.dstack([grey, grey, grey, (alpha * 255).round().astype(np.uint8)])
    Image.fromarray(pixels, "RGBA").save(OUT / f"{name}.png", optimize=True)


# The scene

def moon():
    x, y = field(512, 512)
    d = np.hypot(x, y)
    seas = noise(512, 512, 4, 4, 5)
    shade = 0.98 - 0.34 * smooth(0.5, 0.85, seas) - 0.1 * noise(512, 512, 18, 18, 3) - 0.16 * smooth(0.55, 1.0, d)
    save("Moon", smooth(0.985, 0.965, d), shade)


def halo():
    x, y = field(256, 256)
    d = np.hypot(x, y)
    save("Halo", np.clip(1 - d, 0, 1) ** 2.2)


def mist():
    x, y = field(1024, 256)
    clouds = noise(1024, 256, 5, 2, 4)
    save("Mist", smooth(0.25, 0.95, clouds) * smooth(1, 0.35, np.abs(y)) * smooth(1, 0.6, np.abs(x)))


def pagoda(draw, x, ground, width, floors):
    """Roofs with lifted corners, each floor narrower than the one below."""
    y = ground
    for floor in range(floors):
        w = width * (1 - 0.17 * floor)
        wall, roof = w * 0.3, w * 0.24
        draw.rectangle((x - w * 0.33, y - wall, x + w * 0.33, y), fill=255)
        eave = y - wall
        left = [(x - w * 0.62 + w * 0.62 * t, eave - roof * (0.2 * (1 - t) ** 3 + t ** 1.7)) for t in np.linspace(0, 1, 14)]
        right = [(2 * x - px, py) for px, py in reversed(left)]
        draw.polygon([(x - w * 0.5, eave + roof * 0.16)] + left + right + [(x + w * 0.5, eave + roof * 0.16)], fill=255)
        y = eave - roof * 0.62
    draw.rectangle((x - width * 0.018, y - width * 0.42, x + width * 0.018, y), fill=255)


def hills():
    """Two strips for depth: far mountains, and a nearer ridge with trees and pagodas."""
    scale, width, height = 2, 2048, 512
    line = np.linspace(0, 1, width * scale)

    def ridge(cells, base, rise):
        steps = noise(width * scale, 1, cells, 1, 5)[0]
        return (height * scale * (1 - base - rise * steps)).astype(int), line

    far, _ = ridge(5, 0.2, 0.62)
    image = Image.new("L", (width * scale, height * scale))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, height * scale)] + list(enumerate(far.tolist())) + [(width * scale, height * scale)], fill=255)
    save("HillsFar", np.asarray(image.resize((width, height), Image.LANCZOS), float) / 255)

    near, _ = ridge(7, 0.1, 0.2)
    image = Image.new("L", (width * scale, height * scale))
    draw = ImageDraw.Draw(image)
    draw.polygon([(0, height * scale)] + list(enumerate(near.tolist())) + [(width * scale, height * scale)], fill=255)
    for x in RNG.uniform(0, width * scale, 260):  # Pines.
        ground = near[int(min(x, width * scale - 1))] + 12
        tall = RNG.uniform(50, 120)
        for tier in range(4):
            half, top = tall * (0.26 - 0.05 * tier), ground - tall * (0.4 + 0.2 * tier)
            draw.polygon([(x - half, ground - tall * 0.17 * tier), (x + half, ground - tall * 0.17 * tier), (x, top)], fill=255)
    for x, size, floors in ((0.3, 300, 5), (0.245, 170, 3), (0.72, 210, 4)):
        x = x * width * scale
        pagoda(draw, x, near[int(x)] + 24, size * scale / 2 * 1.6, floors)
    save("HillsNear", np.asarray(image.resize((width, height), Image.LANCZOS), float) / 255)


def shape(points, size=512, scale=4, mirror=False):
    """A filled outline in coordinates from -1 to 1, y up."""
    height = size if isinstance(size, int) else size[1]
    width = size if isinstance(size, int) else size[0]
    image = Image.new("L", (width * scale, height * scale))
    if mirror:
        points = points + [(-x, y) for x, y in reversed(points)]
    ImageDraw.Draw(image).polygon([((x + 1) / 2 * width * scale, (1 - y) / 2 * height * scale) for x, y in points], fill=255)
    return np.asarray(image.resize((width, height), Image.LANCZOS), float) / 255


def hawk():
    """A nighthawk gliding, seen from below: long bent wings and a notched tail."""
    half = [(0, 0.36), (0.05, 0.33), (0.075, 0.24), (0.1, 0.19), (0.22, 0.25), (0.36, 0.3), (0.5, 0.25), (0.7, 0.12), (0.98, -0.16),
            (0.78, -0.03), (0.72, -0.06), (0.62, 0.0), (0.55, -0.03), (0.44, 0.04), (0.36, 0.0), (0.24, 0.0), (0.12, -0.06), (0.07, -0.14),
            (0.1, -0.42), (0.05, -0.4), (0, -0.34)]
    save("Hawk", shape(half, 512, mirror=True))


# Paint and panels

def brush():
    """One loaded stroke from left to right. The bristles run dry towards the end."""
    width, height = 1024, 256
    x, y = field(width, height)
    t = (x + 1) / 2
    wave = 0.05 * np.sin(t * 5.2 + 0.6)
    top = 0.8 - 0.1 * noise(width, 1, 9, 1, 4)[0] - 0.12 * smooth(0.75, 1, t[0])
    bottom = -0.8 + 0.1 * noise(width, 1, 7, 1, 4)[0] + 0.05 * smooth(0.6, 1, t[0])
    body = smooth(0, 0.035, top - (y - wave)) * smooth(0, 0.035, (y - wave) - bottom)
    hairs = noise(width, height, 3, 70, 2)
    starts = 0.012 + 0.03 * noise(4, height, 2, 26, 3)[:, :1]
    ends = 0.99 - 0.17 * noise(4, height, 2, 34, 3)[:, :1]
    body *= smooth(0, 0.006, t - starts) * smooth(0, 0.02, ends - t)
    dry = smooth(0.5, 1.0, t) * 0.62
    body *= smooth(dry - 0.12, dry + 0.12, hairs + 0.12)
    save("Brush", body, 0.86 + 0.14 * hairs)


def brush_line():
    width, height = 1024, 48
    x, y = field(width, height)
    t = (x + 1) / 2
    thick = (0.75 - 0.6 * smooth(0.1, 1, t)) * (0.75 + 0.25 * noise(width, 1, 14, 1, 3)[0])
    hairs = noise(width, height, 4, 12, 2)
    save("BrushLine", smooth(0, 0.18, thick - np.abs(y)) * smooth(0, 0.01, t - 0.004) * smooth(1, 0.9, t)
         * smooth(-0.1, 0.2, hairs + 0.5 - smooth(0.4, 1, t) * 0.7))


def panel():
    """A box with two corners cut off. The game stretches only the middle."""
    size, cut, scale = 96, 26, 8
    big = size * scale

    def box(inset):
        a, b, c = inset * scale, big - inset * scale, (cut + inset * 0.41) * scale
        return [(a, a), (b - c + a, a), (b, c), (b, b), (c, b), (a, b - c + a)]

    fill = Image.new("L", (big, big))
    ImageDraw.Draw(fill).polygon(box(1), fill=255)
    hole = Image.new("L", (big, big))
    ImageDraw.Draw(hole).polygon(box(4), fill=255)
    small = lambda image: np.asarray(image.resize((size, size), Image.LANCZOS), float) / 255
    save("Panel", small(fill))
    save("PanelEdge", np.clip(small(fill) - small(hole), 0, 1))


def shades():
    x, _ = field(256, 8)
    save("FadeRight", smooth(1, -1, x))  # Full on the left, gone on the right.
    _, y = field(8, 256)
    save("FadeUp", smooth(1, -1, y))  # Full at the bottom, gone at the top.


def pips():
    """Ten steps, for a level from 0 to 10."""
    image = Image.new("L", (2000, 160))
    draw = ImageDraw.Draw(image)
    for i in range(10):
        draw.polygon([(i * 200 + 38, 0), (i * 200 + 190, 0), (i * 200 + 162, 159), (i * 200 + 10, 159)], fill=255)
    save("Pips", np.asarray(image.resize((1000, 80), Image.LANCZOS), float) / 255)


# Icons, drawn large on a grid of 24 and then reduced

class Icon:
    SCALE = 48

    def __init__(self):
        self.image = Image.new("L", (24 * self.SCALE, 24 * self.SCALE))
        self.draw = ImageDraw.Draw(self.image)

    def _p(self, points):
        return [(x * self.SCALE, y * self.SCALE) for x, y in points]

    def line(self, points, width=2.0, ink=255):
        points = self._p(points)
        self.draw.line(points, fill=ink, width=int(width * self.SCALE), joint="curve")
        r = width * self.SCALE / 2
        for x, y in (points[0], points[-1]):
            self.draw.ellipse((x - r, y - r, x + r, y + r), fill=ink)
        return self

    def fill(self, points, ink=255):
        self.draw.polygon(self._p(points), fill=ink)
        return self

    def disc(self, x, y, r, ink=255):
        s = self.SCALE
        self.draw.ellipse(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), fill=ink)
        return self

    def ring(self, x, y, r, width=2.0):
        s = self.SCALE
        r += width / 2
        self.draw.ellipse(((x - r) * s, (y - r) * s, (x + r) * s, (y + r) * s), outline=255, width=int(width * s))
        return self

    def arc(self, x, y, r, start, end, width=2.0):
        points = [(x + r * math.cos(math.radians(a)), y + r * math.sin(math.radians(a))) for a in np.linspace(start, end, 40)]
        return self.line(points, width)

    def box(self, left, top, right, bottom, r=1.5, width=0.0, ink=255):
        s = self.SCALE
        area = (left * s, top * s, right * s, bottom * s)
        if width:
            self.draw.rounded_rectangle(area, r * s, outline=ink, width=int(width * s))
        else:
            self.draw.rounded_rectangle(area, r * s, fill=ink)
        return self

    def save(self, name):
        save("Icon" + name, np.asarray(self.image.resize((128, 128), Image.LANCZOS), float) / 255)


def icons():
    gear = Icon()
    teeth = []
    for i in range(8):
        middle = i * 45
        for angle, radius in ((-15.5, 7.6), (-10, 10.6), (10, 10.6), (15.5, 7.6)):
            a = math.radians(middle + angle)
            teeth.append((12 + radius * math.cos(a), 12 + radius * math.sin(a)))
    gear.fill(teeth).disc(12, 12, 7.9).disc(12, 12, 3.4, 0).save("Gear")

    Icon().fill([(6, 3), (21, 12), (6, 21)]).save("Play")
    Icon().line([(9, 4.5), (16.5, 12), (9, 19.5)], 2.6).save("Next")
    Icon().line([(15, 4.5), (7.5, 12), (15, 19.5)], 2.6).save("Back")
    Icon().line([(4.5, 12.5), (9.8, 18), (19.5, 6.5)], 2.8).save("Tick")
    Icon().arc(12, 9, 4, 180, 360, 2.2).line([(8, 9), (8, 12)], 2.2).line([(16, 9), (16, 12)], 2.2).box(5, 11, 19, 21).disc(12, 15.6, 1.6, 0).save("Lock")

    Icon().fill([(3, 9), (7, 9), (12.4, 4.4), (12.4, 19.6), (7, 15), (3, 15)]).arc(12.6, 12, 3.6, -48, 48, 1.9).arc(12.6, 12, 7.4, -50, 50, 1.9).save("Sounds")
    Icon().box(7.6, 3, 16.4, 21, 1.8, 2.0).line([(4.4, 8), (4.4, 16)], 1.8).line([(19.6, 8), (19.6, 16)], 1.8).line([(1.6, 10), (1.6, 14)], 1.6).line([(22.4, 10), (22.4, 14)], 1.6).save("Vibration")
    Icon().arc(12, 12, 8.2, 200, 340, 2.0).fill([(22.6, 7), (20.6, 13.2), (16.4, 8.6)]).fill([(1.4, 7), (3.4, 13.2), (7.6, 8.6)]).disc(12, 14.4, 3.2).save("Camera")
    Icon().ring(12, 12, 6.4, 1.9).line([(12, 1.8), (12, 7.4)], 1.9).line([(12, 16.6), (12, 22.2)], 1.9).line([(1.8, 12), (7.4, 12)], 1.9).line([(16.6, 12), (22.2, 12)], 1.9).save("Aim")
    Icon().ring(12, 12, 8.8, 1.9).ring(12, 12, 4.6, 1.9).disc(12, 12, 1.7).save("AimHelp")
    Icon().box(2.4, 4, 21.6, 17, 1.6, 2.0).line([(8.4, 20.6), (15.6, 20.6)], 2.0).fill([(5.4, 14.4), (10, 8.6), (13, 12), (15, 10), (18.6, 14.4)]).save("Graphics")
    Icon().ring(12, 12, 8.8, 2.0).disc(12, 7.7, 1.45).line([(12, 11.4), (12, 16.6)], 2.3).save("Info")
    Icon().fill([(12, 1.8), (20.4, 4.8), (20.4, 11.4), (18.6, 16.4), (12, 22.2), (5.4, 16.4), (3.6, 11.4), (3.6, 4.8)]).line([(8.2, 12), (11.2, 15), (16, 8.8)], 2.1, 0).save("Privacy")
    Icon().disc(12, 7.4, 4.4).fill([(3.4, 21.4), (3.4, 18.6), (5.4, 15.4), (8.8, 13.8), (15.2, 13.8), (18.6, 15.4), (20.6, 18.6), (20.6, 21.4)]).save("Person")
    Icon().box(2.2, 4.6, 21.8, 19.4, 1.8).line([(3.4, 6.8), (12, 13.2), (20.6, 6.8)], 1.8, 0).save("Mail")


if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    for draw in (moon, halo, mist, hills, hawk, brush, brush_line, panel, shades, pips, icons):
        draw()
    print(f"{len(list(OUT.glob('*.png')))} pictures, {sum(f.stat().st_size for f in OUT.glob('*.png')) / 1024:.0f} KB")
