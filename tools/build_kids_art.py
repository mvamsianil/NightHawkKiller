"""Draws the cartoon pictures: ninja faces, sky, hedge, path, flowers, paint splats, the app icon and rounded menu shapes.

The hedge, path, grass and leaves are brighter versions of pictures in Art/Textures (see docs/third-party-assets.md).
Everything else is made from shapes here. Run from the repository root:

    python tools/build_kids_art.py [name ...]
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import gaussian_filter, map_coordinates

ART = Path(__file__).resolve().parent.parent / "NightHawkKiller/Assets/NightHawkKiller/Art"
OUT = ART / "Kids"
RNG = np.random.default_rng(4)

NAVY = (52, 44, 104)
INK = (30, 23, 44)
CLOTH, CLOTH_LIGHT = (50, 59, 92), (78, 90, 134)
# Scout, Ambusher, Hunter, Elite: skin and headband.
SKINS = [(255, 212, 178), (238, 188, 146), (255, 222, 196), (198, 140, 100)]
BANDS = [(36, 190, 214), (124, 208, 74), (255, 146, 43), (168, 108, 244)]


def mix(a, b, t):
    return tuple(int(round(x + (y - x) * t)) for x, y in zip(a, b))


def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def write(image, name, folder=OUT):
    folder.mkdir(parents=True, exist_ok=True)
    image.save(folder / f"{name}.png", optimize=True)


# Faces: one column for each kind, one row for each mood

MOODS = ("happy", "surprised", "sneaky", "dizzy", "blink")
CELL_W, CELL_H, S = 512, 256, 3


def curve(points, steps=12):
    """A smooth line through all the points."""
    points = [np.array(q, float) for q in points]
    ends = [2 * points[0] - points[1]] + points + [2 * points[-1] - points[-2]]
    out = []
    for a, b, c, d in zip(ends, ends[1:], ends[2:], ends[3:]):
        for t in np.linspace(0, 1, steps, endpoint=False):
            out.append(tuple(0.5 * (2 * b + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3)))
    return out + [tuple(points[-1])]


def face(kind, mood):
    """What shows between the headband and the mask. The mask rises over the nose; the top is under the headband."""
    image = Image.new("RGBA", (CELL_W * S, CELL_H * S), CLOTH + (0,))
    draw = ImageDraw.Draw(image)
    skin = SKINS[kind]
    cx = CELL_W / 2
    half = [(44, -20), (24, 60), (20, 128), (32, 188), (66, 220), (118, 219), (168, 202), (214, 184), (256, 178)]
    opening = [(x * S, y * S) for x, y in curve(half + [(CELL_W - x, y) for x, y in half[-2::-1]])]

    def line(points, width, color=INK):
        points = [(x * S, y * S) for x, y in points]
        draw.line(points, fill=color, width=int(width * S), joint="curve")
        for x, y in points:
            r = width * S / 2
            draw.ellipse([x - r, y - r, x + r, y + r], fill=color)

    def arc(x, y, rx, ry, start, end, width):
        line([(x + rx * math.cos(math.radians(a)), y + ry * math.sin(math.radians(a))) for a in np.linspace(start, end, 24)], width)

    def oval(x, y, rx, ry, color):
        draw.ellipse([(x - rx) * S, (y - ry) * S, (x + rx) * S, (y + ry) * S], fill=color)

    draw.line(opening, fill=INK, width=18 * S, joint="curve")
    draw.polygon(opening, fill=skin)
    # The headband throws a soft shadow on the forehead.
    shade = Image.new("L", image.size, 0)
    ImageDraw.Draw(shade).polygon(opening, fill=255)
    shade.paste(0, [0, 54 * S, CELL_W * S, CELL_H * S])
    image.paste(Image.new("RGBA", image.size, mix(skin, (222, 120, 96), 0.45) + (255,)), (0, 0), shade)
    draw = ImageDraw.Draw(image)
    arc(cx, 204, 15, 10, 20, 150, 6)  # A little smile in the cloth of the mask.

    gap, y = 118, 130
    for side in (-1, 1):
        x = cx + side * gap
        if mood == "happy":
            oval(x, y, 37, 48, INK)
            oval(x - 9, y - 20, 14, 15, (255, 255, 255))
            arc(x + side * 2, 66, 26, 9, 205, 335, 7)
        elif mood == "surprised":
            oval(x, y + 4, 44, 56, INK)
            oval(x - 10, y - 18, 18, 20, (255, 255, 255))
            oval(x + 14, y + 26, 8, 9, (255, 255, 255))
        elif mood == "sneaky":
            oval(x + 4, y + 6, 38, 44, INK)
            oval(x - 6, y + 2, 13, 13, (255, 255, 255))
            # A heavy lid, lower towards the nose.
            low, high = (y - 4, y - 32) if side < 0 else (y - 32, y - 4)
            draw.polygon([(q[0] * S, q[1] * S) for q in ((x - 52, 56), (x + 52, 56), (x + 52, low), (x - 52, high))], fill=skin)
            line([(x - 48, high), (x + 48, low)], 12)
        elif mood == "dizzy":
            line([(x + side * (3 + 2.5 * t) * math.cos(t * 0.95), y + 4 + (3 + 2.7 * t) * math.sin(t * 0.95)) for t in np.linspace(0, 16.5, 120)], 9)
        else:
            arc(x, y + 22, 42, 38, 198, 342, 14)
    # Clear at the edges, or the next face on the sheet would shine through as a thin line. The headband covers the top.
    image.paste(CLOTH + (0,), (0, 0, CELL_W * S, 12 * S))
    return image.resize((CELL_W, CELL_H), Image.LANCZOS)


def faces():
    sheet = Image.new("RGBA", (CELL_W * 4, CELL_H * len(MOODS)))
    for kind in range(4):
        for row, mood in enumerate(MOODS):
            sheet.paste(face(kind, mood), (kind * CELL_W, row * CELL_H))
    write(sheet, "Faces")


# The sky, as seen all around. Sizes are in degrees, so nothing is stretched.

SKY_W, SKY_H = 4096, 2048
SUN = (212.0, 31.0)  # Compass direction and height. The sun of the garden shines from the same side.


def clouds(size=1024):
    """Soft noise that repeats at its edges, from large shapes down to small ones."""
    out = np.zeros((size, size))
    for step, weight in ((64, 1.0), (30, 0.55), (14, 0.3), (6, 0.16), (2.5, 0.08)):
        layer = gaussian_filter(RNG.standard_normal((size, size)), step, mode="wrap")
        out += weight * layer / layer.std()
    return out / out.std()


def sky():
    """A clear summer day: soft clouds, a warm sun and wooded hills in the haze."""
    u = (np.arange(SKY_W) + 0.5) / SKY_W
    v = 1 - (np.arange(SKY_H) + 0.5) / SKY_H
    # Unity's panorama: u = 0.5 - atan2(z, x) / 2 pi, and up is v = 1.
    a = (np.pi / 2 - (0.5 - u) * 2 * np.pi)[None, :]
    height = (v * 180 - 90)[:, None]
    up = np.clip(height / 90, 0, 1)
    haze, blue, deep = np.array([214, 233, 246.0]), np.array([112, 178, 235.0]), np.array([52, 122, 206.0])
    low = smooth(0, 0.34, up)[..., None]
    picture = haze + (blue - haze) * low + (deep - blue) * smooth(0.2, 1, up)[..., None]
    picture = np.broadcast_to(picture, (SKY_H, SKY_W, 3)).copy()

    e, sa, se = np.radians(height), math.radians(SUN[0]), math.radians(SUN[1])
    apart = np.degrees(np.arccos(np.clip(np.sin(e) * math.sin(se) + np.cos(e) * math.cos(se) * np.cos(a - sa), -1, 1)))
    glow = 0.75 * np.exp(-apart / 5) + 0.3 * np.exp(-apart / 22)
    picture += (np.array([255, 249, 228.0]) - picture) * np.clip(glow, 0, 1)[..., None]

    # Clouds lie on a flat layer high above, so they get smaller towards the horizon.
    noise = clouds()
    above = height[:, 0] > 1
    far = 230 / np.tan(np.radians(np.maximum(height[above], 1) + 7))
    x, y = far * np.sin(a), far * np.cos(a)
    here = map_coordinates(noise, [y % 1024, x % 1024], order=1, mode="wrap")
    sunward = map_coordinates(noise, [(y + 9 * math.cos(sa)) % 1024, (x + 9 * math.sin(sa)) % 1024], order=1, mode="wrap")
    cover = smooth(0.55, 1.35, here) * smooth(2, 13, height[above])
    light = np.clip(0.78 + 0.6 * (here - sunward) - 0.1 * np.clip(here - 1.3, 0, 2), 0.35, 1)[..., None]
    tone = np.array([188, 206, 226.0]) + (np.array([255, 255, 253.0]) - np.array([188, 206, 226.0])) * light
    picture[above] += (tone - picture[above]) * (0.94 * cover)[..., None]
    picture += (255 - picture) * (smooth(2.3, 1.9, apart) * 0.95)[..., None]

    # Three rows of wooded hills, paler with distance. Their tops are ragged like trees.
    strip = np.arange(SKY_W)
    for base, wave, rough, color, count in ((4.6, 1.5, 0.12, (158, 192, 196), 3), (3.0, 1.1, 0.3, (126, 170, 122), 5), (1.5, 0.6, 0.5, (98, 150, 78), 7)):
        angle = a[0]
        trees = gaussian_filter(RNG.standard_normal(SKY_W), 14, mode="wrap") * 5 + gaussian_filter(RNG.standard_normal(SKY_W), 4, mode="wrap") * 1.6
        line = base + wave * np.sin(angle * count + base) + wave * 0.5 * np.sin(angle * (count * 2 + 1) + 2) + rough * trees
        inside = smooth(0.1, -0.1, height - line[None, :])
        rows = np.nonzero(height[:, 0] < 9)[0]
        grain = gaussian_filter(RNG.standard_normal((len(rows), SKY_W)), 3, mode="wrap")
        grain = grain / grain.std() * 16 * rough + np.clip((height[rows] - line[None, :]) * 9, -26, 0) * rough
        shade = np.array(color, float) + grain[..., None]
        picture[rows] += (shade - picture[rows]) * inside[rows][..., None]
    write(Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8), "RGB"), "Sky")


# Surfaces that repeat

def sunny(pixels, gamma, tint):
    """The same picture in bright daylight."""
    return np.clip(255 * (np.asarray(pixels, float) / 255) ** gamma * np.array(tint), 0, 255)


def natural(name):
    return np.asarray(Image.open(ART / "Textures" / name).convert("RGB"))


LEAVES = (0.56, (1.02, 1.17, 0.84))


def hedge():
    write(Image.fromarray(sunny(natural("Hedge_Color.jpg"), *LEAVES).astype(np.uint8)), "Hedge")


def path():
    write(Image.fromarray(sunny(natural("Gravel_Color.jpg"), 0.58, (1.08, 1.04, 0.95)).astype(np.uint8)), "Path")


def grass():
    """Only the blades of the photograph are used. The colour is fresh green."""
    light = natural("Grass_Color.jpg").astype(float).mean(axis=2)
    # Even out large brown and green patches, or the lawn would look like tiles.
    light = light - gaussian_filter(light, 40, mode="wrap")
    t = np.clip(0.5 + light / 110, 0, 1)[..., None]
    low, high = np.array([74, 122, 40.0]), np.array([176, 212, 104.0])
    write(Image.fromarray((low + (high - low) * t).astype(np.uint8)), "Grass")


def edging():
    """A row of stones around a flower bed, one metre long: their fronts below, their tops above."""
    ss, w, h = 2, 1024, 256
    rng = np.random.default_rng(12)
    grain = natural("Gravel_Color.jpg").astype(float).mean(axis=2)
    grain = (grain - gaussian_filter(grain, 30, mode="wrap"))[:h, :w] / 160
    image = Image.new("RGB", (w * ss, h * ss), (92, 88, 74))
    draw = ImageDraw.Draw(image)
    ends = [0, 0.19, 0.42, 0.6, 0.81, 1]
    for a, b in zip(ends, ends[1:]):
        tone = mix((206, 194, 170), (178, 172, 160), rng.random())
        box = [(a * w + 5) * ss, 5 * ss, (b * w - 5) * ss, (h - 1) * ss]
        draw.rounded_rectangle(box, 22 * ss, fill=mix(tone, (120, 112, 100), 0.35))
        draw.rounded_rectangle([box[0] + 9 * ss, box[1] + 9 * ss, box[2] - 9 * ss, 0.585 * h * ss], 16 * ss, fill=tone)  # The top gets more light.
    pixels = np.asarray(image.resize((w, h), Image.LANCZOS), float) * (1 + grain[..., None])
    write(Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8)), "Edging")


# Tufts that stand out of the hedge: leaves above, in flower below

def flowers():
    sheet = Image.open(ART / "Textures/Sprigs_Color.png").convert("RGBA")
    cell = 512
    parts = [sheet.crop((x * cell, y * cell, (x + 1) * cell, (y + 1) * cell)) for y in range(2) for x in range(2)]
    out = Image.new("RGBA", (cell * 4, cell * 4))
    done = []
    flip = Image.Transpose.FLIP_LEFT_RIGHT
    plan = [(0, None, False), (1, None, False), (0, None, True), (1, None, True), (2, (250, 142, 176), False), (3, (255, 252, 244), False), (2, (255, 214, 92), True), (3, (190, 160, 244), True)]
    for index, (source, petals, mirrored) in enumerate(plan):
        part = parts[source].transpose(flip) if mirrored else parts[source]
        pixels = np.asarray(part, float)
        rgb, alpha = pixels[..., :3], pixels[..., 3:]
        leaf = sunny(rgb, *LEAVES)
        if petals:
            r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
            bloom = (r > g * 1.7) if source == 2 else (np.minimum(np.minimum(r, g), b) > 105)
            strength = rgb.max(axis=2) / rgb[bloom].max()
            tone = np.array(petals, float) * (0.45 + 0.55 * np.clip(strength, 0, 1))[..., None]
            leaf = np.where(bloom[..., None], tone, leaf)
        picture = Image.fromarray(np.dstack([np.clip(leaf, 0, 255), alpha]).astype(np.uint8), "RGBA")
        done.append(picture)
        out.paste(picture, (index % 4 * cell, index // 4 * cell))
    # Below: grass and meadow flowers that stand on the ground, then foliage of trees and climbing roses.
    for x, bloom in enumerate((None, (255, 255, 250), (236, 92, 96), (150, 126, 232))):
        out.paste(tussock(cell, 60 + x, bloom), (x * cell, 2 * cell))
    for x, blooms in enumerate((None, None, done[4], done[5])):
        out.paste(foliage(cell, 70 + x, done[:4], blooms), (x * cell, 3 * cell))
    write(out, "Flowers")


def tussock(size, seed, bloom):
    """Grass that grows from the lower edge, with small flowers between the blades."""
    rng, ss = np.random.default_rng(seed), 2
    n = size * ss
    image = Image.new("RGBA", (n, n), (96, 140, 58, 0))
    draw = ImageDraw.Draw(image)
    low, high = (70, 112, 40), [(126, 172, 70), (150, 192, 86), (106, 154, 58)]
    count = 110
    for k in range(count):
        depth = k / count  # The first ones stand at the back and are darker.
        middle = rng.normal(0, 0.16)
        foot, tall = 0.5 + np.clip(middle, -0.36, 0.36), rng.uniform(0.42, 0.95) * (1 - 1.1 * abs(middle))
        lean, wide, tip = middle * 0.55 + rng.normal(0, 0.09), rng.uniform(0.006, 0.0125), high[rng.integers(3)]
        tip = mix(low, tip, 0.45 + 0.55 * depth)
        steps = 14
        for i in range(steps):
            a, b = i / steps, (i + 1) / steps
            def at(t):
                return (foot + lean * t * t) * n, n * (1 - tall * t * (1 - 0.12 * abs(lean) * t))
            (xa, ya), (xb, yb), wa, wb = at(a), at(b), wide * n * (1 - a ** 2), wide * n * (1 - b ** 2)
            draw.polygon([(xa - wa, ya + 1), (xa + wa, ya + 1), (xb + wb, yb), (xb - wb, yb)], fill=mix(mix(low, (40, 66, 28), 0.4), tip, 0.15 + 0.85 * b) + (255,))
    if bloom:
        for k in range(9):
            x, y, r = n * (0.5 + rng.uniform(-0.3, 0.3)), n * rng.uniform(0.22, 0.6), n * rng.uniform(0.026, 0.038)
            draw.line([(x, y), (x + (0.5 * n - x) * 0.3, n)], fill=(92, 134, 54, 255), width=int(n * 0.006))
            turn, flat = rng.uniform(0, 6.28), rng.uniform(0.6, 0.95)
            petals = 10 if bloom[0] > 250 else 5
            for q in range(petals):
                a = turn + q * 2 * math.pi / petals
                px, py, w = x + math.cos(a) * r, y + math.sin(a) * r * flat, r * (0.42 if petals == 10 else 0.72)
                draw.ellipse([px - w, py - w * flat, px + w, py + w * flat], fill=mix(bloom, (120, 90, 120), 0.12 * (q % 2)) + (255,))
            draw.ellipse([x - r * 0.42, y - r * 0.36, x + r * 0.42, y + r * 0.36], fill=(248, 200, 62, 255) if petals == 10 else mix(bloom, (50, 30, 50), 0.6) + (255,))
    out = image.resize((size, size), Image.LANCZOS)
    out.paste((96, 140, 58, 0), (0, 0, size, 6))
    return out


def foliage(size, seed, sprigs, blooms):
    """Many small sprigs in a loose round clump, dark at the back and sunny in front."""
    rng = np.random.default_rng(seed)
    out = Image.new("RGBA", (size, size), (84, 128, 48, 0))
    count = 70
    for k in range(count + (16 if blooms else 0)):
        flower = k >= count
        part = blooms if flower else sprigs[rng.integers(len(sprigs))]
        small = int(size * (rng.uniform(0.2, 0.3) if flower else rng.uniform(0.24, 0.36)))
        part = part.resize((small, small), Image.LANCZOS).rotate(rng.uniform(0, 360), Image.Resampling.BICUBIC)
        a, r = rng.uniform(0, 2 * math.pi), size * (0.33 if not flower else 0.27) * math.sqrt(rng.random())
        x, y = size / 2 + math.cos(a) * r, size / 2 + math.sin(a) * r
        pixels = np.asarray(part, float).copy()
        light = 1.0 if flower else (0.5 + 0.5 * k / count) * (1.1 - 0.25 * y / size)
        pixels[..., :3] = np.clip(pixels[..., :3] * light, 0, 255)
        out.alpha_composite(Image.fromarray(pixels.astype(np.uint8), "RGBA"), (int(np.clip(x - small / 2, 4, size - small - 4)), int(np.clip(y - small / 2, 4, size - small - 4))))
    return out


# Paint

def splat_alpha(size, seed, drops=9):
    rng = np.random.default_rng(seed)
    ss = 3
    image = Image.new("L", (size * ss, size * ss))
    draw = ImageDraw.Draw(image)
    c, r = size * ss / 2, size * ss * 0.24

    def disc(x, y, radius):
        draw.ellipse([x - radius, y - radius, x + radius, y + radius], fill=255)
    disc(c, c, r * 1.12)
    for k in range(drops):
        angle = (k + rng.uniform(-0.25, 0.25)) * 2 * math.pi / drops
        far, end = r * rng.uniform(1.25, 1.72), r * rng.uniform(0.16, 0.34)
        for t in np.linspace(0, 1, 40):  # An arm that is thin in the middle and round at its end.
            disc(c + math.cos(angle) * far * t, c + math.sin(angle) * far * t, end * (1.55 - 1.0 * math.sin(min(1, t * 1.15) * math.pi) * 0.75 - 0.55 * t))
        disc(c + math.cos(angle) * far, c + math.sin(angle) * far, end)
        if k % 2 == 0:
            away = min(r * rng.uniform(1.85, 1.98), size * ss * 0.46)
            disc(c + math.cos(angle + 0.12) * away, c + math.sin(angle + 0.12) * away, r * rng.uniform(0.07, 0.13))
    return image.filter(ImageFilter.GaussianBlur(ss * 1.6)).point(lambda p: max(0, min(255, (p - 96) * 4))).resize((size, size), Image.LANCZOS)


def spatter(size, seed):
    """Thin paint that hit leaves at speed: a ragged middle that breaks up outwards, with torn streaks and fine drops."""
    rng = np.random.default_rng(seed)
    def noise(step):
        layer = gaussian_filter(rng.standard_normal((size, size)), step, mode="wrap")
        return layer / layer.std()
    y, x = (np.mgrid[0:size, 0:size] - size / 2 + 0.5) / (size / 2)
    r, a = np.hypot(x, y), np.arctan2(y, x)
    # How far the paint was thrown in each direction: mostly a little, in some directions a lot.
    turns = 720
    throw = gaussian_filter(rng.standard_normal(turns), 5, mode="wrap")
    throw = np.maximum(throw / throw.std(), 0) ** 1.6 * 0.085
    fine = gaussian_filter(rng.standard_normal(turns), 1.6, mode="wrap")
    throw += np.maximum(fine / fine.std() - 0.6, 0) * 0.05
    # The middle is one flat pool. The streaks only begin near its edge.
    reach = 0.36 + throw[((a / (2 * math.pi) + 0.5) * turns).astype(int) % turns] * smooth(0.2, 0.4, r)
    thick = (reach - r) / 0.16 + 0.42 * noise(13) + 0.3 * noise(5) + 0.14 * noise(2)

    ss = 3
    image = Image.new("L", (size * ss, size * ss))
    draw = ImageDraw.Draw(image)
    half = size * ss / 2
    for _ in range(170):
        t, away = rng.uniform(0, 2 * math.pi), 0.36 + 0.56 * rng.random() ** 1.7
        width = half * 0.0045 * (1 + rng.pareto(2.2))
        width = min(width, half * 0.032)
        length = width * rng.uniform(1, 2.6) # Drops fly outwards, so they land as short dashes.
        c, d = np.array([math.cos(t), math.sin(t)]), np.array([-math.sin(t), math.cos(t)])
        middle = half + c * away * half
        draw.polygon([tuple(middle + c * length * math.cos(q) + d * width * math.sin(q)) for q in np.linspace(0, 2 * math.pi, 14, endpoint=False)], fill=255)
    drops = np.asarray(image.resize((size, size), Image.LANCZOS), float) / 255
    cover = np.maximum(smooth(-0.1, 0.12, thick), drops)
    cover *= smooth(1.0, 0.95, r)
    # Thinner paint lets the leaves show through.
    body = 0.7 + 0.27 * smooth(0.1, 1.5, thick + 0.25 * noise(7))
    return cover * np.maximum(body, drops * 0.85), np.clip(thick, 0, 2.2)


def splats():
    for i, seed in enumerate((3, 8, 15, 21)):
        alpha, thick = spatter(512, seed)
        surface = gaussian_filter(thick, 2.2)
        light = np.roll(surface, 2, 0) - np.roll(surface, -2, 0)
        shade = np.clip(0.84 + 0.05 * np.minimum(surface, 1.5) - 0.42 * light, 0.55, 1)
        grey = (shade * 255).astype(np.uint8)
        write(Image.fromarray(np.dstack([grey, grey, grey, (alpha * 255).astype(np.uint8)]), "RGBA"), f"Splat{i + 1}")


# Menus and the app

def menu_shapes():
    size, ss = 96, 8

    def box(inset, radius=30):
        image = Image.new("L", (size * ss, size * ss))
        ImageDraw.Draw(image).rounded_rectangle([inset * ss, inset * ss, (size - inset) * ss - 1, (size - inset) * ss - 1], (radius - inset) * ss, fill=255)
        return np.asarray(image.resize((size, size), Image.LANCZOS), float)

    def white(alpha, name):
        alpha = np.clip(alpha, 0, 255).astype(np.uint8)
        write(Image.fromarray(np.dstack([np.full_like(alpha, 255)] * 3 + [alpha]), "RGBA"), name, ART / "Menu")
    white(box(1), "Panel")
    white(box(1) - box(5), "PanelEdge")
    image = Image.new("L", (2000, 160))
    draw = ImageDraw.Draw(image)
    for i in range(10):
        draw.rounded_rectangle([i * 200 + 18, 4, i * 200 + 182, 155], 60, fill=255)
    white(np.asarray(image.resize((1000, 80), Image.LANCZOS), float), "Pips")


def icon():
    size = 512
    image = Image.new("RGBA", (size * 2, size * 2), (120, 210, 255, 255))
    draw = ImageDraw.Draw(image)
    for i, (x, y, r, color) in enumerate(((190, 200, 330, (255, 214, 64)), (860, 260, 300, (255, 120, 176)), (200, 860, 320, (126, 220, 120)), (850, 850, 310, (255, 150, 60)))):
        mark = splat_alpha(r, 30 + i).resize((r * 2, r * 2), Image.LANCZOS)
        image.paste(Image.new("RGBA", mark.size, color + (255,)), (x - r, y - r), mark)
    def shape(points, color, line=30):
        draw.polygon(points, fill=color)
        draw.line(list(points) + [points[0], points[1]], fill=INK, width=line, joint="curve")

    def ring(x, y, rx, ry, start=0, end=360):
        return [(x + rx * math.cos(math.radians(a)), y + ry * math.sin(math.radians(a))) for a in np.linspace(start, end, 90)]
    for tail in (((780, 420), (985, 330), (1000, 440), (800, 510)), ((770, 450), (960, 560), (900, 660), (740, 520))):
        shape(tail, BANDS[2])
    shape(ring(500, 600, 340, 320), CLOTH)
    look = face(0, "happy").resize((620, 330), Image.LANCZOS)
    image.alpha_composite(look, (190, 480))
    band = curve([(150, 430), (300, 372), (500, 352), (700, 372), (850, 430)]) + curve([(846, 556), (700, 520), (500, 508), (300, 520), (154, 556)])
    shape(band, BANDS[2])
    shape(curve([(142, 432), (128, 390), (210, 250), (360, 140), (520, 110), (690, 150), (820, 262), (884, 388), (858, 432)]) + curve([(700, 380), (500, 360), (300, 380)]), CLOTH)
    draw.ellipse([330, 190, 450, 240], fill=CLOTH_LIGHT)
    draw.ellipse([270, 246, 310, 276], fill=CLOTH_LIGHT)
    shape(curve([(330, 398), (420, 384), (500, 380), (580, 384), (670, 398)]) + curve([(670, 492), (580, 480), (500, 476), (420, 480), (330, 492)]), (206, 214, 228), 20)
    mark = splat_alpha(50, 7).resize((100, 100), Image.LANCZOS)
    image.paste(Image.new("RGBA", mark.size, INK + (255,)), (450, 380), mark)
    write(image.resize((size, size), Image.LANCZOS).convert("RGB"), "AppIcon")


def heart():
    """A speech bubble with a heart, for a ninja that is having fun."""
    image = Image.new("RGBA", (1024, 1024), (255, 255, 255, 0))
    draw = ImageDraw.Draw(image)
    for grow, color in ((34, INK + (255,)), (0, (255, 255, 255, 255))):
        draw.ellipse([140 - grow, 90 - grow, 900 + grow, 850 + grow], fill=color)
        draw.polygon([(250 - grow, 700), (190 - grow * 1.3, 960 + grow), (460 + grow, 800)], fill=color)
    points = []
    for a in np.linspace(0, 2 * math.pi, 120):
        points.append((520 + 15.5 * 16 * math.sin(a) ** 3, 450 - 15.5 * (13 * math.cos(a) - 5 * math.cos(2 * a) - 2 * math.cos(3 * a) - math.cos(4 * a))))
    draw.polygon(points, fill=(244, 92, 108, 255))
    write(image.resize((256, 256), Image.LANCZOS), "Heart")


if __name__ == "__main__":
    every = {f.__name__: f for f in (faces, sky, hedge, path, grass, edging, flowers, splats, menu_shapes, icon, heart)}
    for name in sys.argv[1:] or every:
        every[name]()
        print("drew", name)
