"""Makes the cartoon sounds from pure tones and noise, so nothing is recorded or borrowed.

    python tools/build_kids_sounds.py
"""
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


def main():
    for i, pitch in enumerate((420, 480)):
        save(f"PopPistol{i + 1}", poof(pitch))
        save(f"PopBubble{i + 1}", poof(pitch * 1.5, 0.13), 0.65)
        save(f"PopBlaster{i + 1}", poof(pitch * 1.2, 0.15), 0.7)
        save(f"PopBurst{i + 1}", place([(k * 0.022, poof(pitch * (0.7 + 0.17 * k))) for k in range(5)], 0.34))
        save(f"PopMega{i + 1}", place([(0, poof(pitch * 0.42, 0.4) * 1.3), (0.03, boing(180, 420, 0.35) * 0.4)], 0.45))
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
    main()
    print("made", len(list(OUT.glob("*.wav"))), "sounds in the folder")
