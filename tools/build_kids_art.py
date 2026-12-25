"""Draws the cartoon pictures: ninja faces, sky, hedge, path, flowers, paint splats, the app icon and rounded menu shapes.

Everything is made from shapes here, so nothing is borrowed. Run from the repository root:

    python tools/build_kids_art.py [name ...]
"""
import math
import sys
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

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


def sky():
    u = (np.arange(SKY_W) + 0.5) / SKY_W
    v = 1 - (np.arange(SKY_H) + 0.5) / SKY_H
    # Unity's panorama: u = 0.5 - atan2(z, x) / 2 pi, and up is v = 1.
    azimuth = np.degrees(np.pi / 2 - (0.5 - u) * 2 * np.pi)[None, :]
    height = (v * 180 - 90)[:, None]
    up = np.clip(height / 90, 0, 1)
    low, high = np.array([190, 236, 255.0]), np.array([38, 142, 250.0])
    t = np.clip(up / 0.75, 0, 1)[..., None] ** 0.75
    picture = np.broadcast_to(low + (high - low) * t, (SKY_H, SKY_W, 3)).copy()

    def around(az, el, reach):
        """Columns and rows near a point, with their distance from it in degrees."""
        rows = np.nonzero(np.abs(height[:, 0] - el) < reach)[0]
        da = (azimuth[0] - az + 180) % 360 - 180
        wide = reach / max(0.2, math.cos(math.radians(min(80, abs(el) + reach))))
        cols = np.nonzero(np.abs(da) < wide)[0]
        x = da[cols][None, :] * np.cos(np.radians(height[rows]))
        return rows, cols, x, height[rows] - el

    def paint(rows, cols, alpha, color):
        area = picture[rows[0]:rows[-1] + 1][:, cols]
        alpha = np.broadcast_to(alpha, area.shape[:2])[..., None]
        picture[rows[0]:rows[-1] + 1, cols] = area + (np.asarray(color, float) - area) * alpha

    # A rainbow opposite the sun.
    rows, cols, x, y = around(SUN[0] + 180, -9, 46)
    d = np.hypot(x, y)
    for i, color in enumerate(((255, 88, 96), (255, 158, 66), (255, 222, 80), (112, 214, 116), (74, 178, 255), (160, 122, 240))):
        outer = 42 - i * 1.7
        paint(rows, cols, 0.62 * smooth(outer + 0.12, outer - 0.12, d) * smooth(outer - 1.82, outer - 1.58, d) * smooth(-9, 2, y), color)

    # The smiling sun.
    rows, cols, x, y = around(*SUN, 22)
    d, angle = np.hypot(x, y), np.arctan2(y, x)
    paint(rows, cols, 0.55 * smooth(20, 6, d), (255, 246, 190))
    paint(rows, cols, smooth(0.15, -0.15, d - (9.6 + 1.7 * np.cos(angle * 12))), (255, 196, 40))
    paint(rows, cols, smooth(0.12, -0.12, d - 7.6), (255, 222, 74))
    for side in (-1, 1):
        e = np.hypot((x - side * 2.5) / 0.95, (y - 1.2) / 1.35)
        paint(rows, cols, smooth(1.12, 0.92, e), (92, 58, 44))
        paint(rows, cols, smooth(0.42, 0.28, np.hypot(x - side * 2.5 + 0.28, y - 1.75)), (255, 255, 255))
        paint(rows, cols, 0.7 * smooth(1.25, 0.7, np.hypot((x - side * 4.6) / 1.25, y + 1.0)), (255, 150, 96))
    smile = np.abs(np.hypot(x, (y + 0.6) * 1.05) - 3.1)
    paint(rows, cols, smooth(0.42, 0.22, smile) * smooth(-1.7, -2.0, y), (92, 58, 44))

    # Puffy clouds: a row of balls on a flat bottom.
    for i in range(17):
        az = i * 360 / 17 + RNG.uniform(-7, 7)
        el = [15, 34, 22, 50, 27][i % 5] + RNG.uniform(-3, 3)
        size = RNG.uniform(5.5, 9)
        if abs((az - SUN[0] + 180) % 360 - 180) < 27 and abs(el - SUN[1]) < 22:
            continue
        rows, cols, x, y = around(az, el, size * 2.4)
        balls = [(k * size * 0.52, size * (0.22 + 0.34 * math.cos(k * 0.62) + RNG.uniform(-0.05, 0.08)), size * (0.62 - 0.1 * abs(k) + RNG.uniform(-0.04, 0.05))) for k in range(-2, 3)]
        inside = np.max([r - np.hypot(x - bx, y - by) for bx, by, r in balls], axis=0)
        inside = np.minimum(inside, y + size * 0.24)
        body = smooth(-0.08, 0.1, inside)
        shade = np.max([r - np.hypot(x - bx + 0.12 * size, y - by - 0.16 * size) for bx, by, r in balls], axis=0)
        paint(rows, cols, body, (206, 230, 255))
        paint(rows, cols, body * smooth(-0.05, 0.12, shade), (255, 255, 255))

    # Round hills and trees at the horizon.
    a = np.radians(azimuth[0])
    for base, wave, color, count in ((5.2, 1.6, (150, 222, 158), 5), (3.0, 1.3, (118, 206, 116), 8)):
        line = base + wave * np.sin(a * count + base) + wave * 0.5 * np.sin(a * (count * 2 + 1) + 2)
        cover = smooth(0.08, -0.08, height - line[None, :])
        picture += (np.array(color, float) - picture) * cover[..., None]
        for k in range(26 if count == 5 else 34):
            az, r = RNG.uniform(0, 360), RNG.uniform(0.9, 1.7)
            foot = float(np.interp(az % 360, np.sort(azimuth[0] % 360), line[np.argsort(azimuth[0] % 360)]))
            rows, cols, x, y = around(az, foot + r * 1.1, r * 2.6)
            tree = mix(color, (60, 160, 96), 0.55)
            paint(rows, cols, smooth(0.16, 0.08, np.abs(x)) * (y < 0), (170, 120, 84))
            paint(rows, cols, smooth(0.07, -0.07, np.hypot(x, y) - r), tree)
            paint(rows, cols, 0.5 * smooth(0.07, -0.07, np.hypot(x + r * 0.28, y - r * 0.3) - r * 0.5), mix(tree, (255, 255, 200), 0.45))
    write(Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8), "RGB"), "Sky")


# Patterns that repeat

def tile(size, base, stamp, count, gap, ss=2):
    """Drops stamps on a tile so that they run over its edges and keep some distance."""
    big = size * ss
    image = Image.new("RGB", (big, big), base)
    draw = ImageDraw.Draw(image)
    placed = []
    for _ in range(count * 60):
        if len(placed) == count:
            break
        x, y = RNG.uniform(0, size, 2)
        if any(math.hypot((x - a + size / 2) % size - size / 2, (y - b + size / 2) % size - size / 2) < gap for a, b in placed):
            continue
        placed.append((x, y))
        seed = RNG.integers(1 << 30)
        for ox in (-size, 0, size):
            for oy in (-size, 0, size):
                stamp(draw, x + ox, y + oy, np.random.default_rng(seed), ss)
    return image.resize((size, size), Image.LANCZOS)


def turned(points, x, y, angle, ss):
    c, s = math.cos(angle), math.sin(angle)
    return [((x + px * c - py * s) * ss, (y + px * s + py * c) * ss) for px, py in points]


def hedge():
    base, light, dark = (158, 218, 104), (182, 232, 128), (136, 202, 90)

    def leaf(draw, x, y, rng, ss):
        size, angle = rng.uniform(20, 30), rng.uniform(0, 2 * math.pi)
        half = [(size * math.sin(t) * 0.45, -size * math.cos(t)) for t in np.linspace(0, math.pi, 14)]
        outline = half + [(-px, py) for px, py in reversed(half)]
        draw.polygon(turned(outline, x, y, angle, ss), fill=light if rng.random() < 0.5 else dark)
    write(tile(512, base, leaf, 74, 44), "Hedge")


def path():
    base = (255, 231, 178)

    def stone(draw, x, y, rng, ss):
        r = rng.uniform(16, 46)
        a, b, c = rng.uniform(0, 6.28, 3)
        outline = [(r * (1 + 0.1 * math.sin(2 * t + a) + 0.05 * math.sin(3 * t + b)) * math.cos(t) * 1.18, r * (1 + 0.1 * math.sin(2 * t + a) + 0.05 * math.sin(3 * t + b)) * math.sin(t)) for t in np.linspace(0, 6.28, 40)]
        color = [(250, 214, 150), (255, 240, 204), (247, 206, 158)][rng.integers(3)]
        draw.polygon(turned(outline, x, y, c, ss), fill=color)
    write(tile(1024, base, stone, 78, 98), "Path")


# Things that stand out of the hedge: leaves above, flowers below

def flowers():
    size, ss = 256, 4
    sheet = Image.new("RGBA", (size * 4, size * 2), (120, 196, 84, 0))
    for index in range(8):
        cell = Image.new("RGBA", (size * ss, size * ss), (120, 196, 84, 0))
        draw = ImageDraw.Draw(cell)
        middle = size / 2

        def petal(angle, near, far, width, color):
            points = [(width * math.sin(t), near + (far - near) * (0.5 - 0.5 * math.cos(t))) for t in np.linspace(0, math.pi, 16)]
            outline = points + [(-px, py) for px, py in reversed(points)]
            draw.polygon(turned(outline, middle, middle, angle, ss), fill=color)

        def dot(r, color, x=0.0, y=0.0):
            draw.ellipse([(middle + x - r) * ss, (middle + y - r) * ss, (middle + x + r) * ss, (middle + y + r) * ss], fill=color)

        if index < 4:
            count = 5 + index
            for k in range(count):
                petal(k * 2 * math.pi / count + index, 6, 112 - 14 * (k % 2), 27, [(126, 202, 82), (176, 230, 118), (148, 216, 96)][(k + index) % 3])
        else:
            petals, heart, count = [((255, 255, 255), (255, 200, 44), 9), ((255, 116, 170), (255, 236, 120), 6), ((255, 210, 60), (240, 130, 50), 8), ((172, 132, 255), (255, 236, 120), 5)][index - 4]
            for k in range(count):
                petal(k * 2 * math.pi / count, 10, 116, 34 if count > 6 else 48, mix(petals, NAVY, 0.16))
            for k in range(count):
                petal(k * 2 * math.pi / count, 14, 108, 28 if count > 6 else 42, petals)
            dot(32, mix(heart, (190, 90, 20), 0.35))
            dot(28, heart)
            dot(8, (255, 255, 255), -9, -9)
        sheet.paste(cell.resize((size, size), Image.LANCZOS), (index % 4 * size, index // 4 * size))
    write(sheet, "Flowers")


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


def splats():
    for i, (seed, drops) in enumerate(((3, 9), (8, 11), (15, 8), (21, 10))):
        alpha = splat_alpha(256, seed, drops)
        # White with a soft shine at the top left and a darker rim at the bottom right, so any colour looks wet.
        a = np.asarray(alpha, float) / 255
        soft = np.asarray(alpha.filter(ImageFilter.GaussianBlur(7)), float) / 255
        light = np.roll(soft, (5, 5), (0, 1)) - np.roll(soft, (-5, -5), (0, 1))
        shade = np.clip(0.93 - 0.55 * np.clip(-light, 0, 1) + 0.5 * np.clip(light, 0, 1), 0.7, 1)
        grey = (shade * 255).astype(np.uint8)
        write(Image.fromarray(np.dstack([grey, grey, grey, (a * 255).astype(np.uint8)]), "RGBA"), f"Splat{i + 1}")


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
    every = {f.__name__: f for f in (faces, sky, hedge, path, flowers, splats, menu_shapes, icon, heart)}
    for name in sys.argv[1:] or every:
        every[name]()
        print("drew", name)
