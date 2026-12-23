"""Dreamland's stand-in sounds, all made here from sine waves and noise (own melodies, nothing borrowed).
Run: uv run --with numpy python -I Exports/Dreamland/make_sounds.py   -> Assets/Dreamland/Sounds/*.wav
Replace a file with a better one of the same name and everything uses it."""
import os, sys, wave
import numpy as np
SR = 32000
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "..", "Assets", "Dreamland", "Sounds")
rng = np.random.default_rng(429)

def save(name, a, peak=0.8):
    a = np.asarray(a, float); a = a / max(1e-9, np.abs(a).max()) * peak
    os.makedirs(OUT, exist_ok=True)
    with wave.open(os.path.join(OUT, name + ".wav"), "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((a * 32767).astype("<i2").tobytes())
    print(name, round(len(a) / SR, 2), "s")

def t(sec): return np.arange(int(sec * SR)) / SR
def hz(m): return 440.0 * 2 ** ((m - 69) / 12)
def env(x, a, d): return np.minimum(1, x / a) * np.exp(-x / d)
def lowpass(a, f):
    n = len(a); s = np.fft.rfft(a); fr = np.fft.rfftfreq(n, 1 / SR); return np.fft.irfft(s / (1 + (fr / f) ** 4), n)
def band(a, lo, hi):
    n = len(a); s = np.fft.rfft(a); fr = np.fft.rfftfreq(n, 1 / SR)
    return np.fft.irfft(s * np.exp(-((np.log(np.maximum(fr, 1)) - np.log((lo * hi) ** .5)) / np.log((hi / lo) ** .5)) ** 2), n)

def piano(m, sec, soft=1.0):
    x = t(sec); f = hz(m); o = 0
    for k, g in enumerate([1, .45, .22, .12, .06, .03], 1): o = o + g * np.sin(2 * np.pi * f * k * (1 + .0004 * k * k) * x) * np.exp(-x * (0.9 + .55 * k) * (f / 330) ** .4)
    return o * np.minimum(1, x / .008) * soft
def musicbox(m, sec):
    x = t(sec); f = hz(m); return (np.sin(2 * np.pi * f * x) * np.exp(-x * 2.6) + .35 * np.sin(2 * np.pi * f * 3.01 * x) * np.exp(-x * 7) + .12 * np.sin(2 * np.pi * f * 6.2 * x) * np.exp(-x * 14)) * np.minimum(1, x / .002)
def pad(ms, sec):
    x = t(sec); o = sum(np.sin(2 * np.pi * hz(m) * x + i) + .5 * np.sin(2 * np.pi * hz(m) * 1.003 * x) + .2 * np.sin(2 * np.pi * hz(m) * 2 * x) for i, m in enumerate(ms))
    return o * np.minimum(1, x / 1.2) * np.minimum(1, (sec - x) / 1.2)

class Track:
    """Loops: what rings over the end comes in again at the start."""
    def __init__(s, sec): s.a = np.zeros(int(sec * SR))
    def add(s, at, sound, g=1.0):
        i = (int(at * SR) + np.arange(len(sound))) % len(s.a); np.add.at(s.a, i, sound * g)
    def room(s, mix=.25):
        o = s.a.copy()
        for d, g in ((.043, .5), (.071, .42), (.113, .34), (.171, .26), (.257, .2), (.391, .13)): o += np.roll(s.a, int(d * SR)) * g * mix * 2
        return lowpass(o, 9000)

def christmas():
    b = 60 / 88; T = Track(64 * b)   # 16 bars of 4
    chords = [(60, 64, 67), (65, 69, 72), (60, 64, 67), (67, 71, 74), (57, 60, 64), (65, 69, 72), (62, 65, 69), (67, 71, 74)] * 2
    tune = [(76, 1), (79, 1), (84, 1.5), (83, .5), (81, 1), (79, 1), (77, 2), (76, 1), (74, 1), (76, 1.5), (72, .5), (74, 3), (0, 1),
            (76, 1), (81, 1), (84, 1.5), (81, .5), (81, 1), (84, 1), (86, 2), (86, 1), (84, .5), (83, .5), (81, 1), (77, 1), (79, 3), (0, 1)]
    tune += tune[:-6] + [(83, 1), (81, 1), (79, 1), (74, 1), (72, 3), (0, 1)]
    at = 0
    for m, l in tune:
        if m and at < 64: T.add(at * b, musicbox(m, 2.6), .55); T.add(at * b, musicbox(m - 12, 2.6), .14)
        at += l
    for i, c in enumerate(chords):
        T.add(i * 4 * b, pad([n - 12 for n in c], 4 * b + 1), .05)
        for k, n in enumerate((c[0], c[1], c[2], c[1])): T.add((i * 4 + k) * b, piano(n - 12, 2), .2)
    for k in range(128):   # sleigh bells, very soft
        x = t(.18); T.add(k * b / 2, band(rng.standard_normal(len(x)), 5200, 9500) * np.exp(-x * 34), .05 if k % 2 == 0 else .025)
    save("Music_Christmas_Evening", T.room(.3), .7)

def piano_piece():
    b = 60 / 66; bars = [(57, 60, 64, 71), (53, 57, 60, 67), (48, 55, 64, 67), (55, 59, 62, 69), (57, 60, 64, 72), (50, 57, 60, 65), (52, 55, 59, 67), (52, 56, 59, 62)] * 2
    T = Track(16 * 4 * b); tune = {0: 76, 1.5: 74, 2: 72, 4: 72, 5: 74, 6: 76, 8: 79, 10: 76, 12: 74, 14: 71, 16: 72, 17.5: 76, 18: 81, 20: 81, 21: 79, 22: 77, 24: 76, 26: 74, 28: 71, 30: 68}
    for i, c in enumerate(bars):
        for k, n in enumerate((c[0], c[1], c[2], c[3], c[2], c[1], c[2], c[1])): T.add((i * 4 + k * .5) * b + rng.uniform(0, .012), piano(n, 3.2), .28 - .02 * (k % 2))
        T.add(i * 4 * b, piano(c[0] - 12, 4), .3)
    for r in (0, 1):
        for at, n in tune.items(): T.add((r * 32 + at) * b + rng.uniform(0, .02), piano(n + (0 if r == 0 or at < 16 else 0), 3.6), .5 - .1 * r)
        if r: [T.add((32 + at + .5) * b, piano(n - 5, 3), .16) for at, n in list(tune.items())[::2]]
    save("Music_Quiet_Piano", T.room(.38), .7)

def loop(a, cross=1.5):
    n = int(cross * SR); k = np.linspace(0, 1, n); b = a[:-n].copy(); b[:n] = a[:n] * np.sqrt(k) + a[-n:] * np.sqrt(1 - k); return b
def fire_rain():
    x = t(25.5); n = len(x); rain = band(rng.standard_normal(n), 900, 7000) * (.8 + .2 * np.sin(2 * np.pi * x / 11)); low = lowpass(rng.standard_normal(n), 160) * 1.6
    a = rain * .5 + low * .5
    for _ in range(170):   # crackles
        i = rng.integers(0, n - 2000); l = rng.integers(200, 1800); a[i:i + l] += band(rng.standard_normal(l), 700, 5000) * np.exp(-np.arange(l) / (l / 6)) * rng.uniform(1, 7)
    for _ in range(260):   # drops on the roof
        i = rng.integers(0, n - 1500); q = t(.04); a[i:i + len(q)] += np.sin(2 * np.pi * rng.uniform(900, 2600) * q) * np.exp(-q * 160) * rng.uniform(.1, .7)
    save("Fire_And_Rain_Loop", loop(np.tanh(a * .5)), .6)
def night():
    x = t(21.5); n = len(x); wind = lowpass(rng.standard_normal(n), 320) * (.6 + .4 * np.sin(2 * np.pi * x / 9.7 + 1)); a = wind * 1.4
    for f, per, g, ph in ((4300, 1.9, .06, 0), (3850, 2.7, .045, .8), (4700, 3.3, .03, 1.7)):
        gate = ((x + ph) % per) < per * .42; a += np.sin(2 * np.pi * f * x) * gate * (np.sin(2 * np.pi * 27 * x) > 0) * g
    save("Night_Ambience_Loop", loop(lowpass(a, 6000)), .5)

def sweep(f0, f1, sec, p=1.0):
    x = t(sec); f = f0 + (f1 - f0) * (x / sec) ** p; return np.sin(2 * np.pi * np.cumsum(f) / SR), x
def small():
    x = t(1.6); save("Bell_Ding", sum(g * np.sin(2 * np.pi * 1180 * r * x) * np.exp(-x * d) for r, g, d in ((1, 1, 3), (2.01, .5, 5), (2.98, .3, 8), (4.2, .16, 12))) * np.minimum(1, x / .002), .7)
    save("Chime_Nibble", np.concatenate([musicbox(84, .16), musicbox(88, .16), musicbox(91, 1.1)]), .7)
    save("Chime_Catch", np.concatenate([musicbox(76, .12), musicbox(79, .12), musicbox(84, .12), musicbox(88, 1.4)]), .7)
    s, x = sweep(620, 1500, .13, .6); s2, y = sweep(1300, 700, .12); save("Boot_Squeak", np.concatenate([s * np.sin(np.pi * x / .13), s2 * np.sin(np.pi * y / .12) * .7]) , .7)
    x = t(.8); save("Cloud_Splash", band(rng.standard_normal(len(x)), 300, 2600) * np.minimum(1, x / .03) * np.exp(-x * 6) + .3 * sweep(500, 160, .8, .5)[0] * np.exp(-x * 9), .6)
    s, x = sweep(300, 620, .16, .7); save("Bloop", s * np.sin(np.pi * x / .16), .6)
    s, x = sweep(360, 900, .11, .5); save("Hiccup", s * np.sin(np.pi * x / .11) ** .6 + .2 * np.sin(2 * np.pi * 180 * x) * (x > .07), .6)
    x = t(1.5); w = np.sin(np.pi * x / 1.5) ** 1.5; save("Tiny_Snore", (lowpass(rng.standard_normal(len(x)), 700) * (.55 + .45 * np.sign(np.sin(2 * np.pi * 31 * x))) + .5 * np.sin(2 * np.pi * (95 + 25 * x) * x)) * w, .55)
    x = t(2.2); save("Fuse_Fizz", band(rng.standard_normal(len(x)), 2500, 9000) * (.7 + .3 * rng.random(len(x))) * np.minimum(1, x / .05) * np.minimum(1, (2.2 - x) / .3), .4)
    x = t(.35); save("Reel_Click", band(rng.standard_normal(len(x)), 1500, 5000) * np.exp(-x * 190), .5)
    x = t(.5); save("Cast_Whoosh", band(rng.standard_normal(len(x)), 500, 3000) * np.sin(np.pi * x / .5) ** 2, .5)
    x = t(.6); save("Spring_Boing", np.sin(2 * np.pi * (190 * x + 14 * np.sin(2 * np.pi * 15 * x) / (2 * np.pi) * 1.2)) * np.exp(-x * 6), .6)
    x = t(1.2); save("Sizzle", band(rng.standard_normal(len(x)), 3000, 9000) * np.sin(np.pi * x / 1.2) ** .5, .35)
    x = t(.5); s = sweep(240, 480, .5, .4)[0]; save("Tiny_Roar", np.tanh(3 * (s + .4 * np.sin(2 * np.pi * 61 * x))) * np.sin(np.pi * x / .5) ** .7, .5)
    x = t(12); f = 78 + 14 * np.sin(2 * np.pi * x / 6) + 4 * np.sin(2 * np.pi * x / 2.1); ph = 2 * np.pi * np.cumsum(f) / SR
    save("Whale_Hum", loop((np.sin(ph) + .5 * np.sin(2 * ph) + .22 * np.sin(3 * ph)) * (.35 + .65 * np.sin(np.pi * x / 6) ** 2) + lowpass(rng.standard_normal(len(x)), 200) * .25), .6)
christmas(); piano_piece(); fire_rain(); night(); small()
