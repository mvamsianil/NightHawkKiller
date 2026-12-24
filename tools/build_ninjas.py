"""Turns the public-domain MakeHuman base mesh into the four game ninjas: posed, dressed and painted.

Usage: python build_ninjas.py <makehuman data folder> <texture folder> <output folder> [--quick]
Output: Ninjas.bytes (read by ArenaBuilder.Ninja.cs), Ninja<Kind>_Color.jpg and Ninja_Normal.png.
See docs/third-party-assets.md for the sources and their CC0 licences.
"""
import json, struct, sys
import numpy as np
import scipy.sparse as sp
from scipy.ndimage import gaussian_filter, distance_transform_edt
from PIL import Image

MH, TEX, OUT = sys.argv[1:4]
QUICK = '--quick' in sys.argv
SIZE = 1024 if QUICK else 2048
BONES = ['Hips', 'Spine', 'Chest', 'Neck', 'Head', 'ArmL', 'ForeL', 'HandL', 'ArmR', 'ForeR', 'HandR',
         'LegL', 'ShinL', 'FootL', 'LegR', 'ShinR', 'FootR']
B = {n: i for i, n in enumerate(BONES)}
SKIN, SHIRT, DENIM, BOOT, SOLE, CAP, EYE, BELT, METAL = range(9)


# ---------------------------------------------------------------- source mesh

def read_obj(path):
    v, t, faces, group = [], [], {}, None
    for line in open(path):
        p = line.split()
        if not p: continue
        if p[0] == 'v': v.append([float(x) for x in p[1:4]])
        elif p[0] == 'vt': t.append([float(x) for x in p[1:3]])
        elif p[0] == 'g': group = p[1]
        elif p[0] == 'f': faces.setdefault(group, []).append([[int(y) - 1 for y in x.split('/')[:2]] for x in p[1:]])
    return np.array(v), np.array(t), faces


BASE, UV, FACES = read_obj(MH + '/3dobjs/base.obj')
RIG = json.load(open(MH + '/rigs/default.mhskel'))
WEIGHTS = json.load(open(MH + '/rigs/default_weights.mhw'))['weights']
BODY = FACES['body']
QUADS = np.array([[a[0] for a in f] for f in BODY])
QUAD_UV = np.array([[a[1] for a in f] for f in BODY])


def target(name):
    move = np.zeros_like(BASE)
    for line in open(MH + '/targets/' + name + '.target'):
        if line.startswith('#') or not line.strip(): continue
        p = line.split()
        move[int(p[0])] = [float(x) for x in p[1:4]]
    return move


edges = np.concatenate([np.stack([QUADS[:, i], QUADS[:, (i + 1) % 4]], 1) for i in range(4)])
edges = np.concatenate([edges, edges[:, ::-1]])
A = sp.csr_matrix((np.ones(len(edges)), (edges[:, 0], edges[:, 1])), shape=(len(BASE),) * 2)
A.data[:] = 1
degree = np.asarray(A.sum(1)).ravel()
L = sp.diags(1 / np.maximum(degree, 1)) @ A


def smooth(p, rounds, shrink=False):
    q = p.copy()
    use = degree > 0
    for _ in range(rounds):
        for k in ((.5,) if shrink else (.5, -.52)):
            d = L @ q - q
            q[use] += k * d[use]
    return q


def normals(p, quads=QUADS):
    a = np.cross(p[quads[:, 2]] - p[quads[:, 0]], p[quads[:, 3]] - p[quads[:, 1]])
    n = np.zeros_like(p)
    for i in range(4): np.add.at(n, quads[:, i], a)
    return n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-12)


def fade(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def noise(p, seed=0):
    p = np.asarray(p, float) + seed * 17.31
    i = np.floor(p).astype(np.int64)
    f = p - i
    f = f * f * (3 - 2 * f)
    out = 0
    for c in range(8):
        o = np.array([c & 1, c >> 1 & 1, c >> 2 & 1])
        q = i + o
        h = (q[..., 0] * 73856093 ^ q[..., 1] * 19349663 ^ q[..., 2] * 83492791 ^ seed * 2654435) & 0x7fffffff
        h = (h * 1103515245 + 12345 >> 7) & 0xffff
        out = out + h / 65535. * np.prod(np.where(o, f, 1 - f), -1)
    return out


def ridge(p, seed): return 1 - np.abs(noise(p, seed) * 2 - 1)


# ---------------------------------------------------------------- pose

def rotation(a, b):
    """Shortest turn from direction a to direction b."""
    a, b = a / np.linalg.norm(a), b / np.linalg.norm(b)
    v, c = np.cross(a, b), np.dot(a, b)
    k = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + k + k @ k / (1 + c)


def turn(axis, degrees):
    x, y, z = axis / np.linalg.norm(axis)
    r = np.radians(degrees)
    k = np.array([[0, -z, y], [z, 0, -x], [-y, x, 0]])
    return np.eye(3) + np.sin(r) * k + (1 - np.cos(r)) * k @ k


def owner(bone):
    side = bone[-1] if bone.endswith(('.L', '.R')) else ''
    for start, name in (('upperarm', 'Arm'), ('lowerarm', 'Fore'), ('wrist', 'Hand'), ('finger', 'Hand'), ('metacarpal', 'Hand'),
                        ('upperleg', 'Leg'), ('lowerleg', 'Shin'), ('foot', 'Foot'), ('toe', 'Foot')):
        if bone.startswith(start): return name + side
    if bone.startswith(('root', 'pelvis', 'spine05')): return 'Hips'
    if bone.startswith(('spine04', 'spine03')): return 'Spine'
    if bone.startswith(('spine', 'clavicle', 'shoulder', 'breast')): return 'Chest'
    if bone.startswith(('neck01', 'neck02')): return 'Neck'
    return 'Head'


ORDER = []
def visit(b):
    ORDER.append(b)
    for c, d in RIG['bones'].items():
        if d['parent'] == b: visit(c)
visit(next(b for b, d in RIG['bones'].items() if d['parent'] is None))

W = np.zeros((len(BASE), len(BONES)))
FULL = {}
total = np.zeros(len(BASE))
for bone, items in WEIGHTS.items():
    i = np.array([x[0] for x in items]); w = np.array([x[1] for x in items], float)
    FULL[bone] = (i, w)
    np.add.at(total, i, w)
    np.add.at(W[:, B[owner(bone)]], i, w)
W[total == 0, B['Head']] = 1
W /= W.sum(1, keepdims=True)


def pose(p, curl):
    """Arms hanging, feet apart as modelled, the right hand closed around a grip."""
    joint = {k: p[v].mean(0) for k, v in RIG['joints'].items()}
    head = {b: joint[d['head']] for b, d in RIG['bones'].items()}
    tail = {b: joint[d['tail']] for b, d in RIG['bones'].items()}
    G = {}
    for b in ORDER:
        parent = RIG['bones'][b]['parent']
        Rp, tp = G[parent] if parent else (np.eye(3), np.zeros(3))
        R = np.eye(3)
        side = -1 if b.endswith('.L') else 1  # After mirroring, left is -x.
        now = Rp @ (tail[b] - head[b])
        if b.startswith('upperarm01'):
            R = rotation(Rp @ (head['lowerarm01' + b[-2:]] - head[b]), np.array([side * .1, -1, -.02]))
        elif b.startswith('lowerarm01'):
            R = rotation(Rp @ (head['wrist' + b[-2:]] - head[b]), np.array([side * .05, -1, .1]))
        elif b.startswith('upperleg02'):
            R = rotation(Rp @ (head['lowerleg01' + b[-2:]] - head[b]), np.array([side * .035, -1, .01]))
        elif b.startswith('lowerleg01'):
            R = rotation(Rp @ (head['foot' + b[-2:]] - head[b]), np.array([side * .02, -1, -.045]))
        elif b.startswith('foot'):
            R = rotation(Rp @ (tail[b] - head[b]), np.array([side * .12, -.42, 1]) * [1, 1, 1.2])
        elif b.startswith('shoulder01'):
            R = turn(np.array([0, 0, 1.]), side * -9)
        elif b.startswith('finger'):
            finger, part = int(b[6]), int(b[8])
            s = b[-2:]
            across = Rp @ (head['finger5-1' + s] - head['finger2-1' + s])
            along = Rp @ (head['finger3-1' + s] - head['wrist' + s])
            palm = np.cross(across, along) * side
            axis = np.cross(now, palm)
            if finger == 1:
                a = {1: 18, 2: 30, 3: 35}[part] if curl[s] > 40 else 6
                axis = np.cross(now, palm + along * -.2 + across * .9)
            else:
                a = curl[s] * (1, 1.25, .75)[part - 1]
            R = turn(axis, a)
        Rg = R @ Rp
        at = Rp @ head[b] + tp
        G[b] = (Rg, at - Rg @ head[b])
    out, sums = np.zeros_like(p), np.zeros(len(p))
    for b, (i, w) in FULL.items():
        R, t = G[b]
        np.add.at(out, i, (p[i] @ R.T + t) * w[:, None])
        np.add.at(sums, i, w)
    free = sums == 0
    R, t = G['head']
    out[free] = p[free] @ R.T + t
    out[~free] /= sums[~free, None]
    at = lambda b: G[b][0] @ head[b] + G[b][1]
    J = {'Hips': (at('upperleg01.L') + at('upperleg01.R')) / 2, 'Spine': at('spine04'), 'Chest': at('spine02'),
         'Neck': at('neck01'), 'Head': at('head')}
    for s in 'LR':
        J.update({'Arm' + s: at('upperarm01.' + s), 'Fore' + s: at('lowerarm01.' + s), 'Hand' + s: at('wrist.' + s),
                  'Leg' + s: at('upperleg02.' + s), 'Shin' + s: at('lowerleg01.' + s), 'Foot' + s: at('foot.' + s)})
    palm = [at('finger%d-1.R' % i) for i in (2, 3, 4, 5)]
    curled = [at('finger%d-3.R' % i) for i in (2, 3, 4, 5)]
    grip = (np.mean(palm, 0) + np.mean(curled, 0)) / 2
    return out, np.array([J[b] for b in BONES]), grip, palm[0] - palm[3]


# ---------------------------------------------------------------- the four men

KINDS = {
    'Scout': dict(race=(1, 0, 0), muscle=.25, weight=.0, beard=.0025, long=0, seed=1, skin=(196, 146, 116), hair=(46, 31, 22),
                  shirt=(66, 96, 122), cap=(34, 48, 66), denim=(62, 82, 118),
                  face={'head/head-oval': .5, 'nose/nose-hump-incr': .3, 'chin/chin-width-decr': .3}),
    'Ambush': dict(race=(0, 0, 1), muscle=.35, weight=.0, beard=.0045, long=.2, seed=2, skin=(168, 118, 88), hair=(24, 19, 17),
                   shirt=(84, 94, 60), cap=(50, 58, 38), denim=(66, 76, 92),
                   face={'head/head-rectangular': .35, 'cheek/l-cheek-bones-incr': .5, 'cheek/r-cheek-bones-incr': .5}),
    'Hunter': dict(race=(1, 0, 0), muscle=.7, weight=.12, beard=.008, long=.6, seed=3, skin=(206, 156, 128), hair=(96, 52, 28),
                   shirt=(122, 38, 32), cap=(36, 34, 36), denim=(48, 60, 88),
                   face={'head/head-square': .55, 'nose/nose-scale-horiz-incr': .35, 'chin/chin-width-incr': .5, 'forehead/forehead-scale-vert-incr': .2}),
    'Elite': dict(race=(.45, .55, 0), muscle=.85, weight=.05, beard=.0095, long=1, seed=4, skin=(140, 98, 74), hair=(78, 74, 72),
                  shirt=(40, 41, 46), cap=(134, 100, 40), denim=(36, 42, 56),
                  face={'head/head-age-incr': .55, 'head/head-rectangular': .3, 'nose/nose-hump-incr': .4, 'cheek/l-cheek-inner-decr': .4, 'cheek/r-cheek-inner-decr': .4}),
}


def shape(k):
    p = BASE.copy()
    for share, race in zip(k['race'], ('caucasian', 'african', 'asian')):
        if share: p += share * target(f'macrodetails/{race}-male-young')
    m, w, u = k['muscle'], k['weight'], 'macrodetails/universal-male-young-'
    p += (1 - m) * (1 - w) * target(u + 'averagemuscle-averageweight') + m * (1 - w) * target(u + 'maxmuscle-averageweight')
    p += w * target(u + 'averagemuscle-maxweight')
    p += .5 * target('macrodetails/proportions/male-young-averagemuscle-averageweight-idealproportions')
    for name, amount in k['face'].items(): p += amount * target(name)
    p *= [-1, 1, 1]
    return p


used = np.unique(QUADS)
ref = shape(KINDS['Scout'])
SCALE = 1.735 / np.ptp(ref[used, 1])
CURL = {'.R': 66, '.L': 17}
P0, RIGJ, GRIP, GRIPDIR = pose(ref * SCALE, CURL)
QUADS_U = QUADS[:, ::-1]  # Mirroring turned the faces inside out.
QUADUV_U = QUAD_UV[:, ::-1]
floor = P0[used, 1].min() - .026  # Room for the sole.
shift = np.array([0, floor, RIGJ[B['Hips'], 2]])
P0 -= shift; RIGJ -= shift; GRIP -= shift
J = {b: RIGJ[i] for b, i in B.items()}
if (normals(P0, QUADS_U)[used] * (P0[used] - P0[used].mean(0))).sum() < 0: raise SystemExit('inside out')

# ---------------------------------------------------------------- where each garment ends, on the reference body

dominant = W.argmax(1)
arm_t = np.zeros(len(BASE)); shin_y = P0[:, 1]
for s in 'LR':
    a, b = J['Arm' + s], J['Fore' + s]
    on = W[:, B['Arm' + s]] + W[:, B['Fore' + s]] + W[:, B['Hand' + s]] > .5
    arm_t[on] = ((P0[on] - a) @ (b - a)) / ((b - a) @ (b - a))
is_arm = np.isin(dominant, [B[x] for x in ('ArmL', 'ForeL', 'HandL', 'ArmR', 'ForeR', 'HandR')])
is_leg = np.isin(dominant, [B[x] for x in ('LegL', 'ShinL', 'FootL', 'LegR', 'ShinR', 'FootR')])
WAIST = J['Hips'][1] + .055
HEM = J['FootL'][1] + .012
NECK = J['Neck']
collar = P0[:, 1] - (NECK[1] + .018 - .42 * (P0[:, 2] - NECK[2]))
SLEEVE = .62
face_v = QUADS
c = lambda x: x[face_v].mean(1)
fy = c(P0[:, 1])
farm = c(is_arm.astype(float)) > .5
fhead = c(collar) > 0
fhead &= ~farm & (fy > NECK[1] - .12)
ffoot = ~farm & (fy < HEM - .03)
fshirt = ~fhead & np.where(farm, c(arm_t) < SLEEVE, fy > WAIST)
fdenim = ~farm & ~fshirt & ~fhead & (fy > HEM)
fskin = (~farm & (c(collar) > -.035) & (fy > NECK[1] - .12)) | (farm & (c(arm_t) > SLEEVE - .12))
uvc = UV[QUAD_UV].mean(1)
mouth_bag = (uvc[:, 0] > .75) & (uvc[:, 1] < .15)
fskin &= ~mouth_bag

eyeL = P0[RIG['joints'][RIG['bones']['eye.L']['head']]].mean(0)
eyeR = P0[RIG['joints'][RIG['bones']['eye.R']['head']]].mean(0)
EYES = (eyeL + eyeR) / 2
CAPLINE = EYES[1] + .036
capcut = P0[:, 1] - (CAPLINE + .028 + .12 * (P0[:, 2] - EYES[2]))
fskin &= ~(c(capcut) > 0) | farm  # Nothing under the cap is ever seen.

lips = np.linalg.norm(sum(np.abs(target('mouth/mouth-%slip-volume-incr' % x)) for x in ('upper', 'lower')), axis=1)
lips /= lips.max()


def head_masks(P):
    """Soft masks over the reference head, used both to raise the mesh and to paint it."""
    e = EYES
    x, y, z = np.abs(P0[:, 0]), P0[:, 1] - e[1], P0[:, 2] - e[2]
    face = fade(P0[:, 1], NECK[1] + .01, NECK[1] + .05)
    # The beard line runs from the sideburn, down the cheek, to just above the lip.
    line = np.interp(x, [0, .02, .03, .045, .058, .068, .08], [-.050, -.050, -.062, -.056, -.032, .0, .01])
    beard = fade(line - y, -.004, .006) * fade(z, -.085, -.05)
    under = fade(y, -.165 + .02, -.122 + .02)
    beard *= under * (1 - fade(lips, .12, .4))
    soul = np.exp(-((x - .017) / .008) ** 2 - ((y + .083) / .006) ** 2)  # The bare corners under the lip.
    beard *= 1 - .7 * soul
    scalp = fade(-z, .055, .07) * fade(y, -.075, -.055) + fade(x, .058, .066) * fade(y, .0, .012) * fade(-z, .02, .035)
    scalp = np.clip(np.maximum(scalp, fade(y, .052, .062)), 0, 1)
    ear = fade(x, .0725, .077) * fade(-z, .02, .04) * fade(y, -.05, -.04)
    return beard * (1 - ear) * face, scalp * (1 - ear) * face, ear


BEARD, SCALP, EAR = head_masks(P0)


def folds(p, garment):
    """Cloth creases in metres. Used on the mesh and, finer, in the normal map."""
    q = np.array(p)
    if garment == DENIM:
        h = np.zeros(len(q))
        for s in 'LR':
            near = (q[:, 0] < 0) == (s == 'L')
            knee, hem = J['Shin' + s][1], HEM
            env = .55 * np.exp(-((q[:, 1] - knee) / .075) ** 2) + 1.0 * np.exp(-((q[:, 1] - hem - .03) / .075) ** 2) \
                + .6 * np.exp(-((q[:, 1] - J['Hips'][1] + .06) / .07) ** 2) + .1
            r = ridge(np.stack([q[:, 0] * 7, q[:, 1] * 25 + q[:, 2] * 6 * np.sign(q[:, 0]), q[:, 2] * 7], 1), 5) ** 2
            h += near * env * r
        return h * .009
    r = ridge(np.stack([q[:, 0] * 6 + q[:, 1] * 7, q[:, 1] * 9 - np.abs(q[:, 0]) * 22, q[:, 2] * 7], 1), 9) ** 2
    r2 = ridge(np.stack([q[:, 0] * 15, q[:, 1] * 4, q[:, 2] * 15], 1), 13) ** 2
    low = fade(-q[:, 1], -J['Chest'][1] - .05, -WAIST)
    return .0055 * r * (.35 + .65 * low) + .004 * r2 * low


def dress(P, k):
    """Moves copies of the body outwards into cloth. Returns the shirt and the jeans as full-size vertex sets."""
    soft = smooth(P, 14)
    n = normals(soft, QUADS_U)
    y = P0[:, 1]
    shirt = smooth(P, 34)
    ns = normals(shirt, QUADS_U)
    chest = J['Chest'][1] + .05
    ease = np.where(is_arm, .005 + .015 * fade(arm_t, .1, SLEEVE), .010 + .018 * fade(chest - y, 0, chest - WAIST))
    ease = L @ (L @ ease)
    shirt = shirt + ns * (ease + folds(P0, SHIRT))[:, None]
    jeans = soft.copy()
    for s in 'LR':
        on = W[:, B['Leg' + s]] + W[:, B['Shin' + s]] + W[:, B['Foot' + s]]
        knee, foot, hip = J['Shin' + s], J['Foot' + s], J['Leg' + s]
        axis = np.where(y[:, None] < knee[1], foot + (knee - foot) * ((y - foot[1]) / (knee[1] - foot[1]))[:, None],
                        knee + (hip - knee) * ((y - knee[1]) / (hip[1] - knee[1]))[:, None])
        axis[:, 2] -= .016 * fade(knee[1] - y, .0, .12)
        out = soft - axis; out[:, 1] = 0
        r = np.linalg.norm(out, axis=1)
        want = np.interp(y, [HEM, HEM + .12, knee[1] - .05, knee[1] + .1], [.068, .066, .066, .068])
        pull = .72 * fade(knee[1] + .14 - y, 0, .16) * fade(on, .5, .9)
        jeans += out / np.maximum(r, 1e-6)[:, None] * (np.maximum(want - r, 0) * pull)[:, None]
    jeans += n * (.009 + .004 * fade(J['ShinL'][1] - y, 0, .3) + folds(P0, DENIM))[:, None]
    # Hems are cut straight.
    for s in 'LR':
        a, d = J['Arm' + s], J['Fore' + s] - J['Arm' + s]
        edge = is_arm & (np.abs(arm_t - SLEEVE) < .1) & ((P0[:, 0] < 0) == (s == 'L'))
        t = ((shirt - a) @ d) / (d @ d)
        near = boundary(fshirt) & edge
        shirt[near] += (SLEEVE - t[near])[:, None] * d
    rim = boundary(fshirt) & ~is_arm & (y < NECK[1] - .2)
    shirt[rim, 1] = WAIST - .045
    inner = boundary(fdenim)
    jeans[inner & (y < J['ShinL'][1]), 1] = HEM - .035
    jeans[inner & (y > J['Hips'][1]), 1] = WAIST + .01
    neck = boundary(fshirt) & ~is_arm & (y > NECK[1] - .2)
    level = NECK[1] + .018 - .42 * (P[:, 2] - NECK[2])
    shirt[neck, 1] = level[neck] - .004
    shirt[neck] -= ns[neck] * .008  # The collar hugs the neck.
    return shirt, jeans


def boundary(mask):
    inside = np.zeros(len(BASE), int); outside = np.zeros(len(BASE), int)
    np.add.at(inside, QUADS[mask].ravel(), 1); np.add.at(outside, QUADS[~mask].ravel(), 1)
    return (inside > 0) & (outside > 0)


# ---------------------------------------------------------------- parts that are not body

class Parts:
    def __init__(self): self.p, self.uv, self.q, self.region, self.bone = [], [], [], [], []

    def grid(self, points, uv_box, region, bone, flip=False, wrap=False):
        """points: rows x columns x 3. uv_box: left, bottom, right, top."""
        points = np.asarray(points, float); rows, cols = points.shape[:2]
        first = sum(len(x) for x in self.p)
        u, v = np.meshgrid(np.linspace(uv_box[0], uv_box[2], cols), np.linspace(uv_box[1], uv_box[3], rows))
        self.p.append(points.reshape(-1, 3)); self.uv.append(np.stack([u, v], -1).reshape(-1, 2))
        self.region += [region] * rows * cols; self.bone += [bone] * rows * cols
        r, c = np.meshgrid(np.arange(rows - 1), np.arange(cols - 1), indexing='ij')
        a = first + (r * cols + c).ravel()
        q = np.stack([a, a + 1, a + cols + 1, a + cols], 1)
        self.q.append(q[:, ::-1] if flip else q)

    def box(self, center, size, uv_box, region, bone, tilt=np.eye(3)):
        h = np.array(size) / 2
        for ax in range(3):
            for s in (-1, 1):
                n = np.zeros(3); n[ax] = s
                u = np.zeros(3); u[(ax + 1) % 3] = 1
                w = np.cross(n, u)
                pts = [[center + tilt @ ((n + u * a + w * b) * h) for a in (-1, 1)] for b in (-1, 1)]
                self.grid(pts, uv_box, region, bone)


UV_CAP, UV_PEAK = (.752, .012, .932, .092), (.752, .098, .932, .142)
UV_BOOT, UV_SHAFT, UV_SOLE = (.02, .008, .17, .1), (.21, .008, .355, .056), (.21, .064, .355, .086)
UV_BELT, UV_METAL, UV_EYE = (.60, .955, .92, .985), (.61, .925, .63, .945), (.86, .845, .98, .925)


def boots(parts, joints):
    for s, side in (('L', -1), ('R', 1)):
        foot = joints['Foot' + s]
        yaw = turn(np.array([0, 1., 0]), side * 7)
        to = lambda x, y, z: yaw @ np.array([x * side, y, z]) + [foot[0], 0, foot[2] - .012]
        bone = B['Foot' + s]
        z = np.array([-.082, -.080, -.070, -.05, -.02, .01, .04, .07, .1, .13, .158, .18, .194, .2015, .203])
        half = np.interp(z, [-.082, -.078, -.06, -.02, .04, .10, .135, .17, .19, .2, .203], [.006, .02, .033, .036, .037, .046, .05, .046, .034, .018, .004])
        mid = np.interp(z, [-.08, .03, .12, .2], [.002, .002, .003, -.006])
        top = np.interp(z, [-.082, -.078, -.06, -.03, .01, .05, .09, .13, .165, .19, .203], [.045, .075, .115, .135, .135, .108, .082, .066, .062, .052, .036])
        top = np.minimum(top, foot[1] + .012)  # Never up through the jeans.
        rows = []
        for zz, w, m, t in zip(z, half, mid, top):
            row = []
            for a in np.linspace(-.12, np.pi + .12, 17):
                cx, sy = np.cos(a), np.sin(a)
                narrow = 1 - .42 * fade(max(sy, 0) * t, .05, .13)
                row.append(to(m + w * np.sign(cx) * abs(cx) ** .72 * narrow, .024 + (t - .024) * max(sy, -.1) ** .8 if sy > 0 else .02, zz))
            rows.append(row)
        parts.grid(rows, UV_BOOT, BOOT, bone, flip=side < 0)
        # Shaft, mostly inside the jeans.
        rows = [[to(np.cos(a) * r, y, np.sin(a) * r * 1.12 - .012 + zz) for a in np.linspace(0, 2 * np.pi, 15)]
                for y, r, zz in ((foot[1] - .005, .036, .002), (foot[1] + .012, .03, 0), (foot[1] + .025, .024, -.002))]
        parts.grid(rows, UV_SHAFT, BOOT, bone, flip=side > 0)
        # Sole with a heel.
        zs = np.concatenate([z, z[::-1]]); xs = np.concatenate([mid + half + .005, (mid - half - .005)[::-1]])
        zs = zs * 1.02 + .0005
        zs, xs = np.append(zs, zs[0]), np.append(xs, xs[0])
        arch = lambda zz: .009 * fade(zz, -.012, .004) * (1 - fade(zz, .05, .075))
        rings = [[to(x, .031, zz) for x, zz in zip(xs, zs)], [to(x * 1.02, .026, zz) for x, zz in zip(xs, zs)],
                 [to(x * 1.0, arch(zz), zz) for x, zz in zip(xs, zs)], [to(x * .05, arch(zz), zz * .98) for x, zz in zip(xs, zs)]]
        parts.grid(rings, UV_SOLE, SOLE, bone, flip=side < 0)
        for i in range(6):  # Laces.
            zz = .035 + i * .0155
            yy = np.interp(zz, z, top) + .0005
            slope = turn(yaw @ np.array([1., 0, 0]), 40) @ yaw
            parts.box(to(.002, yy, zz), (.044, .0045, .006), (.21, .094, .24, .1), CAP, bone, slope @ turn(np.array([0, 1., 0]), 14 * (-1) ** i))


def cap(parts, P):
    head = P[used][(P0[used, 1] > CAPLINE - .02) & ~is_arm[used]]
    cx, cz = 0, (head[:, 2].min() + head[:, 2].max()) / 2
    ang = np.linspace(-np.pi, np.pi, 33)
    top = P[used, 1].max()
    rel = head - [cx, 0, cz]
    a = np.arctan2(rel[:, 0], rel[:, 2]); r = np.hypot(rel[:, 0], rel[:, 2])
    band = np.abs(head[:, 1] - CAPLINE - .016) < .032
    ear = np.abs(rel[:, 0]) > .083
    rad = np.array([r[band & ~ear & (np.abs(np.angle(np.exp(1j * (a - t)))) < .22)].max() for t in ang])
    rad = np.convolve(np.r_[rad[-4:-1], rad, rad[1:4]], np.ones(5) / 5, 'same')[3:-3] + .0085
    rad[-1] = rad[0]
    low = lambda t: CAPLINE + .010 * np.cos(t) - .006
    tall = top + .017 - CAPLINE
    rows = []
    for f, h in ((.975, -.0), (1, .002), (1.012, .16), (1.0, .36), (.955, .56), (.86, .75), (.68, .9), (.42, .98), (.16, 1.005), (.0, 1.01)):
        rows.append([[cx + np.sin(t) * R * f, CAPLINE - .006 + .010 * np.cos(t) * f + tall * h, cz + np.cos(t) * R * f - .006 * h] for t, R in zip(ang, rad)])
    parts.grid(rows, UV_CAP, CAP, B['Head'])
    t = np.linspace(-1.02, 1.02, 17)
    R = np.interp(t, ang, rad)
    for lift, flip in ((0, False), (-.0035, True)):
        rows = []
        for e in np.linspace(0, 1, 6):
            reach = .074 * np.cos(t / 1.02 * np.pi / 2) ** .55 * e
            x = np.sin(t) * (R - .003); z = np.cos(t) * (R - .003) + reach
            y = low(t) + .007 - .11 * (np.abs(x) / .08) ** 2 * .04 * (1 + 2 * e) - .012 * e + lift * (1 if 0 < e < 1 else .2)
            rows.append(np.stack([cx + x, y, cz + z], 1))
        parts.grid(rows, UV_PEAK, CAP, B['Head'], flip=flip)
    parts.box(np.array([0, top + .0125, cz - .006]), (.012, .006, .012), (.80, .05, .81, .055), CAP, B['Head'])


def belt(parts, jeans):
    v = np.unique(QUADS[fdenim]); q = jeans[v]
    q = q[(q[:, 1] > WAIST - .06)]
    ang = np.linspace(-np.pi, np.pi, 41)
    mid = np.array([0, 0, (q[:, 2].min() + q[:, 2].max()) / 2])
    a = np.arctan2(q[:, 0], q[:, 2] - mid[2]); r = np.hypot(q[:, 0], q[:, 2] - mid[2])
    rad = np.array([r[np.abs(np.angle(np.exp(1j * (a - t)))) < .16].max() for t in ang]); rad[-1] = rad[0]
    rows = [[mid + [np.sin(t) * (R + o), y, np.cos(t) * (R + o)] for t, R in zip(ang, rad)]
            for y, o in ((WAIST - .040, .0), (WAIST - .039, .005), (WAIST - .003, .005), (WAIST - .002, .0))]
    parts.grid(rows, UV_BELT, BELT, B['Hips'])
    front = mid + [0, WAIST - .021, np.interp(0, ang, rad) + .006]
    parts.box(front, (.052, .042, .006), UV_METAL, METAL, B['Hips'])
    parts.box(front + [0, 0, .002], (.034, .026, .006), UV_BELT, BELT, B['Hips'])


def eyes(parts, P):
    """Simple balls: the lids do the shaping."""
    for s in 'LR':
        g = np.unique([a[0] for f in FACES['helper-%s-eye' % s.lower()] for a in f])
        ball = P[g]
        center = (ball.min(0) + ball.max(0)) / 2; r = np.ptp(ball, axis=0).max() / 2
        center = P[RIG['joints'][RIG['bones']['eye.' + s]['head']]].mean(0) * .0 + center
        rows, uv = [], []
        for i, th in enumerate(np.linspace(0.0, 1.75, 11)):
            bulge = 1 + .045 * np.exp(-(th / .33) ** 2)
            rows.append([center + r * bulge * np.array([np.sin(th) * np.cos(a), np.sin(th) * np.sin(a), np.cos(th)]) for a in np.linspace(0, 2 * np.pi, 17)])
        parts.grid(rows, UV_EYE, EYE, B['Head'], flip=True)


# ---------------------------------------------------------------- assembling one man

def split(points, normal, weights, quads, quad_uv, region):
    key = np.stack([quads.ravel(), quad_uv.ravel()], 1)
    unique, index = np.unique(key, axis=0, return_inverse=True)
    index = np.asarray(index).ravel()
    v = unique[:, 0]
    q = index.reshape(-1, 4)
    return dict(p=points[v], n=normal[v], uv=UV[unique[:, 1]], w=weights[v], ref=P0[v], v=v,
                region=np.full(len(v), region), q=q)


def person(k):
    raw, joints, _, _ = pose(shape(k) * SCALE, CURL)
    raw -= shift; joints -= shift
    raw += W @ (RIGJ - joints)  # Everyone shares one skeleton.
    n = normals(raw, QUADS_U)
    # Hair and beard stand up from the skin.
    rough = noise(P0 * 260, 3) - .4
    lift = BEARD * (k['beard'] + .3 * k['beard'] * rough) + SCALP * .006 * (1 + .5 * rough)
    chin = np.exp(-((P0[:, 0]) / .03) ** 2) * BEARD * fade(P0[:, 2], EYES[2] - .03, EYES[2] + .01) * fade(EYES[1] - P0[:, 1], .085, .115)
    P = raw + n * lift[:, None] + np.array([0, -.75, .35]) * (chin * k['long'] * .022)[:, None]
    P = np.where((BEARD > .02)[:, None], .5 * P + .5 * (L @ P), P)
    n = normals(P, QUADS_U)
    shirt, jeans = dress(raw, k)
    pieces = [split(P, n, W, QUADS_U[fskin], QUADUV_U[fskin], SKIN),
              split(shirt, normals(shirt, QUADS_U[fshirt]), W, QUADS_U[fshirt], QUADUV_U[fshirt], SHIRT),
              split(jeans, normals(jeans, QUADS_U[fdenim]), W, QUADS_U[fdenim], QUADUV_U[fdenim], DENIM)]
    parts = Parts()
    boots(parts, J); cap(parts, P); belt(parts, jeans); eyes(parts, P)
    pp, q = np.concatenate(parts.p), np.concatenate(parts.q)
    # Weld for shading, so seams stay invisible.
    _, weld = np.unique(np.round(pp, 5), axis=0, return_inverse=True); weld = np.asarray(weld).ravel()
    a = np.cross(pp[q[:, 2]] - pp[q[:, 0]], pp[q[:, 3]] - pp[q[:, 1]]); acc = np.zeros((weld.max() + 1, 3))
    for i in range(4): np.add.at(acc, weld[q[:, i]], a)
    region = np.array(parts.region)
    pn = acc[weld]; pn /= np.maximum(np.linalg.norm(pn, axis=1, keepdims=True), 1e-12)
    pw = np.zeros((len(pp), len(BONES))); pw[np.arange(len(pp)), parts.bone] = 1
    pieces.append(dict(p=pp, n=pn, uv=np.concatenate(parts.uv), w=pw, ref=pp, v=np.full(len(pp), -1), region=region, q=q))
    out, first = {}, 0
    for name in ('p', 'n', 'uv', 'w', 'ref', 'v', 'region'): out[name] = np.concatenate([x[name] for x in pieces])
    quads = []
    for x in pieces: quads.append(x['q'] + first); first += len(x['p'])
    out['q'] = np.concatenate(quads)
    out['tri'] = np.concatenate([out['q'][:, [0, 1, 2]], out['q'][:, [0, 2, 3]]])
    t = out['tri']; area = np.linalg.norm(np.cross(out['p'][t[:, 1]] - out['p'][t[:, 0]], out['p'][t[:, 2]] - out['p'][t[:, 0]]), axis=1)
    out['ok'] = area > 1e-10
    # Creases collect shadow; ridges catch wear.
    fine, wide = smooth(P, 5, True), smooth(P, 30, True)
    v = out['v']; cav = np.zeros(len(v)); on = (v >= 0) & (out['region'] == SKIN)
    cav[on] = np.clip(((P - fine) * n).sum(1)[v[on]] / .0012, -1, 1) * .5 + np.clip(((P - wide) * n).sum(1)[v[on]] / .006, -1, 1) * .5
    out['cavity'] = cav
    return out


# ---------------------------------------------------------------- painting

def raster(m, attributes, size=SIZE):
    """Interpolates per-vertex values over the texture. Later triangles win, so cloth covers skin."""
    out = np.zeros((size, size, attributes.shape[1]), np.float32); filled = np.zeros((size, size), bool)
    uv = np.stack([m['uv'][:, 0] * size - .5, (1 - m['uv'][:, 1]) * size - .5], 1)
    for t in m['tri']:
        a, b, c = uv[t]
        lo = np.maximum(np.floor(np.minimum(np.minimum(a, b), c)).astype(int), 0)
        hi = np.minimum(np.ceil(np.maximum(np.maximum(a, b), c)).astype(int), size - 1)
        d = (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])
        if abs(d) < 1e-9: continue
        x, y = np.meshgrid(np.arange(lo[0], hi[0] + 1), np.arange(lo[1], hi[1] + 1))
        w1 = ((x - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (y - a[1])) / d
        w2 = ((b[0] - a[0]) * (y - a[1]) - (x - a[0]) * (b[1] - a[1])) / d
        inside = (w1 >= -.02) & (w2 >= -.02) & (w1 + w2 <= 1.02)
        if not inside.any(): continue
        va, vb, vc = attributes[t]
        w1, w2 = w1[inside][:, None], w2[inside][:, None]
        out[y[inside], x[inside]] = va * (1 - w1 - w2) + vb * w1 + vc * w2
        filled[y[inside], x[inside]] = True
    return out, filled


def tile(name, p, n, metres):
    im = np.asarray(Image.open(f'{TEX}/{name}_color.jpg').convert('L').resize((1024, 1024)), np.float32)
    im = im / gaussian_filter(im, 60, mode='wrap')
    w = np.abs(n) ** 6; w /= w.sum(1, keepdims=True)
    at = lambda a, b: im[(b / metres * 1024).astype(int) % 1024, (a / metres * 1024).astype(int) % 1024]
    return at(p[:, 2], p[:, 1]) * w[:, 0] + at(p[:, 0], p[:, 2]) * w[:, 1] + at(p[:, 0], p[:, 1]) * w[:, 2]


def brow(p):
    x, y, z = np.abs(p[:, 0]), p[:, 1] - EYES[1], p[:, 2] - EYES[2]
    line = np.interp(x, [.008, .016, .036, .052], [.0165, .019, .0245, .017])
    thick = np.interp(x, [.006, .012, .034, .054], [.0025, .0044, .0036, .001])
    return fade(thick - np.abs(y - line), -.0012, .0014) * fade(x, .005, .011) * (1 - fade(x, .049, .056)) * fade(z, -.02, 0)


def paint(m, k):
    head = np.stack([BEARD, SCALP, EAR, fade(lips, .3, .62)], 1)
    mask = np.zeros((len(m['v']), 4)); on = m['v'] >= 0; mask[on] = head[m['v'][on]]
    mask[m['region'] != SKIN] = 0
    onehot = np.zeros((len(m['v']), 9)); onehot[np.arange(len(m['v'])), m['region']] = 1
    buffer, filled = raster(m, np.concatenate([m['ref'], m['n'], mask, m['cavity'][:, None], onehot, m['uv']], 1))
    b = buffer[filled].astype(float)
    p, n, (beard, scalp, ear, lip), cav, region, uv = b[:, :3], b[:, 3:6], b[:, 6:10].T, b[:, 10], b[:, 11:20].argmax(1), b[:, 20:22]
    n = n / np.maximum(np.linalg.norm(n, axis=1, keepdims=True), 1e-6)
    color = np.zeros((len(b), 3)); height = np.zeros(len(b))
    hair = np.array(k['hair'], float); tone = np.array(k['skin'], float)

    # Under the cloth edges the same texels are seen as skin.
    level = p[:, 1] - (NECK[1] + .018 - .42 * (p[:, 2] - NECK[2]))
    bare = (level > -.001) & (np.abs(p[:, 0]) < .1)
    for x in 'LR':
        a, d = J['Arm' + x], J['Fore' + x] - J['Arm' + x]
        bare |= ((p[:, 0] < 0) == (x == 'L')) & (np.abs(p[:, 0]) > .15) & (((p - a) @ d) / (d @ d) > SLEEVE)
    region = np.where((region == SHIRT) & bare, SKIN, region)

    # Skin.
    e = p - EYES
    blotch = noise(p * 45, 21) - .5; fine = noise(p * 900, 22) - .5; mid = noise(p * 190, 23) - .5
    c = tone * (1 + .1 * blotch + .07 * mid + .06 * fine)[:, None]
    ax = np.abs(e[:, 0])
    blush = .75 * np.exp(-((ax - .042) / .02) ** 2 - ((e[:, 1] + .035) / .02) ** 2) * fade(e[:, 2], -.03, 0) \
        + .9 * np.exp(-(ax / .014) ** 2 - ((e[:, 1] + .038) / .014) ** 2) * fade(e[:, 2], 0, .015) + .7 * ear
    hands = fade(J['HandL'][1] - p[:, 1], -.02, .06) * (p[:, 1] > .6)
    blush = np.clip(blush + .35 * hands * (noise(p * 60, 24)), 0, 1)
    c = c * (1 - blush[:, None] * np.array([.02, .15, .15]))
    c *= (1 + .26 * np.minimum(cav, 0) + .07 * np.maximum(cav, 0))[:, None]
    lids = np.exp(-(np.hypot(ax - abs(eyeL[0] - eyeR[0]) / 2, e[:, 1] * 1.25) / .019) ** 4) * fade(e[:, 2], -.015, 0)
    c *= 1 - lids[:, None] * np.array([.16, .22, .2])
    lipc = tone * [.84, .69, .67] * (1 + .1 * mid + .08 * np.minimum(cav, 0))[:, None]
    c += (lipc - c) * (lip * fade(e[:, 2], 0, .01))[:, None]
    # Hair: strands run down the face and back over the scalp.
    strand = noise(np.stack([p[:, 0] * 1500, p[:, 1] * 110, p[:, 2] * 1500], 1), 31)
    strand2 = noise(np.stack([p[:, 0] * 620, p[:, 1] * 60, p[:, 2] * 620], 1), 32)
    hairc = hair * (.45 + .75 * strand + .55 * strand2)[:, None]
    grey = fade(noise(p * 500, 35), .62, .75) * (.5 if k['seed'] == 4 else .06)
    hairc = hairc * (1 - grey[:, None]) + 150 * grey[:, None]
    full = min(1, .45 + k['beard'] * 90)
    ragged = noise(p * np.array([700, 260, 700]), 33) * .7 + noise(p * 120, 34) * .3
    cover = fade(beard * 1.55 - (1 - ragged) * .85, .0, .35) * full
    top = fade(scalp * 1.6 - (1 - ragged) * .7, .0, .3)
    br = brow(p); brows = fade(br * 1.45 - (1 - noise(p * np.array([600, 900, 600]), 36)) * .8, .0, .3) * .92
    c = c * (1 - .28 * (beard * (1 - cover)))[:, None]  # Shadow of stubble around the edges.
    for amount in (cover, top, brows): c += (hairc - c) * amount[:, None]
    grown = np.maximum(np.maximum(cover, top), brows)
    skin = region == SKIN
    color[skin] = c[skin]
    pores = noise(p * 1400, 25) * .00005 + noise(p * 480, 26) * .00006
    height += skin * np.where(grown > .3, (strand * .7 + strand2) * .0007 * grown, pores)

    # Shirt.
    s = region == SHIRT
    knit = tile('cotton_jersey', p, n, .16)
    crease = folds(p, SHIRT)
    shade = (.62 + .38 * knit) * (.84 + crease / .0095 * .26) * (1 + .1 * (noise(p * 14, 41) - .5))
    t = np.full(len(p), 9.)
    for x in 'LR':
        a, d = J['Arm' + x], J['Fore' + x] - J['Arm' + x]
        side = ((p[:, 0] < 0) == (x == 'L')) & (np.abs(p[:, 0]) > abs(J['ArmL'][0]) - .035) & (p[:, 1] < J['ArmL'][1] - .04) & (p[:, 1] > J['ForeL'][1])
        t = np.where(side, ((p - a) @ d) / (d @ d), t)
    sleeve = np.abs(t - SLEEVE + .085)
    lowhem = np.abs(p[:, 1] - WAIST + .012)
    collarline = p[:, 1] - (NECK[1] + .018 - .42 * (p[:, 2] - NECK[2]))
    collarline = np.where(np.abs(p[:, 0]) < .1, collarline, -9)
    rib = fade(collarline, -.026, -.023)
    stitch = np.maximum(np.maximum(fade(.012 - sleeve, .0, .006), fade(.0035 - np.abs(collarline + .026), 0, .0012)), 0)
    shade *= (1 - .3 * stitch) * (1 - .1 * rib) * (1 + rib * .1 * np.sin(p[:, 0] * 2600))
    color[s] = (np.array(k['shirt'], float) * shade[:, None])[s]
    height += s * (crease * .8 + knit * .00022 - stitch * .0005 + rib * .0008)

    # Jeans.
    d = region == DENIM
    weave = tile('denim_fabric', p, n, .17)
    crease = folds(p, DENIM)
    worn = np.zeros(len(p)); seam = np.zeros(len(p))
    for x in 'LR':
        side = (p[:, 0] < 0) == (x == 'L')
        knee, foot, hip = J['Shin' + x], J['Foot' + x], J['Leg' + x]
        cx = np.interp(p[:, 1], [foot[1], knee[1], hip[1]], [foot[0], knee[0], hip[0]])
        cz = np.interp(p[:, 1], [foot[1], knee[1], hip[1]], [foot[2], knee[2], hip[2]])
        worn += side * np.exp(-((p[:, 0] - cx) / .042) ** 2) * fade(p[:, 2] - cz, .01, .05) * fade(p[:, 1], knee[1] - .22, knee[1]) * (1 - fade(p[:, 1], hip[1] - .1, hip[1] + .04))
        seam = np.maximum(seam, side * fade(.0024 - np.abs(p[:, 2] - cz + .006), 0, .0012) * (np.abs(n[:, 0]) > .5) * (p[:, 1] < WAIST - .03))
    shade = (.2 + .8 * weave) * (.8 + crease / .0095 * .5) * (1 + .5 * worn) * (1 + .22 * (noise(p * 22, 51) - .5))
    fly = fade(.0018 - np.abs(np.abs(p[:, 0] - .012) - .012), 0, .0008) * (p[:, 1] > J['Hips'][1] - .045) * (p[:, 2] > 0)
    pocket_y = WAIST - .045 - .055 * fade(np.abs(p[:, 0]), .075, .14)
    pocket = fade(.0018 - np.abs(p[:, 1] - pocket_y), 0, .0009) * (np.abs(p[:, 0]) > .07) * (p[:, 2] > .02)
    bx = np.abs(p[:, 0]) - .082; by = p[:, 1] - (J['Hips'][1] - .035)
    square = np.maximum(np.abs(bx) - .058, np.abs(by + .012 * fade(.058 - np.abs(bx), .0, .058)) - .065)
    back = fade(.0018 - np.abs(square), 0, .0009) * (p[:, 2] < -.02)
    hem = fade(.0016 - np.abs(p[:, 1] - HEM + .012), 0, .0008)
    thread = np.maximum(np.maximum(fly, pocket), np.maximum(back, hem)) * (.6 + .4 * np.sign(np.sin((p[:, 0] + p[:, 1] + p[:, 2]) * 1500)))
    c = np.array(k['denim'], float) * shade[:, None]
    c += (np.array([150, 150, 160]) - c) * (.16 * worn * weave)[:, None]
    c *= (1 - .42 * seam)[:, None]
    c += (np.array([168, 116, 58]) - c) * (np.clip(thread, 0, 1) * .75)[:, None]
    color[d] = c[d]
    height += d * (crease * .75 + weave * .0004 - seam * .0012 + np.clip(thread, 0, 1) * .0003 - (np.abs(square) < .003) * .0002)

    # Leather, rubber, cotton twill and metal.
    leather = tile('brown_leather', p, n, .2)
    scuff = noise(p * 60, 61)
    l = (region == BOOT) | (region == BELT)
    shade = (.35 + .65 * leather) * (.75 + .45 * scuff)
    color[l] = (np.array([88, 56, 36]) * shade[:, None])[l]
    belts = region == BELT; color[belts] = (np.array([58, 38, 27]) * shade[:, None])[belts]
    height += l * leather * .0004
    r = region == SOLE; color[r] = (np.array([38, 34, 31]) * (.8 + .4 * scuff)[:, None])[r]
    q = region == CAP
    twill = 1 + .09 * np.sign(np.sin((uv[:, 0] - uv[:, 1]) * 2600)) + .12 * (noise(p * 400, 71) - .5)
    seams = fade(.0009 - np.abs((uv[:, 0] - UV_CAP[0]) % ((UV_CAP[2] - UV_CAP[0]) / 6) - .0009), 0, .0005) * (uv[:, 1] < UV_CAP[3] + .002)
    band = (np.abs((uv[:, 1] - UV_PEAK[1]) % .0062 - .003) < .0006) & (uv[:, 1] > UV_PEAK[1])
    color[q] = (np.array(k['cap'], float) * (twill * (1 - .35 * seams) * (1 - .2 * band) * (.88 + .2 * scuff))[:, None])[q]
    height += q * (-.0006 * seams - .0003 * band + .0001 * twill)
    m_ = region == METAL; color[m_] = np.array([176, 172, 160]) * (.8 + .3 * scuff[m_])[:, None]
    # Eyes: distance from the pupil runs up the texture cell.
    y = region == EYE
    out_ = (uv[:, 1] - UV_EYE[1]) / (UV_EYE[3] - UV_EYE[1]) * 1.75; around = (uv[:, 0] - UV_EYE[0]) / (UV_EYE[2] - UV_EYE[0]) * 2 * np.pi
    ray = noise(np.stack([np.cos(around) * 14, np.sin(around) * 14, out_ * 3], 1), 81)
    iris = np.array({1: (72, 98, 118), 2: (52, 30, 18), 3: (92, 84, 48), 4: (66, 40, 22)}[k['seed']], float)
    c = np.array([214, 204, 196]) * (1 - .22 * fade(out_, .6, 1.3))[:, None] * np.array([1, .97, .95])
    c += (iris * (.55 + .95 * ray)[:, None] * (1 + .5 * fade(out_, .2, .4))[:, None] - c) * (1 - fade(out_, .47, .52))[:, None]
    c *= (1 - .75 * np.exp(-((out_ - .49) / .05) ** 2))[:, None]
    c *= fade(out_, .17, .22)[:, None] * .97 + .03
    glint = np.exp(-((out_ * np.cos(around) - .16) / .07) ** 2 - ((out_ * np.sin(around) - .2) / .07) ** 2)
    c += (250 - c) * np.clip(glint * 1.2, 0, 1)[:, None]
    color[y] = c[y]

    image = np.zeros((SIZE, SIZE, 3), np.float32); image[filled] = np.clip(color, 0, 255)
    bump = np.zeros((SIZE, SIZE), np.float32); bump[filled] = height
    near = distance_transform_edt(~filled, return_distances=False, return_indices=True)
    return image[near[0], near[1]], bump[near[0], near[1]], filled


def normal_map(bump, metres_per_texel):
    dx = (np.roll(bump, -1, 1) - np.roll(bump, 1, 1)) / (2 * metres_per_texel)
    dy = (np.roll(bump, -1, 0) - np.roll(bump, 1, 0)) / (2 * metres_per_texel)
    n = np.stack([-dx, dy, np.ones_like(dx)], -1); n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return ((n * .5 + .5) * 255).astype(np.uint8)


def main():
    only = [a[7:] for a in sys.argv if a.startswith('--only=')]  # Paints one man; run several at once to save time.
    men = {name: person(k) for name, k in KINDS.items()}
    first = men['Scout']
    ok = np.all([m['ok'] for m in men.values()], 0)
    for m in men.values(): m['tri'] = m['tri'][ok]
    for name, m in men.items():
        if only and name not in only: continue
        image, bump, filled = paint(m, KINDS[name])
        Image.fromarray(image.astype(np.uint8)).save(f'{OUT}/Ninja{name}_Color.jpg', quality=93)
        if name == 'Hunter':
            step = 1.45 / SIZE  # The body spans about 1.45 m across the texture.
            Image.fromarray(normal_map(bump, step)).resize((1024, 1024), Image.LANCZOS).save(f'{OUT}/Ninja_Normal.png')
    if only and 'Scout' not in only: return
    with open(OUT + '/Ninjas.bytes', 'wb') as f:
        order = np.argsort(-first['w'], 1)[:, :4]
        top = np.take_along_axis(first['w'], order, 1); top /= top.sum(1, keepdims=True)
        f.write(struct.pack('<4i', len(BONES), len(first['p']), len(first['tri']) * 3, len(men)))
        f.write(RIGJ.astype('<f4').tobytes()); f.write(GRIP.astype('<f4').tobytes())
        f.write((GRIPDIR / np.linalg.norm(GRIPDIR)).astype('<f4').tobytes())
        f.write(first['uv'].astype('<f4').tobytes()); f.write(order.astype('<i4').tobytes()); f.write(top.astype('<f4').tobytes())
        f.write(first['tri'].astype('<i4').tobytes())
        for m in men.values(): f.write(m['p'].astype('<f4').tobytes()); f.write(m['n'].astype('<f4').tobytes())
    print(len(first['p']), 'vertices', len(first['tri']), 'triangles; head at', J['Head'].round(3), 'hips', J['Hips'].round(3), 'grip', GRIP.round(3))
    return men


if __name__ == '__main__': main()
