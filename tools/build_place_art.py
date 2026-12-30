"""Makes the pictures of the six places from CC0 photographs: surfaces with their relief, leaves, flowers, the sky and what stands on the horizon.

The photographs come from Poly Haven and ambientCG (see docs/third-party-assets.md). They are downloaded once into tools/cache,
which is not part of the repository. Run from the repository root:

    python tools/build_place_art.py [name ...]
"""
import io
import json
import math
import sys
import urllib.request
import zipfile
from concurrent.futures import ProcessPoolExecutor
from functools import lru_cache
from pathlib import Path

import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy.ndimage import binary_dilation, gaussian_filter, label

ROOT = Path(__file__).resolve().parent.parent
OUT = ROOT / "NightHawkKiller/Assets/NightHawkKiller/Art/Kids"
CACHE = ROOT / "tools/cache"
Image.MAX_IMAGE_PIXELS = 300_000_000


# The photographs

def download(url):
    return urllib.request.urlopen(urllib.request.Request(url, headers={"User-Agent": "Mozilla/5.0"}), timeout=120).read()


def cached(name, make):
    path = CACHE / name
    if not path.exists():
        path.parent.mkdir(parents=True, exist_ok=True)
        data = make()
        path.write_bytes(data)
    return path


def haven(asset, picture):
    """A one-kilopixel picture of a Poly Haven asset, such as its colour (Diffuse) or its relief (nor_gl)."""
    def fetch():
        sizes = json.loads(download("https://api.polyhaven.com/files/" + asset))[picture]["1k"]
        return download(sizes["jpg" if "jpg" in sizes else "png"]["url"])
    return Image.open(cached(f"{asset}_{picture}.img", fetch))


def leafset(number, part):
    """A sheet of photographed leaves from ambientCG. The part is Color or Opacity."""
    def fetch():
        archive = zipfile.ZipFile(io.BytesIO(download(f"https://ambientcg.com/get?file=LeafSet{number:03}_1K-JPG.zip")))
        return archive.read(f"LeafSet{number:03}_1K-JPG_{part}.jpg")
    return Image.open(cached(f"leafset{number:03}_{part}.jpg", fetch))


# Helpers

def smooth(low, high, value):
    t = np.clip((value - low) / (high - low), 0, 1)
    return t * t * (3 - 2 * t)


def write(pixels, name, quality=93):
    image = pixels if isinstance(pixels, Image.Image) else Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8))
    if image.mode == "RGBA":
        image.save(OUT / f"{name}.png", optimize=True)
    else:
        image.convert("RGB").save(OUT / f"{name}.jpg", quality=quality, subsampling=0)


def grade(pixels, gamma=1.0, tint=(1, 1, 1), color=1.0):
    """Brighter, tinted, and with more or less colour."""
    p = 255 * np.clip(np.asarray(pixels, float) / 255, 0, 1) ** gamma
    grey = p.mean(axis=-1, keepdims=True)
    return np.clip((grey + (p - grey) * color) * np.array(tint), 0, 255)


def relief(height, strength):
    """The relief picture of a surface that repeats, from its height."""
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(dx)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 127.5 + 127.5


def even(pixels, radius=90, share=0.7):
    """Takes out large bright and dark patches, which would show that a surface repeats."""
    grey = pixels.mean(axis=2)
    wide = gaussian_filter(grey, radius, mode="wrap")
    return pixels * (1 + share * (grey.mean() / np.maximum(wide, 1) - 1))[..., None]


# Surfaces: the photograph, the light missing in its gaps, and its relief

SURFACES = {
    "Path": ("gravel_floor_02", 0.72, (1.06, 1.0, 0.9), 1.0),
    "CourtyardWall": ("white_plaster_rough_01", 0.3, (1.06, 1.05, 1.03), 0.4),
    "GreyBrick": ("red_brick_03", 0.72, (0.98, 1.02, 1.06), 0.08),
    "GreyTiles": ("clay_roof_tiles_02", 0.78, (0.9, 0.97, 1.04), 0.1),
    "Pavers": ("stone_pavers", 0.5, (1.04, 1.02, 0.97), 0.45),
    "Plaster": ("red_plaster_weathered", 0.34, (1.0, 1.0, 1.0), 0.0),
    "Sandstone": ("red_sandstone_pavement", 0.5, (1.08, 0.99, 0.88), 0.85),
    "RedBrick": ("red_brick_03", 0.74, (1.1, 0.96, 0.9), 1.05),
    "Asphalt": ("asphalt_02", 0.72, (1.0, 1.0, 1.03), 0.4),
    "Sidewalk": ("concrete_pavement_02", 0.6, (1.04, 1.03, 1.0), 0.5),
    "Shingles": ("roof_slates_02", 0.8, (0.98, 0.96, 0.98), 0.4),
    "Boards": ("raw_plank_wall", 0.62, (1.08, 0.98, 0.86), 1.0),
    "JungleFloor": ("forest_ground_04", 0.62, (1.08, 0.98, 0.84), 1.05),
    "Moss": ("brown_mud_leaves_01", 0.62, (0.9, 1.12, 0.72), 1.25),
    "Rock": ("rock_face_03", 0.66, (1.0, 1.01, 1.04), 0.45),
    "Trail": ("rocky_trail", 0.64, (1.04, 1.0, 0.94), 0.7),
    "Bark": ("bark_brown_02", 0.62, (1.05, 1.0, 0.92), 0.8),
}


def surface(name):
    asset, gamma, tint, color = SURFACES[name]
    pixels = np.asarray(haven(asset, "Diffuse").convert("RGB"), float)
    gaps = np.asarray(haven(asset, "AO").convert("L").resize(pixels.shape[1::-1]), float)[..., None] / 255
    write(even(grade(pixels * (0.35 + 0.65 * gaps), gamma, tint, color)), name)
    write(haven(asset, "nor_gl").convert("RGB"), name + "Relief", 90)


def siding():
    """White painted boards, one above the other, as on many American houses."""
    n, boards = 1024, 8
    y = (np.arange(n) / n * boards)[:, None]
    down = y % 1
    grain = gaussian_filter(np.random.default_rng(5).standard_normal((n, n)), (1.2, 26), mode="wrap")
    grain /= grain.std()
    tone = 236 + 5 * grain - 70 * np.exp(-down / 0.035) - 30 * np.exp(-down / 0.12)
    seams = np.zeros((n, n))
    for b in range(boards):
        x = int((b * 0.381 % 1) * n)
        seams[int(b * n / boards):int((b + 1) * n / boards), x:x + 3] = 60
    write(np.dstack([tone - seams, tone - seams, (tone - seams) * 0.985]), "Siding")
    write(relief(np.broadcast_to(-down * 14.0, (n, n)) * 1.0 + 0.25 * grain - seams / 20, 0.55), "SidingRelief", 90)


# Leaves and flowers, cut out of the photographs

def cut(colour, opacity, box):
    """The largest piece inside a box, which is given as shares of the width and height. Clear around it."""
    w, h = colour.size
    area = tuple(int(v * s) for v, s in zip(box, (w, h, w, h)))
    rgb = np.asarray(colour.convert("RGB").crop(area), float)
    alpha = np.asarray(opacity.convert("L").resize((w, h)).crop(area), float)
    parts, count = label(alpha > 110)
    if count == 0:
        raise ValueError("nothing in the box")
    keep = parts == 1 + np.argmax(np.bincount(parts.ravel())[1:])
    alpha = np.where(binary_dilation(keep, iterations=2), alpha, 0)
    ys, xs = np.nonzero(alpha > 60)
    piece = np.dstack([rgb, alpha])[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    return Image.fromarray(piece.astype(np.uint8), "RGBA")


def pieces(colour, opacity, least=0.004):
    """Every separate piece on a clean sheet, large ones only."""
    alpha = np.asarray(opacity.convert("L").resize(colour.size)) > 110
    parts, count = label(alpha)
    sizes = np.bincount(parts.ravel())
    w, h = colour.size
    out = []
    for i in range(1, count + 1):
        if sizes[i] < least * alpha.size:
            continue
        ys, xs = np.nonzero(parts == i)
        out.append(cut(colour, opacity, (max(0, xs.min() - 2) / w, max(0, ys.min() - 2) / h, min(w, xs.max() + 3) / w, min(h, ys.max() + 3) / h)))
    return out


def upright(part):
    """The stem below: a leaf is wider near its stem, and lies along its longest side."""
    if part.width > part.height:
        part = part.rotate(90, expand=True)
    rows = (np.asarray(part)[..., 3] > 110).sum(axis=1)
    weight = (rows * np.arange(len(rows))).sum() / max(1, rows.sum()) / len(rows)
    return part if weight > 0.5 else part.rotate(180)


def tinted(part, gamma=0.7, tint=(1, 1, 1), color=1.1):
    pixels = np.asarray(part, float)
    return Image.fromarray(np.dstack([grade(pixels[..., :3], gamma, tint, color), pixels[..., 3]]).astype(np.uint8), "RGBA")


def recoloured(part, petal, keep=None):
    """A flower in another colour. Its middle, where it is yellow, may stay as it is."""
    pixels = np.asarray(part, float)
    light = pixels[..., :3].max(axis=2, keepdims=True)
    light = light / np.percentile(light[pixels[..., 3] > 200], 90)
    new = np.clip(np.array(petal, float) * np.clip(light, 0, 1.06), 0, 255)
    if keep:
        h, w = pixels.shape[:2]
        y, x = np.mgrid[0:h, 0:w]
        middle = np.hypot((x - w / 2) / w, (y - h / 2) / h) < keep
        new = np.where(middle[..., None], pixels[..., :3], new)
    return Image.fromarray(np.dstack([new, pixels[..., 3]]).astype(np.uint8), "RGBA")


@lru_cache(None)
def plants():
    """All the cut out pieces, stems below, in daylight."""
    def sheet(number):
        return [upright(p) for p in pieces(leafset(number, "Color"), leafset(number, "Opacity"))]

    def photo(asset, colour="Diffuse", opacity="Alpha"):
        return haven(asset, colour), haven(asset, opacity)
    p = {
        "elm": [tinted(x, 0.95, (0.86, 0.96, 0.78), 0.85) for x in sheet(24)],
        "oak": [tinted(x, 1.35, (0.74, 0.92, 0.7), 0.85) for x in sheet(16)],
        "heart": [tinted(x, 1.2, (0.74, 0.9, 0.72), 0.8) for x in sheet(23)],
        "ivy": [tinted(x, 1.05, (0.74, 0.92, 0.7), 0.85) for x in sheet(29)[:4]],
        "fir": [tinted(x, 0.8, (0.92, 1.03, 0.82), 1.0) for x in sheet(19)],
    }
    colour, opacity = photo("anthurium_botany_01")
    p["tropic"] = [tinted(upright(x), 0.62, (0.95, 1.06, 0.72), 1.25) for x in pieces(colour, opacity, 0.012)]
    colour, opacity = photo("calathea_orbifolia_01")
    p["round"] = [tinted(cut(colour, opacity, b), 0.66, (0.94, 1.06, 0.78), 1.15) for b in ((.02, 0, .44, .47), (.44, 0, .89, .47), (.02, .5, .44, .97), (.44, .5, .89, .945))]
    colour, opacity = photo("fern_02")
    p["fern"] = [tinted(cut(colour, opacity, b), 0.62, (0.98, 1.06, 0.72), 1.15) for b in ((.08, .1, .26, .97), (.3, 0, .47, .8), (.51, 0, .68, .5), (.5, .5, .66, 1), (.71, .1, .86, .9))]
    colour, opacity = photo("jacaranda_tree", "leaves_diff", "leaves_alpha")
    p["feather"] = [tinted(cut(colour, opacity, b).rotate(90 if b[0] < .2 and b[1] < .2 else -90, expand=True), 0.72, (0.96, 1.05, 0.72), 1.2) for b in ((.15, 0, 1, .48), (.24, .57, 1, 1))]
    colour, opacity = photo("periwinkle_plant", "Diffuse", "opacity")
    p["pink"] = tinted(cut(colour, opacity, (.28, .23, .54, .5)), 0.85, (1, 1, 1), 1.0)
    colour, opacity = photo("flower_ursinia")
    p["star"] = tinted(cut(colour, opacity, (.46, .2, .79, .5)), 0.85)
    colour, opacity = photo("celandine_01")
    p["yellow"] = tinted(cut(colour, opacity, (.27, .73, .41, .88)), 0.85)
    colour, opacity = photo("grass_medium_01")
    p["grass"] = [tinted(cut(colour, opacity, b), 0.5, (0.98, 1.06, 0.62), 1.25) for b in ((.18, .73, .5, .88), (.57, .74, .78, .86), (.0, .86, .2, .985), (.23, .86, .5, .985), (.58, .87, .79, .985))]
    colour, opacity = photo("grass_medium_02")
    p["blade"] = [tinted(cut(colour, opacity, b), 0.72, (0.94, 1.06, 0.66), 1.25) for b in ((.0, .0, .13, .97), (.32, .2, .43, .75), (.88, .1, 1, .99))]
    return p


def scaled(part, longest, turn=0.0, squeeze=1.0, light=1.0):
    s = longest / max(part.size)
    part = part.resize((max(2, int(part.width * s * squeeze)), max(2, int(part.height * s))), Image.LANCZOS)
    if light != 1.0:
        pixels = np.asarray(part, float).copy()
        pixels[..., :3] = np.clip(pixels[..., :3] * light, 0, 255)
        part = Image.fromarray(pixels.astype(np.uint8), "RGBA")
    return part.rotate(turn, Image.Resampling.BICUBIC, expand=True) if turn else part


def stamp(out, part, x, y):
    """Puts the middle of a part at a point. What sticks out is cut off."""
    left, top = int(x - part.width / 2), int(y - part.height / 2)
    box = (max(0, -left), max(0, -top), min(part.width, out.width - left), min(part.height, out.height - top))
    if box[2] > box[0] and box[3] > box[1]:
        out.alpha_composite(part.crop(box), (max(0, left), max(0, top)))


def leafy(name, leaves, sizes, count, seed, dark, hang=35):
    """A dense wall of real leaves that repeats at its edges, dark in its depth, and its relief."""
    n, rng = 1024, np.random.default_rng(seed)
    image, height = Image.new("RGBA", (n, n), dark + (255,)), Image.new("L", (n, n), 0)
    for k in range(count):
        t = k / count
        light = (0.3 + 0.75 * t ** 0.8) * rng.uniform(0.86, 1.12)
        # Leaves hang with their tips down and to the side.
        part = scaled(leaves[rng.integers(len(leaves))], rng.uniform(*sizes), 180 + rng.normal(0, hang), rng.uniform(0.62, 1.0), light)
        x, y = rng.uniform(0, n), rng.uniform(0, n)
        alpha = part.getchannel("A")
        slope = np.linspace(-26, 26, part.height)[:, None] * rng.uniform(0.2, 1) + np.linspace(-20, 20, part.width)[None, :] * rng.normal(0, 0.8)
        lift = Image.fromarray(np.clip(40 + 180 * t + slope, 0, 255).astype(np.uint8), "L")
        for ox in (-n, 0, n):
            for oy in (-n, 0, n):
                cx, cy = x + ox, y + oy
                if -80 < cx < n + 80 and -80 < cy < n + 80:
                    stamp(image, part, cx, cy)
                    height.paste(lift, (int(cx - part.width / 2), int(cy - part.height / 2)), alpha)
    h = gaussian_filter(np.asarray(height, float), 1.1, mode="wrap")
    # Leaves throw a soft shade on what lies deeper.
    gap = np.clip((gaussian_filter(h, 9, mode="wrap") - h) / 90, -0.25, 0.5)
    write(even(np.asarray(image.convert("RGB"), float) * (1 - gap)[..., None], 120, 0.6), name)
    write(relief(h, 0.035), name + "Relief", 90)


def hedge():
    leafy("Hedge", plants()["elm"], (34, 52), 7000, 3, (22, 34, 12))


def jungle():
    p = plants()
    leafy("Jungle", p["heart"] * 2 + p["tropic"] * 3 + p["ivy"] + p["round"], (90, 170), 1500, 8, (10, 24, 10), 55)


# The two sheets of plants: four rows of four pictures

CELL = 512


def spray(parts, seed, count, sizes, flowers=(), flower_size=(80, 120), blooms=0, spread=0.3, squeeze=(0.7, 1.0)):
    """A loose bunch whose leaves point outwards, dark at the back and sunny in front."""
    rng = np.random.default_rng(seed)
    out = Image.new("RGBA", (CELL, CELL))
    for k in range(count):
        t = (k + 1) / count
        a, r = rng.uniform(0, 2 * math.pi), CELL * spread * (1 - 0.9 * t ** 1.5) * rng.uniform(0.75, 1.05)
        out_way = -90 - math.degrees(a) + rng.normal(0, 24)
        part = scaled(parts[rng.integers(len(parts))], rng.uniform(*sizes), out_way, rng.uniform(*squeeze), 0.5 + 0.55 * t)
        stamp(out, part, CELL / 2 + math.cos(a) * r, CELL / 2 + math.sin(a) * r)
    for k in range(blooms):
        a, r = rng.uniform(0, 2 * math.pi), CELL * 0.27 * math.sqrt(rng.random())
        stamp(out, scaled(flowers[rng.integers(len(flowers))], rng.uniform(*flower_size), rng.uniform(0, 360), rng.uniform(0.75, 1), rng.uniform(0.86, 1.05)), CELL / 2 + math.cos(a) * r, CELL / 2 + math.sin(a) * r)
    return out


def meadow(seed, flower=None, size=(44, 60), blooms=7):
    """Grass that stands on the lower edge, with a few flowers above it."""
    p, rng = plants(), np.random.default_rng(seed)
    out = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(out)
    for k in range(26):
        t = k / 26
        x = CELL * (0.5 + np.clip(rng.normal(0, 0.15), -0.3, 0.3))
        part = scaled(p["blade"][rng.integers(3)], CELL * rng.uniform(0.45, 0.92) * (1 - abs(x / CELL - 0.5)), (0.5 - x / CELL) * 60 + rng.normal(0, 9), rng.uniform(1.1, 1.7) * (1 if rng.random() < 0.5 else 1), 0.5 + 0.5 * t)
        if rng.random() < 0.5:
            part = part.transpose(Image.Transpose.FLIP_LEFT_RIGHT)
        stamp(out, part, x, CELL + 8 - part.height / 2)
    if flower:
        for k in range(blooms):
            x, y = CELL * rng.uniform(0.2, 0.8), CELL * rng.uniform(0.2, 0.58)
            draw.line([(x, y), ((x + CELL / 2) / 2, CELL * 0.8), (CELL / 2 + (x - CELL / 2) * 0.3, CELL)], fill=(92, 128, 54, 255), width=4, joint="curve")
            stamp(out, scaled(flower, rng.uniform(*size), rng.uniform(0, 360)).resize((int(rng.uniform(*size)), int(rng.uniform(*size) * 0.72)), Image.LANCZOS), x, y)
    for k in range(9):
        part = scaled(p["grass"][rng.integers(len(p["grass"]))], CELL * rng.uniform(0.3, 0.46), 0, 1, 0.7 + 0.4 * k / 9)
        stamp(out, part, CELL * (0.5 + np.clip(rng.normal(0, 0.17), -0.27, 0.27)), CELL + 4 - part.height / 2)
    out.paste((90, 130, 50, 0), (0, 0, CELL, 6))
    return out


def fronds(parts, seed, count, sizes, bend=58):
    """Leaves that rise from one root on the lower edge and lean outwards."""
    rng = np.random.default_rng(seed)
    out = Image.new("RGBA", (CELL, CELL))
    for k in range(count):
        t = k / max(1, count - 1)
        lean = np.linspace(-bend, bend, count)[(k * 3) % count] + rng.normal(0, 5)
        long = CELL * rng.uniform(*sizes) * (1 - 0.25 * abs(lean) / bend)
        part = scaled(parts[rng.integers(len(parts))], long, -lean, rng.uniform(0.85, 1.1), 0.62 + 0.42 * t)
        a = math.radians(lean)
        stamp(out, part, CELL / 2 + math.sin(a) * long * 0.5, CELL + 2 - math.cos(a) * long * 0.5)
    out.paste((60, 110, 40, 0), (0, 0, CELL, 6))
    return out


def branch(parts, seed, pairs, size, stem=(104, 82, 58)):
    """A twig across the picture with leaves on both sides, for pine, bamboo and palm."""
    rng = np.random.default_rng(seed)
    out = Image.new("RGBA", (CELL, CELL))
    draw = ImageDraw.Draw(out)
    draw.line([(CELL / 2, CELL - 8), (CELL / 2, CELL * 0.12)], fill=stem + (255,), width=9)
    for k in range(pairs):
        t = k / (pairs - 1)
        y = CELL * (0.93 - 0.78 * t)
        for side in (-1, 1):
            long = size * CELL * (1 - 0.62 * t) * rng.uniform(0.85, 1.1)
            lean = side * rng.uniform(52, 72) * (1 - 0.45 * t)
            part = scaled(parts[rng.integers(len(parts))], long, -lean, rng.uniform(0.85, 1.05), rng.uniform(0.75, 1.05))
            a = math.radians(lean)
            stamp(out, part, CELL / 2 + math.sin(a) * long * 0.47, y - math.cos(a) * long * 0.47)
    part = scaled(parts[0], size * CELL * 0.5)
    stamp(out, part, CELL / 2, CELL * 0.14 + 10)
    return out


def bled(sheet):
    """Gives the clear parts the colour of the leaves beside them, or their edges would look white from far away."""
    pixels = np.asarray(sheet, float)
    alpha = pixels[..., 3:] / 255
    near, weight = np.zeros_like(pixels[..., :3]), np.zeros_like(alpha)
    for radius in (3, 12, 48):
        blur = [gaussian_filter(pixels[..., i] * alpha[..., 0], radius) for i in range(3)]
        w = gaussian_filter(alpha[..., 0], radius)
        fresh = (weight < 0.02) & (w[..., None] > 0.002)
        near = np.where(fresh, np.dstack(blur) / np.maximum(w, 1e-6)[..., None], near)
        weight = np.where(fresh, w[..., None] + 0.02, weight)
    rgb = np.where(alpha > 0.55, pixels[..., :3], np.where(weight > 0, near, 90))
    return Image.fromarray(np.dstack([np.clip(rgb, 0, 255), pixels[..., 3]]).astype(np.uint8), "RGBA")


def sheet(name, rows):
    out = Image.new("RGBA", (CELL * 4, CELL * 4))
    for y, row in enumerate(rows):
        for x, picture in enumerate(row):
            # A clear rim, so that no picture shines through at the edge of its neighbour. Plants stand on theirs.
            pixels = np.asarray(picture).copy()
            pixels[:5, :, 3] = pixels[:, :5, 3] = pixels[:, -5:, 3] = 0
            if y != 2:
                pixels[-5:, :, 3] = 0
            out.paste(Image.fromarray(pixels, "RGBA"), (x * CELL, y * CELL))
    write(bled(out), name)


def flowers():
    p = plants()
    pink, white = recoloured(p["pink"], (246, 170, 196), 0.08), recoloured(p["star"], (252, 250, 240), 0.13)
    rose, violet, cream = recoloured(p["pink"], (222, 60, 88), 0.06), recoloured(p["pink"], (150, 122, 224), 0.08), recoloured(p["pink"], (255, 244, 214), 0.08)
    elm, oak = p["elm"], p["oak"]
    sheet("Flowers", [
        [spray(elm, 20 + i, 26, (120, 170)) for i in range(4)],
        [spray(elm, 30 + i, 22, (120, 165), [f], (92, 140), 6) for i, f in enumerate((pink, white, rose, cream))],
        [meadow(40), meadow(41, white), meadow(42, p["yellow"], (40, 54), 8), meadow(43, violet, (42, 58), 8)],
        [spray(oak + elm, 50, 70, (90, 150), spread=0.36), spray(oak + elm, 51, 70, (90, 150), spread=0.36),
         spray(elm, 52, 40, (80, 120), [pink, recoloured(p["pink"], (252, 206, 220), 0.06)], (62, 90), 46, 0.34), spray(elm, 53, 40, (80, 120), [cream, white], (60, 88), 42, 0.34)],
    ])


def wild():
    """Plants of the jungle, and the bamboo, palms and pines of the other places."""
    p = plants()
    red, orange, violet = recoloured(p["pink"], (226, 44, 50), 0.07), p["star"], recoloured(p["pink"], (196, 92, 206), 0.07)
    narrow = [scaled(x, 400, 0, 0.42) for x in p["elm"]]
    sheet("Wild", [
        [spray(p["heart"], 60, 16, (190, 260), spread=0.26), spray(p["tropic"], 61, 15, (230, 300), spread=0.25), spray(p["round"], 62, 9, (220, 290), spread=0.24), spray(p["ivy"], 63, 20, (150, 210), spread=0.29)],
        [spray(p["tropic"], 64, 13, (220, 280), [red], (130, 170), 4, 0.25), spray(p["heart"], 65, 15, (180, 240), [orange], (110, 150), 5, 0.26), spray(p["tropic"], 66, 13, (220, 280), [violet], (100, 140), 6, 0.25), spray(p["heart"], 67, 15, (180, 240), [recoloured(p["pink"], (255, 226, 120), 0.07)], (110, 150), 5, 0.26)],
        [fronds(p["fern"], 68, 11, (0.7, 0.95)), fronds(p["fern"], 69, 9, (0.62, 0.9), 70), fronds(p["tropic"], 70, 9, (0.6, 0.85)), fronds(p["round"], 71, 7, (0.42, 0.6), 62)],
        [spray(p["heart"] + p["tropic"], 72, 60, (110, 170), spread=0.36), branch([scaled(x, 400, 0, 0.5) for x in p["blade"][1:2]] + [scaled(p["tropic"][0], 400, 0, 0.34)], 73, 17, 0.52, (120, 132, 66)),
         spray(narrow, 74, 46, (130, 210), spread=0.33, squeeze=(0.8, 1.0)), branch(p["fir"], 75, 9, 0.52)],
    ])


# The sky, as seen all around, and what stands on the horizon. North is east of the middle by a quarter: u = 0.5 + (compass - 90) / 360.

WIDE, PER_DEGREE = 4096, 4096 / 360
SUN = 212  # Where the sun stands in every place, as a compass direction.
LOW, HIGH = -3.0, 33.0  # The heights that a horizon picture shows, in degrees.


def sky():
    """The upper half of a photographed sky with fair-weather clouds, turned so that its sun is where the light comes from."""
    asset = "kloofendal_48d_partly_cloudy_puresky"
    image = Image.open(cached(asset + ".jpg", lambda: download(json.loads(download("https://api.polyhaven.com/files/" + asset))["tonemapped"]["url"])))
    image.draft("RGB", (WIDE, WIDE // 2))
    pixels = np.asarray(image.convert("RGB").resize((WIDE, WIDE // 2), Image.LANCZOS), float)[:WIDE // 4]
    bright = gaussian_filter(pixels.min(axis=2), 12)
    at = np.unravel_index(np.argmax(bright), bright.shape)
    print("sun at", round(90 - at[0] / PER_DEGREE, 1), "degrees")
    pixels = np.roll(pixels, int((0.5 + (SUN - 90) / 360) * WIDE) - at[1], axis=1)
    up = 90 - (np.arange(WIDE // 4) + 0.5)[:, None] / PER_DEGREE
    # From violet to a clear blue, which clouds do not share.
    blue = np.clip((pixels[..., 2] - pixels[..., 0]) / 90, 0, 1)[..., None]
    lifted = grade(pixels, 0.78, (1, 1, 1), 1.0)
    clear = np.clip(lifted * np.array([0.8, 1.12, 1.1]), 0, 255)
    pixels = lifted + (clear - lifted) * blue
    haze = np.array([216, 232, 244.0])
    pixels += (haze - pixels) * (0.8 * np.exp(-np.clip(up, 0, 90) / 6))[..., None]
    write(pixels, "Sky", 94)


def rounds(seed, *steps):
    """Noise all around the horizon that joins up at its ends. Each step is a width in degrees and a height."""
    rng, total = np.random.default_rng(seed), np.zeros(WIDE)
    for width, height in steps:
        layer = gaussian_filter(rng.standard_normal(WIDE), width * PER_DEGREE, mode="wrap")
        total += height * layer / layer.std()
    return total


def canvas():
    rows = int((HIGH - LOW) * PER_DEGREE)
    up = HIGH - (np.arange(rows) + 0.5) / PER_DEGREE
    return np.zeros((rows, WIDE, 3)), np.zeros((rows, WIDE)), up[:, None]


def ridge(picture, cover, up, line, color, seed, grain=10, shade=0.0, soft=0.09):
    """One row of hills or trees. Its foot fades into haze."""
    inside = smooth(-soft, soft, line[None, :] - up)
    rng = np.random.default_rng(seed)
    spots = gaussian_filter(rng.standard_normal(cover.shape), (2.0, 2.6), mode="wrap")
    spots = spots / spots.std() * grain + np.clip((up - line[None, :]) * shade, -46, 0)
    tone = np.array(color, float) + spots[..., None]
    picture += (tone - picture) * inside[..., None]
    np.maximum(cover, inside, out=cover)


def horizon(name, picture, cover, up):
    picture = picture / np.maximum(cover, 0.02)[..., None]  # A soft edge keeps the full colour, or it would look like a dark line.
    write(Image.fromarray(np.dstack([np.clip(picture, 0, 255), np.clip(cover, 0, 1) * 255]).astype(np.uint8), "RGBA"), "Horizon" + name)


def far_garden():
    picture, cover, up = canvas()
    ridge(picture, cover, up, 5.4 + rounds(1, (16, 1.2), (5, 0.4)), (170, 196, 206), 1, 3)
    ridge(picture, cover, up, 3.8 + rounds(2, (12, 0.9), (1.2, 0.14), (0.4, 0.09)), (132, 166, 142), 2, 7, 5)
    ridge(picture, cover, up, 2.7 + rounds(3, (8, 0.5), (1.1, 0.3), (0.35, 0.16)), (92, 128, 74), 3, 13, 14)
    horizon("Garden", picture, cover, up)


def far_courtyard():
    """Steep green hills in the mist, row behind row."""
    picture, cover, up = canvas()
    compass = np.arange(WIDE) / PER_DEGREE
    rng = np.random.default_rng(12)
    for row, (high, wide, color) in enumerate(((19, 8, (190, 210, 218)), (15, 7, (160, 188, 192)), (11, 6, (126, 160, 150)), (6.5, 6, (94, 132, 104)))):
        line = np.full(WIDE, 1.6)
        for _ in range(26):
            at, tall, half = rng.uniform(0, 360), high * rng.uniform(0.45, 1.05), wide * rng.uniform(0.6, 1.4)
            away = np.abs((compass - at + 180) % 360 - 180) / half
            line = np.maximum(line, tall * np.clip(1 - away ** 1.8, 0, 1) ** 0.8)
        line += rounds(20 + row, (2.2, 0.5), (0.9, 0.3), (0.3, 0.12))
        ridge(picture, cover, up, line, color, 30 + row, 4 + 2 * row, 2.5 + row)
        mist = 0.55 * np.exp(-np.clip(up, 0, 90) / (3.4 - 0.5 * row))
        picture += (np.array([222, 232, 236.0]) - picture) * mist[..., None]
    horizon("Courtyard", picture, cover, up)


def blocks(picture, cover, up, seed, count, tall, wide, tones, windows):
    """Houses far away, with rows of small windows."""
    rng = np.random.default_rng(seed)
    image, mask = Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8)), Image.fromarray((cover * 255).astype(np.uint8))
    draw, hole = ImageDraw.Draw(image), ImageDraw.Draw(mask)
    foot = int((HIGH + 0.5) * PER_DEGREE)
    for _ in range(count):
        x, w, h = rng.uniform(0, WIDE), rng.uniform(*wide) * PER_DEGREE, rng.uniform(*tall) * PER_DEGREE
        tone = np.array(tones[rng.integers(len(tones))]) * 0.72 + np.array([206, 216, 224]) * 0.28 + rng.uniform(-8, 8)
        top = HIGH * PER_DEGREE - h
        for shift in (0, -WIDE):
            box = [x + shift, top, x + shift + w, foot]
            draw.rectangle(box, fill=tuple(int(v) for v in tone))
            draw.rectangle([box[0] + w * 0.72, top, box[2], foot], fill=tuple(int(v * 0.88) for v in tone))
            draw.rectangle([box[0] - 1, top - 2, box[2] + 1, top + 1], fill=tuple(int(v * 0.8) for v in tone))
            hole.rectangle([box[0] - 1, top - 2, box[2] + 1, foot], fill=255)
            if windows:
                for wy in np.arange(top + 7, HIGH * PER_DEGREE, 9):
                    for wx in np.arange(box[0] + 4, box[2] - 5, 8):
                        if rng.random() < 0.85:
                            draw.rectangle([wx, wy, wx + 3, wy + 4], fill=tuple(int(v * rng.uniform(0.62, 0.8)) for v in tone))
    picture[:], cover[:] = np.asarray(image, float), np.asarray(mask, float) / 255


def palms(picture, cover, up, seed, count, tall, color):
    rng = np.random.default_rng(seed)
    image, mask = Image.fromarray(np.clip(picture, 0, 255).astype(np.uint8)), Image.fromarray((cover * 255).astype(np.uint8))
    draw, hole = ImageDraw.Draw(image), ImageDraw.Draw(mask)
    for _ in range(count):
        x, top = rng.uniform(40, WIDE - 40), (HIGH - rng.uniform(*tall)) * PER_DEGREE
        tone = tuple(int(v * rng.uniform(0.85, 1.1)) for v in color)
        lean = rng.uniform(-8, 8)
        for pen, fill in ((draw, (128, 112, 92)), (hole, 255)):
            pen.line([(x - lean, HIGH * PER_DEGREE + 6), (x, top)], fill=fill, width=3)
        for a in np.linspace(-0.4, math.pi + 0.4, 11):
            long = rng.uniform(13, 19)
            line = [(x + math.cos(a) * long * t, top - math.sin(a) * long * 0.7 * t + 13 * t * t) for t in np.linspace(0, 1, 7)]
            draw.line(line, fill=tone, width=4)
            hole.line(line, fill=255, width=4)
    picture[:], cover[:] = np.asarray(image, float), np.asarray(mask, float) / 255


def far_market():
    picture, cover, up = canvas()
    ridge(picture, cover, up, 3.4 + rounds(4, (14, 0.8), (1, 0.12)), (206, 206, 202), 4, 3)
    blocks(picture, cover, up, 41, 120, (3, 8), (1.6, 4), ((216, 190, 160), (212, 176, 150), (200, 200, 190), (222, 206, 176)), True)
    palms(picture, cover, up, 42, 34, (6, 11), (112, 146, 92))
    blocks(picture, cover, up, 43, 110, (2, 5.4), (2, 5), ((232, 196, 140), (222, 160, 132), (150, 188, 186), (236, 220, 190), (214, 150, 160)), True)
    horizon("Market", picture, cover, up)


def far_street():
    picture, cover, up = canvas()
    ridge(picture, cover, up, 2.6 + rounds(5, (14, 0.5)), (186, 202, 212), 5, 3)
    blocks(picture[:, 900:1900], cover[:, 900:1900], up, 52,  # Downtown stands together, in one direction.
           60, (5, 15), (1.2, 2.8), ((168, 188, 204), (180, 194, 206), (190, 196, 200), (158, 180, 200)), True)
    ridge(picture, cover, up, 4.2 + rounds(6, (7, 0.6), (1.1, 0.5), (0.35, 0.18)), (110, 144, 96), 6, 13, 12)
    ridge(picture, cover, up, 2.9 + rounds(7, (5, 0.5), (0.9, 0.45), (0.3, 0.16)), (82, 120, 66), 7, 15, 14)
    horizon("Street", picture, cover, up)


def far_jungle():
    """Tall trees in warm haze, some far above the others."""
    picture, cover, up = canvas()
    for row, (high, color) in enumerate(((17, (166, 194, 178)), (13, (124, 162, 126)), (9.5, (84, 128, 78)), (6.5, (56, 98, 48)))):
        line = high + rounds(60 + row, (9, 1.6), (2.4, 1.3), (0.8, 0.45), (0.25, 0.2))
        ridge(picture, cover, up, line, color, 70 + row, 7 + 4 * row, 6 + 2 * row)
        picture += (np.array([198, 218, 196.0]) - picture) * (0.4 * np.exp(-np.clip(up, 0, 90) / 5))[..., None]
    horizon("Jungle", picture, cover, up)


def far_mountains():
    """Snowy peaks: a landscape made of folded noise, looked at from its middle."""
    n, rng = 1024, np.random.default_rng(77)
    land = np.zeros((n, n))
    amount, weight = 1.0, np.ones((n, n))
    for step in (90, 44, 21, 10, 5, 2.4, 1.2):
        layer = gaussian_filter(rng.standard_normal((n, n)), step, mode="wrap")
        fold = (1 - np.minimum(np.abs(layer / layer.std()) / 1.5, 1)) ** 2
        land += amount * fold * weight
        weight = np.clip(fold * 1.7, 0.25, 1)
        amount *= 0.5
    y, x = np.mgrid[0:n, 0:n]
    away = np.hypot(x - n / 2, y - n / 2)
    tall = (land / land.max()) ** 1.25 * 215 * smooth(150, 380, away) + 14 * land / land.max()
    gy, gx = np.gradient(tall)
    steep = np.hypot(gx, gy)
    sun = np.radians(SUN)
    normal = np.dstack([-gx, -gy, np.full_like(gx, 0.8)])
    normal /= np.linalg.norm(normal, axis=2, keepdims=True)
    # Rows count southwards on the map, so north is minus y.
    lit = np.clip(normal[..., 0] * math.sin(sun) * 0.7 - normal[..., 1] * math.cos(sun) * 0.7 + normal[..., 2] * 0.62, 0, 1)
    snow = smooth(62, 104, tall + 14 * (land - land.mean()) - 22 * steep)[..., None]
    wood = smooth(52, 30, tall + 10 * (land - land.mean()))[..., None]
    rock = np.array([132, 126, 124.0])
    ground = rock + (np.array([92, 122, 78.0]) - rock) * wood
    ground = ground + (np.array([250, 252, 255.0]) - ground) * snow
    colour = ground * (np.array([0.5, 0.58, 0.72]) + np.array([0.62, 0.54, 0.38]) * lit[..., None])

    picture, cover, up = canvas()
    compass = np.radians(90 + ((np.arange(WIDE) + 0.5) / WIDE - 0.5) * 360)
    seen = np.full(WIDE, -9.0)
    for far in np.arange(60, 500, 0.8):
        px, py = (n / 2 + np.sin(compass) * far) % n, (n / 2 - np.cos(compass) * far) % n
        x0, y0 = px.astype(int), py.astype(int)
        fx, fy = px - x0, py - y0
        x1, y1 = (x0 + 1) % n, (y0 + 1) % n
        def at(field):
            wx, wy = (fx, fy) if field.ndim == 2 else (fx[:, None], fy[:, None])
            return (field[y0, x0] * (1 - wx) + field[y0, x1] * wx) * (1 - wy) + (field[y1, x0] * (1 - wx) + field[y1, x1] * wx) * wy
        angle = np.degrees(np.arctan2(at(tall) - 10, far))
        new = (up <= angle[None, :]) & (up > seen[None, :])
        tone = at(colour)
        tone += (np.array([196, 214, 232.0]) - tone) * (1 - math.exp(-far / 620))
        picture[new] = np.broadcast_to(tone[None], picture.shape)[new]
        cover[new] = 1
        seen = np.maximum(seen, angle)
    picture = gaussian_filter(picture, (0.5, 0.5, 0))
    cover[:] = gaussian_filter(cover, 0.6)
    ridge(picture, cover, up, 2.6 + rounds(8, (6, 0.7), (0.5, 0.35), (0.2, 0.25)), (62, 92, 66), 8, 11, 12)
    horizon("Mountains", picture, cover, up)


WORK = {name: (surface, name) for name in SURFACES}
WORK.update({f.__name__: (f,) for f in (siding, hedge, jungle, flowers, wild, sky, far_garden, far_courtyard, far_market, far_street, far_jungle, far_mountains)})


def run(name):
    make, *args = WORK[name]
    make(*args)
    return name


if __name__ == "__main__":
    names = sys.argv[1:] or list(WORK)
    if any(n in ("hedge", "jungle", "flowers", "wild") for n in names):
        plants()  # Downloads what several of them need.
    with ProcessPoolExecutor(min(6, len(names))) as pool:
        for done in pool.map(run, names):
            print("made", done)
