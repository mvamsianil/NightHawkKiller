"""Prepares surface textures: resizes the public-domain scans and paints hedges, shop fronts, windows and factory panels.

Usage: python build_textures.py <scan folder> <output folder>
"""
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont, ImageChops
from scipy.ndimage import gaussian_filter

SRC, OUT = sys.argv[1:3]
rng = np.random.default_rng(12)

SCANS = {'castle_brick_07': 'StoneWall', 'cobblestone_floor_03': 'StoneFloor', 'rough_pine_door': 'Timber', 'gravel': 'Gravel',
         'leafy_grass': 'Grass', 'herringbone_parquet': 'Parquet', 'grey_plaster_02': 'Plaster', 'marble_01': 'Marble',
         'corrugated_iron_02': 'Corrugated', 'hangar_concrete_floor': 'Concrete', 'metal_plate': 'MetalPlate', 'floor_tiles_06': 'Tiles',
         'ceiling_interior': 'Ceiling'}


# Scans that are too dirty for their place: the colour to pull them to, and how much of the scan stays.
CLEAN = {'Plaster': ((226, 214, 192), .12), 'Ceiling': ((236, 232, 222), .1), 'Gravel': ((196, 178, 148), .75)}


def clean(im, kind, target, keep):
    a = np.asarray(im, float)
    if kind == 'normal':
        flat = np.array([128, 128, 255.]); keep = max(keep, .3)
        return Image.fromarray((flat + (a - flat) * keep).clip(0, 255).astype(np.uint8))
    grey = a.mean(-1, keepdims=True)
    detail = (grey - grey.mean()) / grey.std() * 34 * keep
    tint = (a - grey) * keep * .4
    return Image.fromarray((np.array(target) + detail + tint).clip(0, 255).astype(np.uint8))


def scans():
    for source, name in SCANS.items():
        for kind, ext in (('color', 'jpg'), ('normal', 'png')):
            size = 1024 if name in ('StoneWall', 'Parquet', 'StoneFloor', 'Gravel') else 512
            im = Image.open(f'{SRC}/{source}_{kind}.jpg').convert('RGB').resize((size, size), Image.LANCZOS)
            if name in CLEAN: im = clean(im, kind, *CLEAN[name])
            im.save(f'{OUT}/{name}_{kind.title()}.jpg', quality=92 if kind == 'color' else 95)


def normal_from(height, strength):
    dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
    dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
    n = np.stack([-dx, dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8))


def leaf(draw, depth, x, y, length, angle, color, level, wrap):
    width = length * rng.uniform(.42, .56)
    t = np.linspace(0, 1, 9)
    w = np.sin(np.pi * t ** .8) * width / 2
    c, s = np.cos(angle), np.sin(angle)
    spine = [(x + c * k * length, y + s * k * length) for k in t]
    a = [(px - s * k, py + c * k) for (px, py), k in zip(spine, w)]
    b = [(px + s * k, py - c * k) for (px, py), k in zip(spine, w)]
    light, dark = tuple(int(min(255, v * 1.14)) for v in color), tuple(int(v * .84) for v in color)
    for ox in ((-wrap, 0, wrap) if wrap else (0,)):
        for oy in ((-wrap, 0, wrap) if wrap else (0,)):
            if wrap and not (-length * 1.2 < x + ox < wrap + length * 1.2 and -length * 1.2 < y + oy < wrap + length * 1.2): continue
            move = lambda pts: [(px + ox, py + oy) for px, py in pts]
            draw.polygon(move(a + spine[::-1]), fill=light); draw.polygon(move(b + spine[::-1]), fill=dark)
            draw.line(move(spine), fill=tuple(int(min(255, v * 1.3)) for v in color), width=1)
            depth.polygon(move(a + b[::-1]), fill=level)


def green(level):
    """From deep shade to sunlit tips."""
    base = np.array([26, 42, 16]) * (1 - level) + np.array([98, 136, 48]) * level
    return tuple((base * rng.uniform(.82, 1.18) * np.array([rng.uniform(.88, 1.15), 1, rng.uniform(.8, 1.1)])).clip(0, 255).astype(int))


def hedge():
    size = 1024
    im = Image.new('RGB', (size, size), (12, 20, 8)); d = ImageDraw.Draw(im)
    depth = Image.new('L', (size, size), 0); dd = ImageDraw.Draw(depth)
    clump = gaussian_filter(rng.random((64, 64)), 3, mode='wrap'); clump = (clump - clump.min()) / np.ptp(clump)
    count = 8200
    for i in range(count):
        x, y = rng.uniform(0, size, 2); level = i / count
        shade = level * (.45 + .55 * clump[int(y / 16), int(x / 16)])
        leaf(d, dd, x, y, rng.uniform(24, 46), rng.uniform(0, 2 * np.pi), green(shade), int(30 + 225 * level), size)
    im.save(OUT + '/Hedge_Color.jpg', quality=92)
    h = gaussian_filter(np.asarray(depth, float) / 255, 1.2, mode='wrap') + .15 * gaussian_filter(np.asarray(im.convert('L'), float) / 255, .7, mode='wrap')
    normal_from(h, 3.2).save(OUT + '/Hedge_Normal.jpg', quality=95)

    # Sprigs that stick out of the hedge: four different ones, the last two in flower.
    size = 1024; cell = size // 2
    im = Image.new('RGB', (size, size), (44, 66, 24)); d = ImageDraw.Draw(im)
    mask = Image.new('L', (size, size), 0); dm = ImageDraw.Draw(mask)
    for n in range(4):
        cx, cy = (n % 2 + .5) * cell, (n // 2 + .5) * cell
        for i in range(210):
            r = cell * .36 * np.sqrt(rng.random()); a = rng.uniform(0, 2 * np.pi)
            leaf(d, dm, cx + r * np.cos(a), cy + r * np.sin(a), rng.uniform(38, 66), a + rng.normal(0, .7), green(.35 + .65 * i / 210), 255, 0)
        if n < 2: continue
        for i in range(7):
            r = cell * .3 * np.sqrt(rng.random()); a = rng.uniform(0, 2 * np.pi); x, y = cx + r * np.cos(a), cy + r * np.sin(a)
            tone = np.array([(196, 30, 52), (238, 226, 214)][n - 2], float)
            for ring in range(4):
                for p in range(6):
                    q = p / 6 * 2 * np.pi + ring * .5; k = (26 - ring * 6)
                    px, py = x + np.cos(q) * k * .6, y + np.sin(q) * k * .6
                    c = tuple((tone * (.62 + .12 * ring + rng.uniform(-.05, .05))).clip(0, 255).astype(int))
                    for t in (d, dm): t.ellipse([px - k * .62, py - k * .62, px + k * .62, py + k * .62], fill=c if t is d else 255)
    im.putalpha(mask)
    im.save(OUT + '/Sprigs_Color.png')


# Wall panels: eight pictures in a 4 x 2 sheet, with a second sheet for what glows.

CELL = 512


def font(size): return ImageFont.load_default(size)


def shade(im, amount=.35):
    """Darkens towards the bottom and the sides, as inside a lit room."""
    h, w = im.size[1], im.size[0]
    y, x = np.mgrid[0:h, 0:w]
    f = 1 - amount * (y / h) ** 1.5 - amount * .5 * (np.abs(x / w - .5) * 2) ** 3
    return Image.fromarray((np.asarray(im, float) * f[..., None]).clip(0, 255).astype(np.uint8))


def shop(name, sign, back, stock):
    im = Image.new('RGB', (CELL, CELL), (52, 54, 60)); glow = Image.new('L', (CELL, CELL), 0)
    room = Image.new('RGB', (452, 372), back); d = ImageDraw.Draw(room)
    d.rectangle([0, 330, 452, 372], fill=tuple(int(c * .55) for c in back))
    for x in range(40, 452, 93):  # Spotlights on the back wall.
        spot = Image.new('L', room.size, 0); ImageDraw.Draw(spot).polygon([(x, 0), (x - 62, 330), (x + 62, 330)], fill=60)
        room = Image.composite(Image.new('RGB', room.size, (255, 246, 225)), room, spot.filter(ImageFilter.GaussianBlur(18)))
    d = ImageDraw.Draw(room)
    stock(d)
    room = shade(room)
    im.paste(room, (30, 116)); d = ImageDraw.Draw(im); g = ImageDraw.Draw(glow)
    g.rectangle([30, 116, 481, 487], fill=170)
    # Reflections on the glass, then the metal frame.
    sheen = Image.new('L', (CELL, CELL), 0); s = ImageDraw.Draw(sheen)
    s.polygon([(60, 487), (210, 116), (262, 116), (112, 487)], fill=26); s.polygon([(300, 487), (450, 116), (468, 116), (318, 487)], fill=20)
    im = Image.composite(Image.new('RGB', im.size, (235, 245, 255)), im, sheen); d = ImageDraw.Draw(im)
    for x in (24, 176, 330, 480):
        d.rectangle([x, 110, x + 8, 492], fill=(176, 180, 186)); d.line([x + 8, 110, x + 8, 492], fill=(92, 95, 100)); g.rectangle([x, 110, x + 8, 492], fill=0)
    d.rectangle([24, 108, 488, 118], fill=(150, 154, 160)); d.rectangle([24, 484, 488, 512], fill=(84, 86, 92)); g.rectangle([24, 484, 488, 512], fill=0)
    d.rectangle([330, 300, 338, 330], fill=(230, 230, 230))
    d.rectangle([14, 18, 498, 100], fill=sign); d.rectangle([14, 18, 498, 24], fill=tuple(min(255, int(c * 1.4)) for c in sign))
    f = font(58); w = d.textlength(name, font=f)
    d.text((256 - w / 2, 24), name, font=f, fill=(255, 252, 244))
    g.rectangle([14, 18, 498, 100], fill=70); g.text((256 - w / 2, 24), name, font=f, fill=255)
    return im, glow


def shelves(draw_item, rows=3, step=46):
    def stock(d):
        for r in range(rows):
            y = 322 - r * 96
            for x in range(24, 430, step): draw_item(d, x + int(rng.integers(-3, 3)), y)
            d.rectangle([10, y, 442, y + 7], fill=(222, 214, 200)); d.rectangle([10, y + 7, 442, y + 10], fill=(90, 84, 76))
    return stock


def pick(*colors): return colors[int(rng.integers(len(colors)))]


def book(d, x, y):
    for i in range(6):
        h, w = int(rng.integers(46, 74)), int(rng.integers(6, 10)); c = pick((156, 42, 38), (34, 74, 118), (210, 172, 82), (52, 104, 66), (228, 220, 202), (74, 50, 90))
        d.rectangle([x + i * 8, y - h, x + i * 8 + w, y], fill=c); d.line([x + i * 8 + 2, y - h + 8, x + i * 8 + w - 2, y - h + 8], fill=(240, 226, 180))


def shoe(d, x, y):
    c = pick((28, 28, 32), (134, 74, 38), (206, 206, 210), (176, 34, 40), (38, 82, 140))
    for o in (0, 9):
        d.polygon([(x + o, y - 5), (x + o, y - 34), (x + o + 13, y - 34), (x + o + 18, y - 21), (x + o + 38, y - 13), (x + o + 40, y - 5)], fill=tuple(int(v * (.8 + o / 45)) for v in c))
        d.rectangle([x + o, y - 5, x + o + 40, y], fill=(238, 236, 230))


def dresses(d):
    for x in range(40, 430, 52):
        c = pick((168, 32, 54), (28, 38, 70), (222, 204, 176), (44, 96, 92), (206, 132, 56), (112, 58, 116))
        d.line([x + 14, 62, x + 14, 84], fill=(180, 180, 184), width=2)
        d.polygon([(x, 90), (x + 9, 84), (x + 20, 84), (x + 29, 90), (x + 24, 140), (x + 36, 236), (x - 8, 236), (x + 5, 140)], fill=c)
        d.polygon([(x + 14, 84), (x + 20, 84), (x + 29, 90), (x + 24, 140), (x + 36, 236), (x + 16, 236)], fill=tuple(int(v * .82) for v in c))
    d.line([20, 62, 436, 62], fill=(196, 198, 204), width=5)
    for x in (110, 226, 342):  # Figures in the window.
        c = pick((36, 36, 42), (186, 44, 48), (232, 226, 212))
        d.ellipse([x - 13, 122, x + 13, 156], fill=(226, 214, 200)); d.rectangle([x - 5, 152, x + 5, 170], fill=(214, 200, 186))
        d.polygon([(x - 28, 172), (x + 28, 172), (x + 20, 240), (x + 26, 306), (x - 26, 306), (x - 20, 240)], fill=c)
        d.rectangle([x - 17, 306, x - 4, 366], fill=(44, 48, 62)); d.rectangle([x + 4, 306, x + 17, 366], fill=(44, 48, 62))


def toy(d, x, y):
    c = pick((226, 62, 52), (246, 188, 48), (56, 142, 210), (92, 182, 96), (198, 142, 96))
    if rng.random() < .45:
        d.ellipse([x + 4, y - 56, x + 32, y - 28], fill=c); d.ellipse([x, y - 62, x + 12, y - 50], fill=c); d.ellipse([x + 24, y - 62, x + 36, y - 50], fill=c)
        d.ellipse([x, y - 34, x + 36, y], fill=c); d.ellipse([x + 11, y - 46, x + 15, y - 42], fill=(20, 20, 20)); d.ellipse([x + 21, y - 46, x + 25, y - 42], fill=(20, 20, 20))
    else:
        h = int(rng.integers(34, 66)); d.rectangle([x, y - h, x + 36, y], fill=c); d.rectangle([x + 6, y - h + 8, x + 30, y - h + 22], fill=(252, 246, 226))


def phone(d, x, y):
    d.polygon([(x + 4, y), (x + 34, y), (x + 28, y - 8), (x + 10, y - 8)], fill=(150, 152, 158)); d.rounded_rectangle([x + 6, y - 62, x + 32, y - 7], 4, fill=(18, 20, 26))
    d.rectangle([x + 9, y - 57, x + 29, y - 13], fill=pick((60, 150, 230), (240, 120, 80), (110, 200, 150), (150, 110, 220)))


def cafe(d):
    d.rectangle([40, 34, 412, 128], fill=(38, 42, 40)); f = font(20)
    for i, line in enumerate(('ESPRESSO', 'CAPPUCCINO', 'MASALA TEA')): d.text((62, 44 + i * 26), line, font=f, fill=(236, 230, 210)); d.text((332, 44 + i * 26), ('90', '140', '60')[i], font=f, fill=(236, 200, 110))
    d.rectangle([20, 232, 432, 372], fill=(112, 68, 38)); d.rectangle([12, 222, 440, 236], fill=(226, 218, 206))
    for x in range(40, 420, 20): d.line([x, 238, x, 372], fill=(88, 52, 28))
    d.rounded_rectangle([54, 158, 154, 222], 6, fill=(186, 190, 196)); d.rectangle([70, 182, 138, 222], fill=(64, 66, 72))
    for x in range(200, 420, 34): d.rectangle([x, 202, x + 20, 222], fill=(250, 248, 240)); d.arc([x + 14, 205, x + 28, 218], -90, 90, fill=(250, 248, 240), width=3)


def fruit(d, x, y):
    c = pick((214, 44, 36), (244, 156, 38), (116, 172, 52), (246, 212, 72), (112, 44, 92))
    d.rectangle([x - 2, y - 20, x + 42, y], fill=(164, 122, 74))
    for i in range(9): px, py = x + i % 4 * 10 + (i // 4) * 4, y - 26 - i // 4 * 9; d.ellipse([px, py, px + 12, py + 12], fill=tuple(int(v * rng.uniform(.85, 1.1)) if v * 1.1 < 255 else v for v in c))


def ball(d, x, y):
    if rng.random() < .5:
        c = pick((214, 108, 40), (240, 240, 236), (206, 220, 60)); d.ellipse([x, y - 38, x + 38, y], fill=c); d.arc([x - 14, y - 38, x + 18, y], -70, 70, fill=(40, 30, 26), width=2); d.line([x + 19, y - 38, x + 19, y], fill=(40, 30, 26), width=2)
    else:
        c = pick((34, 76, 152), (196, 36, 40), (30, 30, 34)); d.polygon([(x, y - 60), (x + 10, y - 68), (x + 28, y - 68), (x + 38, y - 60), (x + 32, y - 46), (x + 30, y), (x + 8, y), (x + 6, y - 46)], fill=c); d.text((x + 11, y - 48), str(int(rng.integers(1, 10))), font=font(24), fill=(250, 250, 250))


def painting(kind):
    w = 440
    y, x = np.mgrid[0:w, 0:w] / w
    r = lambda s: gaussian_filter(rng.random((w, w)), s) if s else 0
    sky = {0: ((92, 138, 188), (236, 206, 168)), 1: ((38, 46, 88), (232, 128, 74)), 2: ((168, 190, 196), (226, 224, 206)), 3: ((58, 92, 118), (204, 212, 196))}[kind]
    im = np.array(sky[0]) * (1 - y[..., None]) + np.array(sky[1]) * y[..., None]
    for layer, (h, c) in enumerate((((.52), (112, 128, 146)), ((.62), (74, 102, 92)), ((.74), (52, 78, 44)), ((.88), (92, 84, 42)))):
        ridge = gaussian_filter(rng.random(w * 3), 26 - layer * 4)[w:2 * w]; ridge = (ridge - ridge.mean()) * 4.5
        im = np.where((y > h + ridge * .5)[..., None], np.array(c) * (1.15 - .4 * (y - h))[..., None], im)
    cx, cy = rng.uniform(.25, .75), rng.uniform(.2, .36)
    sun = np.exp(-(((x - cx) ** 2 + (y - cy) ** 2) / .004)); im += sun[..., None] * np.array([110, 90, 50]) * (y < .5)[..., None]
    brush = gaussian_filter(rng.random((w, w)), (1, 5)); im *= (1 + (brush - brush.mean()) * 1.6)[..., None]
    out = Image.new('RGB', (CELL, CELL), (104, 74, 34)); d = ImageDraw.Draw(out)
    for i in range(30):
        t = i / 30; v = .7 + .65 * np.sin(t * np.pi * 2.4) ** 2
        d.rectangle([i, i, 511 - i, 511 - i], outline=tuple(int(c * v) for c in (176, 132, 62)))
    d.rectangle([30, 30, 481, 481], fill=(232, 226, 212)); out.paste(Image.fromarray(im.clip(0, 255).astype(np.uint8)), (36, 36))
    return out, Image.new('L', (CELL, CELL), 0)


def window(kind):
    """A tall window onto a sunny garden, with curtains."""
    y, x = np.mgrid[0:CELL, 0:CELL] / CELL
    im = np.array([150, 196, 240]) * (1 - y[..., None]) + np.array([236, 242, 246]) * y[..., None]
    cloud = gaussian_filter(rng.random((CELL, CELL)), (14, 34)); cloud = np.clip((cloud - cloud.mean()) / cloud.std() * .45, 0, 1)
    im = im * (1 - cloud[..., None]) + 252 * cloud[..., None]
    for base, size, c in ((.60, 34, (112, 146, 92)), (.70, 22, (78, 122, 56)), (.80, 14, (58, 98, 40))):
        edge = gaussian_filter(rng.random(CELL * 3), size)[CELL:2 * CELL]; edge = (edge - edge.mean()) / edge.std() * .045
        tex = gaussian_filter(rng.random((CELL, CELL)), 2.4); tex = 1 + (tex - tex.mean()) * 4
        im = np.where((y > base + edge)[..., None], np.array(c) * tex[..., None], im)
    im = np.where((y > .88)[..., None], np.array([134, 170, 78]) * 1.0, im)
    out = Image.fromarray(im.clip(0, 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(1.2)); d = ImageDraw.Draw(out)
    glow = Image.new('L', (CELL, CELL), 235); g = ImageDraw.Draw(glow)
    for t, f in ((d, (246, 244, 238)), (g, 60)):
        for a in (0, 163, 337, 494): t.rectangle([a, 0, a + 17, 511], fill=f)
        for b in (0, 150, 492): t.rectangle([0, b, 511, b + 17], fill=f)
    for a in (17, 180, 354): d.line([a, 0, a, 511], fill=(168, 166, 160))
    cloth = {0: (214, 200, 176), 1: (150, 52, 50), 2: (92, 116, 128), 3: (222, 214, 200)}[kind]
    for side in (0, 1):
        for i in range(92):
            fold = .72 + .28 * np.sin(i * .42) + .06 * np.sin(i * 1.3); px = i if side == 0 else 511 - i
            d.line([px, 0, px, 511], fill=tuple(int(min(255, c * fold)) for c in cloth)); g.line([px, 0, px, 511], fill=46)
    d.rectangle([0, 0, 511, 13], fill=(116, 82, 46)); g.rectangle([0, 0, 511, 13], fill=0)
    return out, glow


def metal(base):
    n = gaussian_filter(rng.random((CELL, CELL)), (1, 14)); n = 1 + (n - n.mean()) * 1.2
    spots = gaussian_filter(rng.random((CELL, CELL)), 9); spots = np.clip((spots - spots.mean()) / spots.std() - 1.1, 0, 1)
    im = np.array(base) * n[..., None]; im = im * (1 - .5 * spots[..., None]) + np.array([112, 62, 34]) * .5 * spots[..., None]
    return Image.fromarray(im.clip(0, 255).astype(np.uint8))


def tube(d, a, b, r, color, across):
    for i in range(-r, r + 1):
        v = .45 + .75 * np.sqrt(max(0, 1 - ((i + r * .3) / (r * 1.32)) ** 2)); c = tuple(int(min(255, k * v)) for k in color)
        d.line([(a[0] + i, a[1]), (b[0] + i, b[1])] if across else [(a[0], a[1] + i), (b[0], b[1] + i)], fill=c)


def factory(kind):
    im = metal((96, 104, 110)); d = ImageDraw.Draw(im); glow = Image.new('L', (CELL, CELL), 0); g = ImageDraw.Draw(glow)
    if kind in (0, 5):
        runs = ((90, (176, 60, 48)), (190, (190, 160, 58)), (300, (142, 150, 156)), (410, (70, 116, 142)))
        for at, c in runs:
            up = kind == 0
            tube(d, (at, 0) if up else (0, at), (at, 511) if up else (511, at), 27, c, up)
            for f in (110, 380): tube(d, (at, f) if up else (f, at), (at, f + 20) if up else (f + 20, at), 35, (118, 122, 128), up)
        for cx, cy in ((190, 250), (410, 200)):
            d.ellipse([cx - 40, cy - 40, cx + 40, cy + 40], fill=(48, 50, 54)); d.ellipse([cx - 33, cy - 33, cx + 33, cy + 33], fill=(236, 234, 224))
            d.line([cx, cy, cx + 20, cy - 18], fill=(196, 30, 26), width=4)
    elif kind == 1:
        d.rectangle([60, 30, 452, 490], fill=(70, 92, 100)); d.rectangle([60, 30, 452, 490], outline=(38, 46, 50), width=6); d.line([256, 34, 256, 486], fill=(38, 46, 50), width=5)
        d.polygon([(158, 90), (110, 170), (206, 170)], fill=(246, 204, 40)); d.polygon([(162, 104), (146, 140), (160, 138), (152, 162), (174, 130), (160, 132)], fill=(20, 20, 20))
        for i in range(10):
            x, y, c = 300 + i % 5 * 28, 110 + i // 5 * 40, pick((60, 220, 96), (240, 70, 50), (250, 190, 60)); d.ellipse([x, y, x + 16, y + 16], fill=c); g.ellipse([x, y, x + 16, y + 16], fill=255)
        for y in range(300, 440, 14): d.line([90, y, 226, y], fill=(40, 52, 58), width=5); d.line([286, y, 422, y], fill=(40, 52, 58), width=5)
    elif kind == 2:
        for i in range(-10, 22): d.polygon([(i * 52, 512), (i * 52 + 26, 512), (i * 52 + 78, 408), (i * 52 + 52, 408)], fill=(236, 190, 36))
        d.rounded_rectangle([56, 60, 456, 350], 14, fill=(240, 238, 230)); d.rounded_rectangle([68, 72, 444, 160], 8, fill=(196, 34, 28))
        for text, y, s, c in (('DANGER', 80, 62, (255, 255, 255)), ('HOT STEEL', 180, 54, (24, 24, 26)), ('KEEP CLEAR', 254, 50, (24, 24, 26))):
            w = d.textlength(text, font=font(s)); d.text((256 - w / 2, y), text, font=font(s), fill=c)
    elif kind in (3, 6):
        for ox, oy in ((40, 40), (272, 40), (40, 272), (272, 272)) if kind == 3 else ((60, 60),):
            s = 200 if kind == 3 else 392; d.rectangle([ox, oy, ox + s, oy + s], fill=(38, 42, 46)); d.rectangle([ox, oy, ox + s, oy + s], outline=(138, 144, 150), width=8)
            for y in range(oy + 16, oy + s - 10, 18): d.polygon([(ox + 10, y), (ox + s - 10, y), (ox + s - 10, y + 9), (ox + 10, y + 9)], fill=(124, 130, 136)); d.line([ox + 10, y + 9, ox + s - 10, y + 9], fill=(20, 22, 24), width=2)
    elif kind == 4:
        for y in range(0, 512, 22):
            for i in range(22): d.line([20, y + i, 492, y + i], fill=tuple(int(c * (.6 + .5 * np.sin(np.pi * i / 22))) for c in (74, 116, 148)))
        d.rectangle([0, 0, 20, 511], fill=(232, 186, 40)); d.rectangle([492, 0, 511, 511], fill=(232, 186, 40)); w = d.textlength('BAY 4', font=font(110)); d.text((256 - w / 2, 170), 'BAY 4', font=font(110), fill=(226, 230, 232))
    else:
        d.rectangle([30, 50, 482, 440], fill=(136, 100, 62)); d.rectangle([30, 50, 482, 440], outline=(66, 48, 30), width=8)
        for i in range(6):
            x = 76 + i * 66; d.rectangle([x, 110, x + 14, 300], fill=(180, 184, 190)); d.rectangle([x, 220, x + 14, 330], fill=pick((196, 40, 34), (36, 82, 150), (236, 170, 40)))
            d.ellipse([x - 13, 82, x + 27, 122], fill=(180, 184, 190)); d.ellipse([x - 1, 94, x + 15, 110], fill=(136, 100, 62))
        d.line([44, 370, 468, 370], fill=(66, 48, 30), width=6)
    return im, glow


def sheet(name, cells):
    im, glow = Image.new('RGB', (CELL * 4, CELL * 2)), Image.new('RGB', (CELL * 4, CELL * 2))
    for i, (picture, light) in enumerate(cells):
        at = (i % 4 * CELL, i // 4 * CELL); im.paste(picture, at)
        glow.paste(ImageChops.multiply(picture, Image.merge('RGB', [light] * 3)), at)
    im.save(f'{OUT}/{name}_Color.jpg', quality=93); glow.save(f'{OUT}/{name}_Glow.jpg', quality=90)


scans(); hedge()
sheet('Shops', [shop('BOOKS', (34, 84, 74), (218, 206, 184), shelves(book, step=52)), shop('SHOES', (150, 32, 40), (232, 226, 218), shelves(shoe, step=56)),
                shop('FASHION', (28, 28, 34), (226, 214, 208), dresses), shop('TOYS', (232, 142, 28), (196, 226, 238), shelves(toy)),
                shop('PHONES', (36, 78, 158), (224, 230, 238), shelves(phone, step=44)), shop('CAFE', (92, 54, 32), (206, 172, 134), cafe),
                shop('GROCER', (56, 122, 48), (236, 230, 208), shelves(fruit, step=52)), shop('SPORTS', (24, 32, 78), (214, 222, 232), shelves(ball, step=50))])
sheet('Villa', [painting(i) for i in range(4)] + [window(i) for i in range(4)])
sheet('Factory', [factory(i) for i in range(8)])
