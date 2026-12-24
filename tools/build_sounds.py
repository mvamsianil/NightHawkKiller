"""Cuts the public-domain recordings into game sounds. See docs/third-party-assets.md.

Usage: python build_sounds.py <recordings folder> <output folder>
"""
import glob, sys
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, resample_poly

SRC, OUT = sys.argv[1:3]
RATE = 44100
rng = np.random.default_rng(3)


def load(path):
    a, r = sf.read(path, always_2d=True)
    a = a.mean(1)
    g = np.gcd(r, RATE)
    return resample_poly(a, RATE // g, r // g)


def band(a, kind, hz): return sosfilt(butter(2, hz, kind, fs=RATE, output='sos'), a)
def pitch(a, factor): return np.interp(np.arange(0, len(a) - 1, factor), np.arange(len(a)), a)


def save(name, a, peak=.95, tail=.06, start=.002):
    a = a - a.mean()
    a = a / np.abs(a).max() * peak
    n, m = int(tail * RATE), int(start * RATE)
    a[-n:] *= np.linspace(1, 0, n) ** 2
    a[:m] *= np.linspace(0, 1, m)
    sf.write(f'{OUT}/{name}.wav', a, RATE, subtype='PCM_16')


def shot(folder, name, near, seconds):
    a = load(glob.glob(f'{SRC}/fire/**/{folder}/{name}.wav', recursive=True)[0])
    i = int(near * RATE)
    i = i - int(.05 * RATE) + np.argmax(np.abs(a[i - int(.05 * RATE):i + int(.1 * RATE)]))
    cut = a[i - int(.006 * RATE):i + int(seconds * RATE)].copy()
    cut /= np.abs(cut).max()
    cut = np.tanh(cut * 2.6)  # The recordings have more range than a phone speaker.
    t = np.arange(len(cut)) / RATE
    cut *= np.where(t < .25, 1, np.exp(-(t - .25) * 3.5))
    return cut


shots = {'M9': ('Walther PPQ', 'X_39P', (1.40, 6.44), .9), 'Uzi': ('Carl Gustav M45', 'G_31P', (.30, 3.5), .7),
         'Ak47': ('AK-47', 'C_28P', (.60, 3.25), .9), 'Shotgun': ('Mossberg', 'N_30P', (1.69, 4.96), 1.1),
         'Sniper': ('Mosin Nagant', 'M_21P', (1.03, 5.01), 1.6)}
for gun, (folder, name, times, seconds) in shots.items():
    for i, near in enumerate(times): save(f'Shot{gun}{i + 1}', shot(folder, name, near, seconds), tail=.25, start=.001)

# A suppressed shot: the same recording without its crack, plus the slide moving.
reload = load(f'{SRC}/reload/pistol.wav')
quiet = band(shot('Walther PPQ', 'X_39P', 1.40, .22), 'low', 1500)
quiet *= np.exp(-np.arange(len(quiet)) / RATE * 26)
slide = band(reload[int(.09 * RATE):int(.21 * RATE)], 'high', 1200)
quiet = quiet / np.abs(quiet).max(); quiet[int(.018 * RATE):int(.018 * RATE) + len(slide)] += .22 * slide[:len(quiet) - int(.018 * RATE)]
save('Silenced', quiet, .8)

save('ReloadPistol', reload)
save('ReloadRifle', load(f'{SRC}/reload/rifle.wav'))
save('ReloadShotgun', load(f'{SRC}/reload/shotgun.wav'))
save('Switch', load(f'{SRC}/reload/gun1.wav')[int(.1 * RATE):int(.55 * RATE)], .7)
save('Dry', band(reload[int(.1 * RATE):int(.17 * RATE)], 'high', 900), .6, .03)

# Footsteps: a heel, then the sole a moment later, weighted like a man in boots.
def step(a, low, weight):
    a = a / np.abs(a).max()
    a = pitch(a, weight)
    toe = np.zeros(len(a) + int(.075 * RATE)); toe[:len(a)] += a; toe[int(.075 * RATE):] += .45 * band(a, 'low', 3000)
    return band(band(toe, 'low', low), 'high', 60)

stone = [load(p) for p in sorted(glob.glob(f'{SRC}/steps/a/*/ogg/*Stone*.ogg'))]
sand = [load(p) for p in sorted(glob.glob(f'{SRC}/steps/a/*/ogg/*Sand*.ogg'))]
leaves = load(f'{SRC}/steps/b/leaves01.ogg'); leaves /= np.abs(leaves).max()
wood = [load(f'{SRC}/steps/b/wood0{i}.ogg') for i in (1, 2, 3)]
for i, a in enumerate(stone):
    save(f'StepStone{i + 1}', step(a, 4200, .84), .8)
    save(f'StepConcrete{i + 1}', step(a, 2600, .74), .8)
for i, a in enumerate(sand):
    s = step(a, 5200, .86); n = min(len(s), len(leaves)); s[:n] += .25 * leaves[:n] * np.linspace(1, .3, n)
    save(f'StepGrass{i + 1}', s, .7)
for i in range(6): save(f'StepWood{i + 1}', step(wood[i % 3], 4500, .86 + .1 * (i // 3)), .85)

# Quiet places. Each loop runs into its own beginning.
def loop(name, make, seconds=12, peak=.5):
    n, x = int(seconds * RATE), int(1.5 * RATE)
    a = make(np.arange(n + x) / RATE)
    f = np.linspace(0, 1, x)
    a[:x] = a[:x] * np.sqrt(f) + a[n:] * np.sqrt(1 - f)
    a = a[:n] / np.abs(a[:n]).max() * peak
    sf.write(f'{OUT}/{name}.wav', a, RATE, subtype='PCM_16')

def wind(t, hz=500, gust=.6):
    a = band(band(rng.normal(size=len(t)), 'low', hz), 'high', 90)
    return a / np.abs(a).max() * (1 - gust + gust * (.5 + .5 * np.sin(2 * np.pi * t / 6 + np.sin(2 * np.pi * t / 12))))

def birds(t):
    a = .22 * wind(t, 900)
    for at, hz, count in ((.8, 3600, 5), (2.9, 4700, 3), (4.6, 3300, 7), (7.2, 5100, 4), (9.0, 3900, 6), (10.6, 4500, 3)):
        at += rng.uniform(0, .3)
        for k in range(count):
            i, n = int((at + k * .13) * RATE), int(.085 * RATE)
            s = np.arange(n) / RATE
            call = np.sin(2 * np.pi * (hz * s + 700 * np.sin(2 * np.pi * 17 * s) / 60 + (-1) ** k * 4200 * s * s)) * np.sin(np.pi * s / s[-1]) ** 2
            for echo, level in ((0, 1), (.07, .3), (.16, .15)):
                j = i + int(echo * RATE); a[j:j + n] += .33 * level * call * (.6 + .4 * rng.random())
    return a

def hum(t):
    a = sum(np.sin(2 * np.pi * h * t) * w for h, w in ((50, .5), (100, .4), (150, .12), (200, .08))) * .3 + .25 * wind(t, 700, .2)
    clank = load(f'{SRC}/reload/shotgun.wav'); clank = pitch(clank, .45)
    for at, level in ((3.1, .14), (8.4, .09)):
        i = int(at * RATE)
        for e in range(5): a[i + int(e * .11 * RATE):][:len(clank)] += level * .55 ** e * band(clank, 'low', 1600)[:len(a) - i - int(e * .11 * RATE)]
    return a

loop('AmbientGarden', birds)
loop('AmbientFactory', hum)
loop('AmbientHall', lambda t: wind(t, 320, .15) + .05 * np.sin(2 * np.pi * 120 * t), peak=.3)
loop('AmbientNight', lambda t: wind(t, 420, .8), peak=.45)

# Picking things up and healing.
click = load(f'{SRC}/reload/gun1.wav')[int(.15 * RATE):int(.4 * RATE)]
save('Pickup', click, .7)
zip_ = band(rng.normal(size=int(.5 * RATE)), 'high', 1800) * np.interp(np.arange(int(.5 * RATE)) / RATE, [0, .05, .2, .24, .3, .45, .5], [0, .5, .9, .05, .7, .5, 0])
zip_ *= .6 + .4 * np.sign(np.sin(2 * np.pi * 95 * np.arange(len(zip_)) / RATE))
save('Heal', zip_, .4)
print(len(glob.glob(OUT + '/*.wav')), 'sounds')
