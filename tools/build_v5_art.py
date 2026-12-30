"""Paints the pictures of version 5: leaves, stone, flowers, floor panels and the horizon of the garden.

Everything is drawn here from shapes and noise. No photograph and no picture made by others is used, so nothing needs a licence.
The new pictures begin with V5 (or HorizonV5) and never replace those of version 4. Run from the repository root:

    python tools/build_v5_art.py [name ...]
"""
import math
import sys
from concurrent.futures import ProcessPoolExecutor

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter
from scipy.spatial import cKDTree

import build_place_art as base
from build_place_art import CELL, HIGH, LOW, PER_DEGREE, WIDE, canvas, horizon, leafy, relief, ridge, rounds, scaled, sheet, smooth, spray, stamp, write


# Leaves and flowers

def shaped(half_width, long=256, wide=200, tip=(190, 214, 74), foot=(112, 160, 44), rib=(214, 230, 120), bend=0.0):
    """A leaf or petal with its stem below: lighter towards the tip, one half in the sun, and a rib in the middle."""
    y, x = np.mgrid[0:long, 0:wide]
    down = (y + 0.5) / long
    across = (x + 0.5 - wide / 2) / (wide / 2) - bend * (1 - down) ** 2
    edge = np.maximum(half_width(down), 0.004)
    inside = smooth(0.03, -0.03, np.abs(across) - edge)
    colour = np.array(tip, float) + (np.array(foot, float) - np.array(tip, float)) * (down ** 1.1)[..., None]
    colour *= np.where(across < 0, 1.07, 0.9)[..., None]
    veins = 0.05 * np.sin((down * 7 + np.abs(across) * 2.6) * 2 * math.pi)
    colour *= (1 + veins)[..., None]
    middle = np.exp(-(across / 0.05) ** 2) * smooth(0.02, 0.2, down)
    colour += (np.array(rib, float) - colour) * (0.75 * middle)[..., None]
    rim = smooth(0.8, 1.0, np.abs(across) / edge) * (across < 0)
    colour += (np.array([236, 244, 150.0]) - colour) * (0.35 * rim)[..., None]
    pixels = np.dstack([np.clip(colour, 0, 255), inside * 255]).astype(np.uint8)
    image = Image.fromarray(pixels, "RGBA")
    return image.crop(image.getchannel("A").getbbox())


def pointed(down):
    return 0.9 * np.sin(math.pi * np.clip(down, 0, 0.93) ** 0.78) ** 0.85


def lobed(down):
    return pointed(down) * (0.86 + 0.14 * np.cos(down * 6 * math.pi))


def narrow(down):
    return 0.62 * np.clip(down, 0, 1) ** 0.55


GREENS = (((206, 224, 78), (126, 172, 44)), ((184, 212, 66), (104, 156, 40)), ((222, 232, 104), (146, 184, 56)), ((160, 200, 60), (88, 142, 40)))


def leaves():
    return [shaped(f, tip=t, foot=b) for t, b in GREENS for f in (pointed, lobed)]


def blades():
    return [shaped(narrow, 420, 60, t, b, t, bend) for (t, b), bend in zip(GREENS, (0.0, 0.5, -0.4, 0.3))]


def flower(petal, middle, petals=5, size=220):
    """A round cartoon flower seen from the front."""
    out = Image.new("RGBA", (size, size))
    light = tuple(min(255, int(v * 1.08 + 12)) for v in petal)
    deep = tuple(int(v * 0.8) for v in petal)
    one = shaped(lambda d: 0.94 * np.sqrt(np.clip(1 - (2 * d - 0.86) ** 2, 0, 1)), 130, 104, light, deep, light)
    for i in range(petals):
        a = 2 * math.pi * i / petals
        part = one.rotate(-math.degrees(a), Image.Resampling.BICUBIC, expand=True)
        stamp(out, part, size / 2 + math.sin(a) * size * 0.25, size / 2 - math.cos(a) * size * 0.25)
    draw = ImageDraw.Draw(out)
    for r, tone in ((0.14, tuple(int(v * 0.78) for v in middle)), (0.115, middle)):
        draw.ellipse([size * (0.5 - r), size * (0.5 - r), size * (0.5 + r), size * (0.5 + r)], fill=tone + (255,))
    return out


def painted_plants():
    green = blades()
    tuft = []
    for seed in range(3):
        rng, out = np.random.default_rng(seed), Image.new("RGBA", (256, 256))
        for k in range(9):
            lean = (k * 4 % 9 - 4) * 11 + rng.normal(0, 4)
            long = rng.uniform(150, 236)
            stamp(out, scaled(green[k % 4], long, -lean, 1.5, 0.7 + 0.35 * k / 9), 128 + math.sin(math.radians(lean)) * long / 2, 254 - math.cos(math.radians(lean)) * long / 2)
        tuft.append(out)
    return {"blade": green[:3], "grass": tuft}


def flowers():
    base.plants = painted_plants  # The meadow is put together as before, but from painted grass.
    leaf = leaves()
    gold, white = (255, 206, 62), (255, 250, 236)
    pink, rose, violet, sun, cream = (flower((255, 150, 190), gold), flower((240, 78, 104), gold), flower((168, 128, 240), gold, 6), flower((255, 214, 74), (226, 130, 40), 7), flower(white, gold, 6))
    sheet("V5Flowers", [
        [spray(leaf, 20 + i, 24, (120, 175)) for i in range(4)],
        [spray(leaf, 30 + i, 21, (120, 170), [f], (100, 150), 6) for i, f in enumerate((pink, cream, rose, sun))],
        [base.meadow(40), base.meadow(41, cream, (52, 70)), base.meadow(42, sun, (52, 70), 8), base.meadow(43, violet, (52, 70), 8)],
        [spray(leaf, 50, 62, (100, 160), spread=0.36), spray(leaf, 51, 62, (100, 160), spread=0.36),
         spray(leaf, 52, 38, (90, 130), [pink, cream], (70, 100), 40, 0.34), spray(leaf, 53, 38, (90, 130), [cream, sun], (66, 92), 36, 0.34)],
    ])


def hedge():
    leafy("V5Hedge", leaves(), (62, 96), 3000, 3, (44, 78, 22), 42)


def grass():
    leafy("V5Grass", [scaled(b, 420, 0, 2.2) for b in blades()], (90, 140), 2600, 4, (84, 122, 38), 45)


# Stone

def noise(n, seed, *steps):
    rng, total = np.random.default_rng(seed), np.zeros((n, n))
    for width, height in steps:
        layer = gaussian_filter(rng.standard_normal((n, n)), width, mode="wrap")
        total += height * layer / layer.std()
    return total


def stonework(name, gap, which, tones, seed, mortar, moss, moss_share, strength=0.05):
    """Paints stones from how far every point is from the edge of its stone, in pixels, and which stone it lies in."""
    n, rng = gap.shape[0], np.random.default_rng(seed)
    count = which.max() + 1
    tone = np.array(tones, float)[rng.integers(len(tones), size=count)] * rng.uniform(0.92, 1.07, (count, 1))
    tilt = rng.normal(0, 1, (count, 2))
    y, x = np.mgrid[0:n, 0:n] / n
    patches, fine = noise(n, seed + 1, (34, 1.0), (11, 0.5)), noise(n, seed + 2, (2.2, 1.0))
    solid = smooth(1, 9, gap)
    dome = smooth(0, 30, gap)
    height = 46 * dome + 5 * patches * solid + 1.6 * fine * solid
    colour = tone[which] * (1 + 0.035 * patches + 0.014 * fine)[..., None]
    # Broad brush strokes, a light upper edge and a dark lower one, as on a painted stone.
    slope = gaussian_filter(dome, 3, mode="wrap")
    dy, dx = np.roll(slope, -1, 0) - np.roll(slope, 1, 0), np.roll(slope, -1, 1) - np.roll(slope, 1, 1)
    edge = np.clip((dy * 0.8 + dx * 0.5) * 15, -1, 1)
    colour *= (1 + np.where(edge > 0, 0.17, 0.26) * edge)[..., None]
    colour *= (1 + 0.03 * (tilt[which][..., 0] * np.sin(2 * math.pi * x) + tilt[which][..., 1] * np.sin(2 * math.pi * y)))[..., None]
    colour = np.array(mortar, float) + (colour - np.array(mortar, float)) * solid[..., None]
    growing = smooth(0.1, 0.9, noise(n, seed + 3, (46, 1.0), (14, 0.35)) + moss_share - gap / 26 + 0.25 * fine)
    green = np.array(moss, float) * (1 + 0.12 * fine)[..., None]
    colour += (green - colour) * (0.88 * growing)[..., None]
    write(colour, name)
    write(relief(gaussian_filter(height + 7 * growing, 1.2, mode="wrap"), strength), name + "Relief", 90)


def bent(n, seed, amount):
    y, x = np.mgrid[0:n, 0:n].astype(float)
    return x + noise(n, seed, (24, amount), (7, amount * 0.35)), y + noise(n, seed + 9, (24, amount), (7, amount * 0.35))


def slabs():
    """Flat stones of all shapes that fit together, for the paths."""
    n, across, rng = 1024, 4, np.random.default_rng(21)
    cell = n / across
    points = np.array([((i + 0.5 * (j % 2) + rng.uniform(0.18, 0.82)) * cell % n, (j + rng.uniform(0.18, 0.82)) * cell) for j in range(across) for i in range(across)])
    around = np.concatenate([points + (ox, oy) for ox in (-n, 0, n) for oy in (-n, 0, n)])
    x, y = bent(n, 22, 3.4)
    at = np.dstack([x, y]).reshape(-1, 2)
    _, near = cKDTree(around).query(at, k=4)
    first = around[near[:, 0]]
    gap = np.full(len(at), 1e9)
    for k in range(1, 4):  # The distance to the line half way to each neighbour.
        other = around[near[:, k]]
        gap = np.minimum(gap, ((other + first) / 2 - at).__mul__(other - first).sum(axis=1) / np.linalg.norm(other - first, axis=1))
    stonework("V5Slabs", np.clip(gap.reshape(n, n) - 3, 0, 200), (near[:, 0] % len(points)).reshape(n, n), ((226, 196, 144), (214, 182, 132), (232, 206, 160), (206, 180, 140), (222, 188, 128)), 23, (142, 120, 78), (142, 164, 66), -0.35)


def blocks():
    """Rows of hewn blocks, for pillars and walls."""
    n, rows, rng = 1024, 5, np.random.default_rng(31)
    x, y = bent(n, 32, 2.6)
    x, y = x % n, y % n
    row = np.minimum((y / n * rows).astype(int), rows - 1)
    gap, which, first = np.minimum(y - row * n / rows, (row + 1) * n / rows - y), np.zeros((n, n), int), 0
    for r in range(rows):
        parts = rng.uniform(0.75, 1.5, 4 if r % 2 else 3)
        cuts = np.cumsum(parts) / parts.sum() * n
        shift = rng.uniform(0, n)
        along = (x + shift) % n
        k = np.minimum(np.searchsorted(cuts, along), len(cuts) - 1)
        start = np.concatenate([[0], cuts[:-1]])
        side = np.minimum(along - start[k], cuts[k] - along)
        here = row == r
        gap = np.where(here, np.minimum(gap, side), gap)
        which = np.where(here, first + k, which)
        first += len(cuts)
    stonework("V5Blocks", np.clip(gap - 2.5, 0, 200), which, ((196, 184, 162), (182, 174, 158), (206, 192, 164), (172, 166, 154), (190, 174, 146)), 33, (112, 100, 80), (136, 158, 70), -0.75)


def edging():
    """The front of a low row of stones below, their tops above."""
    n = 512
    x, y = bent(n, 41, 1.6)
    x, y = x % n, np.clip(y, 0, n - 1)
    k = np.minimum((x / n * 4).astype(int), 3)
    side = np.minimum(x - k * n / 4, (k + 1) * n / 4 - x)
    up = 1 - y / n
    low, high = np.where(up < 0.4, 0.0, 0.4) * n, np.where(up < 0.4, 0.4, 1.0) * n
    gap = np.minimum(side, np.minimum(up * n - low, high - up * n) + 2)
    stonework("V5Edging", np.clip(gap, 0, 200), k, ((204, 184, 148), (190, 176, 148), (212, 194, 158)), 42, (120, 104, 74), (142, 164, 66), -0.9)


def panels():
    """Four pictures set in stone frames, for the floor: a sun, a flower, a leaf and a fish."""
    n = 512
    sheet_ = Image.new("RGB", (n * 2, n * 2))
    grain = noise(n, 51, (16, 1.0), (2, 0.5))
    for i, (ground, tone) in enumerate((((92, 162, 196), (255, 206, 84)), ((120, 170, 108), (255, 176, 192)), ((228, 196, 128), (110, 158, 70)), ((86, 176, 178), (255, 158, 92)))):
        image = Image.new("RGB", (n, n), (134, 114, 84))
        draw = ImageDraw.Draw(image)
        draw.rounded_rectangle([10, 10, n - 11, n - 11], 34, fill=(206, 184, 146))
        draw.rounded_rectangle([56, 56, n - 57, n - 57], 22, fill=(120, 100, 74))
        draw.rounded_rectangle([64, 64, n - 65, n - 65], 18, fill=ground)
        c = n / 2

        def star(count, outer, inner, turn=0.0):
            return [(c + math.sin(turn + math.pi * k / count) * (outer if k % 2 == 0 else inner), c - math.cos(turn + math.pi * k / count) * (outer if k % 2 == 0 else inner)) for k in range(count * 2)]

        def disc(x, y, r, fill):
            draw.ellipse([x - r, y - r, x + r, y + r], fill=fill)
        pale = tuple(min(255, v + 34) for v in tone)
        if i == 0:
            draw.polygon(star(12, 170, 96), fill=tone)
            disc(c, c, 92, (134, 104, 60))
            disc(c, c, 84, pale)
        elif i == 1:
            for k in range(6):
                disc(c + math.sin(k * math.pi / 3) * 88, c - math.cos(k * math.pi / 3) * 88, 62, tone)
            disc(c, c, 52, (255, 214, 96))
        elif i == 2:
            for turn in (0, 90, 180, 270):
                part = scaled(shaped(pointed, 256, 200, pale, tone, pale), 190, turn + 45)
                image.paste(part, (int(c + math.sin(math.radians(-turn - 45)) * 88 - part.width / 2), int(c - math.cos(math.radians(-turn - 45)) * 88 - part.height / 2)), part)
        else:
            draw.ellipse([c - 130, c - 72, c + 84, c + 72], fill=tone)
            draw.polygon([(c + 60, c), (c + 150, c - 74), (c + 126, c), (c + 150, c + 74)], fill=tone)
            draw.arc([c - 96, c - 60, c - 10, c + 60], -70, 70, fill=pale, width=12)
            disc(c - 84, c - 16, 13, (60, 50, 60))
        # Laid from small stones, worn by many feet.
        pixels = np.asarray(image.filter(ImageFilter.GaussianBlur(1.2)), float) * (0.94 + 0.03 * grain)[..., None]
        lines = np.minimum(np.arange(n) % 32, 31 - np.arange(n) % 32)
        joints = smooth(0, 2.4, np.minimum(lines[None, :], lines[:, None]))
        inner = np.zeros((n, n), bool)
        inner[64:-64, 64:-64] = True
        pixels *= np.where(inner, 0.84 + 0.16 * joints, 1)[..., None]
        sheet_.paste(Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8)), ((i % 2) * n, (i // 2) * n))
    write(sheet_, "V5Panels")


# The horizon

def cliffs(picture, cover, up, seed, places, haze):
    """Tall cliffs of broken rock with green tops, and water that falls from some of them."""
    rng = np.random.default_rng(seed)
    compass = np.arange(WIDE) / PER_DEGREE
    line = np.full(WIDE, -9.0)
    steps = gaussian_filter(np.repeat(rng.uniform(0.74, 1.0, WIDE // 64), 64), 5, mode="wrap")  # Flat tops at different heights.
    for at, half, tall in places:
        away = np.abs((compass - at + 180) % 360 - 180) / half
        foot = 0.42 + 0.58 * smooth(1.0, 0.72, away)
        line = np.maximum(line, np.where(away < 1, tall * steps * foot, -9))
    line = gaussian_filter(line, 2.5, mode="wrap") + rounds(seed + 1, (0.7, 0.12))
    inside = smooth(-0.07, 0.07, line[None, :] - up)
    # Tall slabs of rock side by side, each turned a little differently to the sun.
    rows, columns = cover.shape
    y, x = np.mgrid[0:rows, 0:columns].astype(float)
    x += 4 * np.sin(y / 37) + 2 * np.sin(y / 11 + x / 40)

    def slab(count, flat, seed_):
        own = np.random.default_rng(seed_)
        points = np.column_stack([own.uniform(0, WIDE, count), own.uniform(0, rows / flat, count)])
        points = np.concatenate([points, points - (WIDE, 0), points + (WIDE, 0)])
        far_, near = cKDTree(points).query(np.dstack([x, y / flat]).reshape(-1, 2), k=2)
        near = near[:, 0].reshape(rows, columns)
        return own.uniform(-1, 1, count)[near % count], smooth(0, 2.6, (far_[:, 1] - far_[:, 0]).reshape(rows, columns)), x - points[near, 0], y / flat - points[near, 1]
    turn, crack, dx, dy = slab(900, 6.0, seed + 5)
    small, chip, _, _ = slab(5200, 3.0, seed + 6)
    light = 0.92 + 0.15 * turn - 0.05 * np.clip(dx / 16, -1, 1) + 0.045 * small - 0.1 * np.clip(dy / 9, -1, 1)
    tone = np.array([196, 182, 166.0]) * (light * (0.8 + 0.2 * crack) * (0.93 + 0.07 * chip))[..., None]
    tone *= (0.86 + 0.14 * np.clip(up / 12, 0, 1))[..., None]
    # Grass on top hangs over the edge.
    hang = 1.1 + rounds(seed + 3, (0.5, 0.35), (0.16, 0.22))
    green = smooth(0.12, -0.12, (line - hang)[None, :] - up)
    grass_ = np.array([140, 182, 74.0]) * (0.9 + 0.2 * np.clip(1 - (line[None, :] - up) / 1.4, 0, 1))[..., None]
    tone += (grass_ - tone) * green[..., None]
    for at, half, tall in places[::2]:
        away = (compass - at - half * 0.2 + 180) % 360 - 180
        streaks = 0.9 + 0.1 * np.sin(away * 17 + 3 * np.sin(away * 6))
        water = smooth(1.15, 0.85, np.abs(away) + 0.12 * np.sin(up * 2.1))* smooth(-0.2, 0.1, (line - 0.5)[None, :] - up)
        tone += (np.array([226, 243, 255.0]) * streaks[None, :, None] - tone) * (0.95 * water)[..., None]
        foam = np.exp(-(away[None, :] / 2.4) ** 2 - np.clip(up - 5, 0, 90) ** 2 / 3)
        tone += (np.array([240, 250, 255.0]) - tone) * (0.75 * foam)[..., None]
    tone += (np.array([176, 206, 232.0]) - tone) * haze
    picture += (tone - picture) * inside[..., None]
    np.maximum(cover, inside, out=cover)


def treetops(picture, cover, up, seed, count, size, tall, colour):
    """A wood seen from its edge: round crowns, one in front of the other, light above and dark below."""
    rng = np.random.default_rng(seed)
    rows = np.arange(cover.shape[0])[:, None]
    middles = np.sort(rng.uniform(*tall, count))[::-1]  # The front ones are lower, and painted last.
    for high in middles:
        r = rng.uniform(*size) * PER_DEGREE
        x, y = rng.uniform(0, WIDE), (HIGH - high) * PER_DEGREE
        cols = np.arange(int(x - r * 1.3), int(x + r * 1.3))
        top, bottom = max(0, int(y - r * 1.2)), min(cover.shape[0], int(y + r * 1.2))
        dx, dy = (cols[None, :] - x) / r, (rows[top:bottom] - y) / (r * 0.88)
        turn = np.arctan2(dy, dx)
        d = np.hypot(dx, dy) + 0.05 * np.sin(turn * 7 + x) + 0.035 * np.sin(turn * 13 + y)
        inside = smooth(1.0, 0.93, d)
        puffs = 0.07 * np.sin(dx * 9 + x) * np.sin(dy * 8 + y)
        shade = np.clip(0.94 - 0.34 * dy - 0.12 * dx + puffs, 0.5, 1.3)
        tone = np.array(colour, float) * (shade * rng.uniform(0.9, 1.1))[..., None]
        at = cols % WIDE
        picture[top:bottom, at] += (tone - picture[top:bottom, at]) * inside[..., None]
        cover[top:bottom, at] = np.maximum(cover[top:bottom, at], inside)


def far():
    picture, cover, up = canvas()
    ridge(picture, cover, up, 10.5 + rounds(1, (13, 2.6), (4, 0.8)), (146, 182, 208), 1, 3, 2.2)
    ridge(picture, cover, up, 9.0 + rounds(2, (10, 1.8), (2.5, 0.5)), (122, 168, 172), 2, 4, 3.5)
    ridge(picture, cover, up, 6.2 + rounds(3, (9, 1.2), (1.4, 0.2)), (132, 176, 108), 3, 6, 5)
    cliffs(picture, cover, up, 5, ((20, 19, 22), (78, 13, 15), (128, 17, 25), (196, 12, 15), (236, 18, 22), (306, 15, 17)), 0.14)
    treetops(picture, cover, up, 6, 620, (1.0, 2.1), (2.0, 5.2), (122, 170, 74))
    ridge(picture, cover, up, 0.6 + rounds(4, (3, 0.3)), (78, 118, 44), 4, 2)
    treetops(picture, cover, up, 7, 620, (0.7, 1.5), (-1.0, 2.6), (108, 158, 56))
    horizon("V5Garden", picture, cover, up)


# The flower park of version 5.1: larger leaves, large flowers, neat paving and a painted sky

def heart(down):
    return 0.96 * np.sin(math.pi * np.clip(down, 0, 0.985) ** 1.35) ** 0.75


PARK = (((168, 220, 62), (84, 158, 36)), ((146, 206, 52), (70, 144, 34)), ((188, 230, 84), (104, 172, 44)), ((128, 192, 48), (62, 132, 34)))
PINK, HOT, CORAL, LILAC = (255, 134, 178), (244, 74, 138), (255, 138, 96), (178, 132, 246)
GOLD, YELLOW, SNOW = (255, 214, 72), (255, 216, 58), (255, 250, 244)


def park_leaves():
    return [shaped(heart, 256, 210, t, b, tuple(min(255, v + 34) for v in t)) for t, b in PARK]


def blossom(petal, middle=GOLD, petals=5, size=300):
    """A large open flower with broad petals, dark at its heart."""
    out = Image.new("RGBA", (size, size))
    light, deep = tuple(min(255, int(v * 1.06 + 14)) for v in petal), tuple(int(v * 0.72) for v in petal)
    one = shaped(lambda d: 0.98 * np.sin(math.pi * np.clip(d * 0.86 + 0.13, 0, 1)) ** 0.55, int(size * 0.5), int(size * 0.46), light, deep, tuple(min(255, v + 30) for v in petal))
    for i in range(petals):
        a = 2 * math.pi * i / petals
        stamp(out, one.rotate(-math.degrees(a), Image.Resampling.BICUBIC, expand=True), size / 2 + math.sin(a) * size * 0.235, size / 2 - math.cos(a) * size * 0.235)
    draw = ImageDraw.Draw(out)
    for r, tone in ((0.1, deep), (0.065, middle)):
        draw.ellipse([size * (0.5 - r), size * (0.5 - r), size * (0.5 + r), size * (0.5 + r)], fill=tone + (255,))
    return out


def park_plant(seed, flower_, count=5, size=(130, 176)):
    """A garden flower: broad leaves from one root, and blossoms on stems above them."""
    leaf = [shaped(pointed, 300, 120, t, b) for t, b in PARK]
    out, rng = base.fronds(leaf, seed, 11, (0.4, 0.58), 66), np.random.default_rng(seed)
    draw = ImageDraw.Draw(out)
    spots = [(CELL * (0.5 + 0.36 * math.sin((k - (count - 1) / 2) * 0.62) + rng.normal(0, 0.015)), CELL * (0.2 + 0.11 * abs(k - (count - 1) / 2) + 0.13 * (k % 2))) for k in range(count)]
    for x, y in spots:
        draw.line([(x, y), ((x * 2 + CELL / 2) / 3, CELL * 0.72), (CELL / 2, CELL - 6)], fill=(86, 146, 44, 255), width=9, joint="curve")
    for x, y in spots:
        stamp(out, scaled(flower_, rng.uniform(*size), rng.uniform(-30, 30), 1, rng.uniform(0.94, 1.04)), x, y)
    return out


def park_flowers():
    base.plants = painted_plants
    leaf = park_leaves()
    fire = [shaped(heart, 256, 210, t, b, (255, 214, 120)) for t, b in (((255, 162, 56), (222, 84, 34)), ((255, 128, 46), (204, 62, 32)), ((255, 188, 72), (232, 110, 38)))]
    single = []
    for i, colour in enumerate((PINK, HOT, CORAL, LILAC)):
        back = spray(leaf, 80 + i, 9, (150, 200), spread=0.3)
        stamp(back, scaled(blossom(colour), 330, 20 * i), CELL / 2, CELL / 2)
        single.append(back)
    sheet("V5ParkFlowers", [
        [spray(leaf, 60 + i, 15, (190, 250), spread=0.27) for i in range(4)],
        single,
        [base.meadow(40), park_plant(91, blossom(LILAC)), park_plant(92, blossom(YELLOW, (232, 140, 40), 6)), park_plant(93, blossom(HOT))],
        [spray(leaf, 70, 40, (140, 200), spread=0.35), spray(leaf, 71, 40, (140, 200), spread=0.35),
         spray(leaf, 72, 14, (110, 150), [blossom(PINK), blossom((255, 176, 206)), blossom(PINK)], (120, 160), 34, 0.34), spray(fire, 73, 46, (140, 200), spread=0.35)],
    ])


def park_hedge():
    leafy("V5ParkHedge", park_leaves(), (118, 172), 1150, 6, (30, 74, 20), 34)


def crowns():
    """The crowns of the trees that are not green."""
    leafy("V5ParkBlossom", [blossom(PINK), blossom((255, 168, 202)), blossom((255, 196, 220)), blossom((248, 116, 166))], (92, 136), 1150, 7, (206, 92, 142), 34)
    fire = [shaped(heart, 256, 210, t, b, (255, 214, 120)) for t, b in (((255, 162, 56), (226, 92, 36)), ((255, 132, 46), (212, 70, 34)), ((255, 190, 72), (236, 122, 40)))]
    leafy("V5ParkAutumn", fire, (112, 166), 1100, 8, (168, 56, 26), 34)


def paving():
    """Rows of smooth, light stones with round corners."""
    n, rows, rng = 1024, 4, np.random.default_rng(61)
    x, y = bent(n, 62, 1.4)
    x, y = x % n, y % n
    row = np.minimum((y / n * rows).astype(int), rows - 1)
    gap, which, first, r = np.zeros((n, n)), np.zeros((n, n), int), 0, 46.0
    for k_row in range(rows):
        parts = rng.uniform(0.8, 1.35, 3)
        cuts = np.cumsum(parts) / parts.sum() * n
        along = (x + rng.uniform(0, n)) % n
        k = np.minimum(np.searchsorted(cuts, along), len(cuts) - 1)
        start = np.concatenate([[0], cuts[:-1]])
        side, up = np.minimum(along - start[k], cuts[k] - along), np.minimum(y - k_row * n / rows, (k_row + 1) * n / rows - y)
        corner = r - np.hypot(np.maximum(r - side, 0), np.maximum(r - up, 0))
        here = row == k_row
        gap = np.where(here, np.where((side < r) & (up < r), corner, np.minimum(side, up)), gap)
        which = np.where(here, first + k, which)
        first += len(cuts)
    stonework("V5Paving", np.clip(gap - 4, 0, 200), which, ((230, 208, 190), (220, 200, 188), (238, 216, 194), (212, 196, 188), (228, 200, 180)), 63, (158, 134, 118), (146, 178, 78), -2.2, 0.035)


def park_edging():
    n = 512
    x, y = bent(n, 41, 1.6)
    x, y = x % n, np.clip(y, 0, n - 1)
    k = np.minimum((x / n * 3).astype(int), 2)
    side = np.minimum(x - k * n / 3, (k + 1) * n / 3 - x)
    up = 1 - y / n
    low, high = np.where(up < 0.4, 0.0, 0.4) * n, np.where(up < 0.4, 0.4, 1.0) * n
    stonework("V5ParkEdging", np.clip(np.minimum(side, np.minimum(up * n - low, high - up * n) + 2), 0, 200), k, ((236, 220, 200), (226, 212, 196), (242, 226, 204)), 64, (150, 130, 104), (146, 178, 78), -2.2)


def sky():
    """A clear blue sky with a few small, round clouds."""
    rows, rng = WIDE // 4, np.random.default_rng(71)
    up = 90 - (np.arange(rows) + 0.5)[:, None] / PER_DEGREE
    t = np.clip(up / 62, 0, 1) ** 0.7
    pixels = np.array([176, 224, 252.0]) + (np.array([44, 142, 236.0]) - np.array([176, 224, 252.0])) * t[..., None]
    pixels = np.broadcast_to(pixels, (rows, WIDE, 3)).copy()
    y, x = np.mgrid[0:rows, 0:WIDE].astype(float)
    for i in range(17):
        cx, high, wide = (i + rng.uniform(0.15, 0.85)) * WIDE / 17, rng.uniform(13, 40), rng.uniform(4.5, 9) * PER_DEGREE
        cy = (90 - high) * PER_DEGREE
        body = np.zeros((rows, WIDE))
        away = (x - cx + WIDE / 2) % WIDE - WIDE / 2
        for k in range(7):
            f = k / 6 * 2 - 1
            r = wide * (0.36 - 0.2 * abs(f)) * rng.uniform(0.85, 1.15)
            d = np.hypot(away - f * wide, (y - cy + r * 0.55) * 1.25) / r
            body = np.maximum(body, smooth(1.0, 0.9, d))
        body *= smooth(cy + 6, cy, y)  # A flat foot.
        shade = np.clip((y - cy + wide * 0.4) / (wide * 0.44), 0, 1) ** 1.6
        tone = np.array([255, 255, 255.0]) + (np.array([206, 228, 246.0]) - 255) * (0.9 * shade)[..., None]
        pixels += (tone - pixels) * (0.96 * gaussian_filter(body, 0.9))[..., None]
    write(pixels, "SkyV5", 94)


WORK = {f.__name__: f for f in (flowers, hedge, grass, slabs, blocks, edging, panels, far, park_flowers, park_hedge, crowns, paving, park_edging, sky)}


def run(name):
    WORK[name]()
    return name


if __name__ == "__main__":
    names = sys.argv[1:] or list(WORK)
    with ProcessPoolExecutor(min(6, len(names))) as pool:
        for done in pool.map(run, names):
            print("made", done)
