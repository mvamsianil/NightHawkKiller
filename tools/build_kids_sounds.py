"""Makes the cartoon sounds from pure tones and noise, so nothing is recorded or borrowed.

    python tools/build_kids_sounds.py           the sounds of the five places
    python tools/build_kids_sounds.py effects   all other sounds: pops, splats, giggles. They come out slightly different from the ones in the game.
"""
import sys
import wave
from pathlib import Path

import numpy as np

RATE = 44100
OUT = Path(__file__).resolve().parent.parent / "NightHawkKiller/Assets/NightHawkKiller/Art/Sounds"
RNG = np.random.default_rng(11)


def clock(seconds):
    return np.arange(int(seconds * RATE)) / RATE


def tone(freq, t):
    """A sine whose pitch may change over time."""
    return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(freq, t.shape)) / RATE)


def noise(t, low, high):
    """Noise between two pitches."""
    spectrum = np.fft.rfft(RNG.standard_normal(len(t)))
    f = np.fft.rfftfreq(len(t), 1 / RATE)
    spectrum *= 1 / (1 + (low / np.maximum(f, 1)) ** 4) / (1 + (f / high) ** 4)
    n = np.fft.irfft(spectrum, len(t))
    return n / np.abs(n).max()


def bell(t, start, length):
    return np.where((t >= start) & (t < start + length), np.sin(np.pi * np.clip((t - start) / length, 0, 1)) ** 2, 0)


def fade(t, rise, fall):
    return np.minimum(1, t / rise) * np.exp(-t / fall)


def place(parts, seconds):
    out = np.zeros(int(seconds * RATE))
    for at, part in parts:
        i = int(at * RATE)
        out[i:i + len(part)] += part[:len(out) - i]
    return out


def save(name, sound, peak=0.8):
    sound = sound / np.abs(sound).max() * peak
    n = int(0.004 * RATE)
    sound[-n:] *= np.linspace(1, 0, n)
    with wave.open(str(OUT / f"{name}.wav"), "wb") as f:
        f.setparams((1, 2, RATE, 0, "NONE", ""))
        f.writeframes((sound * 32767).astype("<i2").tobytes())


def poof(pitch, seconds=0.2):
    """A cork popping out of a tube, with a puff of air."""
    t = clock(seconds)
    return tone(pitch * (1 + 1.6 * np.exp(-t * 60)), t) * fade(t, 0.002, 0.035) + 0.35 * noise(t, 500, 3500) * fade(t, 0.004, 0.04)


def splat(pitch):
    t = clock(0.3)
    wet = sum(tone(pitch * k * (1 + 0.8 * np.exp(-((t - s) * 50) ** 2)), t) * bell(t, s, 0.05) for k, s in ((1, 0.0), (1.5, 0.04), (0.8, 0.085), (1.9, 0.12)))
    return 0.8 * noise(t, 250, 2400) * fade(t, 0.002, 0.045) + 0.55 * wet


def voice(t, pitch, formants):
    """A small singing voice: overtones, louder near the pitches that make a vowel."""
    out = np.zeros(len(t))
    for h in range(1, 14):
        f = pitch * h
        gain = sum(g * np.exp(-((f - c) / w) ** 2) for c, w, g in formants) + 0.03 / h
        out += tone(f, t) * gain
    return out


EE = ((430, 180, 1.0), (2900, 420, 0.45), (3700, 500, 0.2))
OO = ((420, 170, 1.0), (1050, 260, 0.35))
AH = ((950, 300, 1.0), (1500, 300, 0.6), (3100, 500, 0.15))


def giggle(pitch, count, vowel):
    parts = []
    for i in range(count):
        t = clock(0.13)
        note = pitch * (1 - 0.035 * i) * (1 + 0.16 * np.sin(np.pi * t / 0.13))
        parts.append((i * 0.125 + 0.02 * (i % 2), voice(t, note, vowel) * bell(t, 0.02, 0.105) + 0.10 * noise(t, 1500, 6000) * bell(t, 0, 0.05)))
    return place(parts, count * 0.13 + 0.12)


def chime(notes, gap, seconds, ring=0.22):
    parts = []
    for i, note in enumerate(notes):
        t = clock(seconds - i * gap)
        parts.append((i * gap, (tone(note, t) + 0.35 * tone(note * 2, t) + 0.12 * tone(note * 4, t)) * fade(t, 0.003, ring)))
    return place(parts, seconds)


def boing(low, high, seconds):
    t = clock(seconds)
    bend = low + (high - low) * np.minimum(1, t / (seconds * 0.55)) + 45 * np.sin(2 * np.pi * 24 * t) * np.exp(-t * 5)
    return (tone(bend, t) + 0.3 * tone(bend * 2, t)) * fade(t, 0.005, seconds * 0.4)


def quiet_place(name, make, seconds=14, peak=0.42):
    """A loop that runs into its own beginning."""
    n, x = int(seconds * RATE), int(1.5 * RATE)
    t = np.arange(n + x) / RATE
    out = make(t)
    f = np.linspace(0, 1, x)
    out[:x] = out[:x] * np.sqrt(f) + out[n:] * np.sqrt(1 - f)
    out = out[:n] / np.abs(out[:n]).max() * peak
    with wave.open(str(OUT / f"{name}.wav"), "wb") as file:
        file.setparams((1, 2, RATE, 0, "NONE", ""))
        file.writeframes((out * 32767).astype("<i2").tobytes())


def breeze(t, high=600, gust=0.6):
    """Wind that comes and goes."""
    return noise(t, 90, high) * (1 - gust + gust * (0.5 + 0.5 * np.sin(2 * np.pi * t / 7 + 1.4 * np.sin(2 * np.pi * t / 14))))


def add(out, at, part, level=1.0, echo=0.0):
    for wait, share in ((0, 1.0), (0.09, echo), (0.21, echo * 0.5)):
        i = int((at + wait) * RATE)
        if share and i < len(out):
            out[i:i + len(part)] += level * share * part[:len(out) - i]


def bird(pitch, count, gap=0.13, sweep=900):
    """A few short whistles."""
    t = clock(0.09)
    return place([(k * gap, tone(pitch * RNG.uniform(0.96, 1.05) + (-1) ** k * sweep * (t / 0.09 - 0.5), t) * bell(t, 0, 0.09) * RNG.uniform(0.6, 1)) for k in range(count)], count * gap + 0.1)


def calls(out, birds, level):
    for at, pitch, count in birds:
        add(out, at + RNG.uniform(0, 0.3), bird(pitch, count), level, 0.3)


def courtyard(t):
    out = 0.16 * breeze(t, 900)
    drops = noise(t, 900, 3200) * np.maximum(0, noise(t, 0.5, 14)) ** 1.5  # Water running into a stone bowl.
    out += 0.3 * drops / np.abs(drops).max()
    for at, note in ((1.2, 1047), (1.75, 1319), (5.1, 1568), (5.5, 1175), (6.2, 1047), (10.4, 1319), (10.8, 1760), (11.6, 1175)):  # Chimes in the wind.
        add(out, at, chime((note,), 0, 2.2, 0.7), 0.16, 0.25)
    calls(out, ((3.4, 3900, 4), (8.2, 4600, 3), (12.6, 3500, 5)), 0.2)
    return out


def market(t):
    out = 0.1 * breeze(t, 500, 0.2)
    for i in range(14):  # Many people talking far away: only the rise and fall of voices, no words.
        pitch = 115 + 13 * i + 14 * noise(t, 0.2, 2.5)
        syllables = np.maximum(0, noise(t, 0.6, 5)) ** 0.8
        source = sum(tone(pitch * h, t) / h ** 1.2 for h in (1, 2, 3, 4, 5, 7))
        out += 0.055 * source * syllables * (0.6 + 0.4 * np.sin(2 * np.pi * t / 14 * (1 + i % 3) + i))
    for at, count in ((2.1, 2), (6.9, 3), (11.8, 2)):  # The bell of a bicycle.
        for k in range(count):
            add(out, at + k * 0.16, chime((2350, 2960), 0, 0.5, 0.12), 0.09, 0.4)
    for at in (4.4, 9.3):  # A small brass bell.
        add(out, at, chime((830, 1246), 0, 2.4, 0.8), 0.09, 0.3)
    calls(out, ((7.9, 3300, 5), (12.9, 3700, 4)), 0.12)
    return out


def street(t):
    out = 0.2 * noise(t, 45, 210) + 0.09 * breeze(t, 700)
    for at, long, level in ((1.0, 4.2, 0.5), (6.4, 3.6, 0.36), (9.6, 4.0, 0.45)):  # Cars that pass a few streets away.
        out += level * noise(t, 130, 850) * bell(t, at, long) ** 1.4
    calls(out, ((0.6, 4300, 4), (4.9, 4800, 3), (5.9, 4400, 6), (11.2, 4600, 3), (13.0, 5000, 4)), 0.24)
    return out


def jungle(t):
    cicadas = noise(t, 4300, 6200) * (0.55 + 0.45 * np.sin(2 * np.pi * 34 * t)) * (0.35 + 0.65 * np.sin(np.pi * t / 7) ** 2)
    out = 0.13 * breeze(t, 700) + 0.13 * cicadas
    for start, pitch in ((0.9, 640), (4.7, 700), (8.8, 610), (12.2, 680)):  # Frogs.
        for k in range(4):
            c = clock(0.13)
            add(out, start + k * 0.24, tone(pitch + 130 * c / 0.13, c) * (0.6 + 0.4 * np.sin(2 * np.pi * 62 * c)) * bell(c, 0, 0.13), 0.13, 0.35)
    for at, low in ((2.6, 1250), (7.1, 1420), (11.0, 1180)):  # A large bird with a long, bending call.
        c = clock(0.75)
        add(out, at, tone(low + 620 * np.sin(np.pi * c / 0.75) ** 2, c) * bell(c, 0, 0.75), 0.2, 0.5)
    calls(out, ((1.7, 2900, 6), (5.8, 3500, 4), (9.9, 2600, 7)), 0.22)
    return out


def mountains(t):
    out = 0.75 * breeze(t, 380, 0.7) + 0.2 * breeze(t, 1500, 0.9) ** 3
    for at in (3.2, 9.7):  # An eagle, high up.
        for k in range(3):
            c = clock(0.42)
            add(out, at + k * 0.5, tone(2700 - 900 * (c / 0.42) ** 1.5, c) * bell(c, 0, 0.42), 0.075, 0.6)
    return out


def places():
    for name, make in (("Courtyard", courtyard), ("Market", market), ("Street", street), ("Jungle", jungle), ("Mountains", mountains)):
        quiet_place("Ambient" + name, make)


def effects():
    for i, pitch in enumerate((420, 480)):
        save(f"PopPistol{i + 1}", poof(pitch))
        save(f"PopBlaster{i + 1}", poof(pitch * 1.2, 0.15), 0.7)
    for i, pitch in enumerate((300, 360, 260)):
        save(f"Splat{i + 1}", splat(pitch), 0.75)
    save("SplatOnMe", place([(0, splat(210)), (0.09, splat(330) * 0.6)], 0.42))
    for i, (pitch, count, vowel) in enumerate(((560, 4, EE), (640, 5, EE), (480, 4, AH), (600, 3, EE))):
        save(f"Giggle{i + 1}", giggle(pitch, count, vowel), 0.6)

    t = clock(0.34)
    save("NinjaNotice", voice(t, 430 + 260 * (t / 0.34) ** 2, AH) * bell(t, 0, 0.34), 0.55)  # "Huh?"
    t = clock(0.5)
    save("NinjaSurprise", place([(0, voice(t, 760 - 260 * np.minimum(1, t / 0.4), OO) * bell(t, 0, 0.42)), (0, boing(260, 620, 0.4) * 0.45)], 0.55), 0.65)
    t = clock(0.6)
    save("NinjaWindup", (tone(330 + 620 * (t / 0.6) ** 1.6, t) + 0.3 * tone(660 + 1240 * (t / 0.6) ** 1.6, t)) * (t / 0.6) * bell(t, -0.3, 0.92), 0.5)
    t = clock(0.24)
    save("NinjaThrow", noise(t, 500, 2200) * bell(t, 0, 0.22) + 0.4 * tone(900 - 2200 * t, t) * bell(t, 0, 0.2), 0.55)
    save("NinjaTagged", place([(0, splat(280)), (0.05, boing(320, 900, 0.42) * 0.7), (0.52, giggle(600, 5, EE) * 0.5)], 1.3), 0.75)
    t = clock(0.45)
    save("Puff", noise(t, 250, 1500) * bell(t, 0, 0.42) * np.exp(-t * 4) + 0.2 * tone(700 + 900 * t, t) * bell(t, 0, 0.3), 0.5)
    t = clock(0.7)
    save("NinjaHum", voice(t, 360 + 40 * np.sin(2 * np.pi * 2.8 * t), OO) * (bell(t, 0, 0.22) + bell(t, 0.24, 0.2) + 1.1 * bell(t, 0.46, 0.24)), 0.35)

    save("EmptyToy", poof(200, 0.12), 0.35)
    save("SwapToy", place([(0, poof(620, 0.1)), (0.09, poof(820, 0.12))], 0.24), 0.5)
    save("PickupToy", chime((784, 988, 1175, 1568), 0.07, 0.7), 0.55)
    save("Towel", chime((523, 659, 784, 1047), 0.09, 0.95, 0.3), 0.5)
    save("TagDing", chime((1319, 1760), 0.045, 0.3, 0.09), 0.45)
    save("Tap", poof(700, 0.08), 0.45)
    # Covered in paint: a soft "aww" that slides down, never harsh.
    t = clock(0.8)
    save("Aww", place([(0, voice(t, 470 - 170 * np.minimum(1, t / 0.7), AH) * bell(t, 0, 0.8)), (0.62, chime((523, 440), 0.13, 0.7) * 0.5)], 1.4), 0.5)
    # A little fanfare for leaving the maze.
    tune = [(0, 523), (0.13, 659), (0.26, 784), (0.42, 1047), (0.64, 784), (0.78, 1047), (0.95, 1319)]
    save("Hooray", place([(at, chime((note, note * 1.25), 0.0, 0.5 if at < 0.9 else 1.3, 0.16 if at < 0.9 else 0.5)) for at, note in tune], 2.3), 0.6)


if __name__ == "__main__":
    effects() if "effects" in sys.argv[1:] else places()
    print("made", len(list(OUT.glob("*.wav"))), "sounds in the folder")
