# Cartoon fall for the Snowman Bridge slime racers when the snowman's fist knocks one off the bridge: a quick slide
# whistle "fwip!" up (the launch), then a long slide whistle "wheeeooooo" down with a wobble, fading and dulling as
# it falls away into the fog, and at the end a tiny far-away "thud + poink" (it landed somewhere far below).
# Played in game at pitch 1.1-1.4 (DarumaRacers.KnockOff), so it lasts about 2 s there; the racer vanishes at 2.2 s.
# Writes a 16-bit mono 48 kHz WAV. Usage: python -I make_fall.py <sfx folder> <out folder>
import sys, wave, subprocess
import numpy as np
SR = 48000
sfx, out = sys.argv[1], sys.argv[2]

def load(name, pitch=1.0, lowpass=None):
    af = f'aresample={SR},asetrate={SR*pitch:.0f},aresample={SR}' + (f',lowpass=f={lowpass}' if lowpass else '')
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{sfx}/{name}', '-ac', '1', '-af', af, '-f', 'f32le', '-'],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)

def one_pole(x, cutoff):                      # a lowpass whose cutoff (Hz) may change sample by sample
    cutoff = np.broadcast_to(cutoff, x.shape)
    a = 1 - np.exp(-2 * np.pi * cutoff / SR)
    y = np.empty_like(x); s = 0.0
    for i in range(len(x)):
        s += a[i] * (x[i] - s); y[i] = s
    return y

def whistle(freq, rng):
    ph = 2 * np.pi * np.cumsum(freq) / SR
    tone = np.sin(ph) + 0.18 * np.sin(2 * ph) + 0.05 * np.sin(3 * ph)
    breath = one_pole(rng.standard_normal(len(freq)), 2500) * 0.14
    return tone + breath * (0.6 + 0.4 * np.sin(ph * 0.5) ** 2)

def boing(length, f_start, f_end, rise, vib_rate, vib_depth, vib_fall, decay):
    t = np.arange(int(length * SR)) / SR
    f0 = f_start + (f_end - f_start) * (1 - np.exp(-t / rise))
    f = f0 * (1 + vib_depth * np.exp(-t / vib_fall) * np.sin(2 * np.pi * vib_rate * t))
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = sum(np.sin(k * ph) / k ** 1.3 for k in range(1, 6))
    return tone * (1 - np.exp(-t / 0.004)) * np.exp(-t / decay)

def place(mix, x, at, gain):
    i = int(at * SR)
    n = min(len(x), len(mix) - i)
    mix[i:i + n] += gain * x[:n]

rng = np.random.default_rng(429)
total = 2.8
mix = np.zeros(int(total * SR))

# 1. "fwip!" up: 520 -> 1450 Hz in 0.11 s.
up_len = 0.11
t = np.arange(int(up_len * SR)) / SR
f_up = 520 * (1450 / 520) ** (t / up_len)
up = whistle(f_up, rng) * np.minimum(1, t / 0.01)

# 2. "wheeeooooo" down: 1450 -> 260 Hz over 2.1 s (even steps in pitch), a 5.5/s wobble that grows a little,
#    quieter (1 -> 0.2) and duller (6 kHz -> 900 Hz) as it falls away.
down_len = 2.1
t = np.arange(int(down_len * SR)) / SR
k = t / down_len
f_dn = 1450 * (260 / 1450) ** (k ** 0.85) * (1 + (0.025 + 0.03 * k) * np.sin(2 * np.pi * 5.5 * t))
down = whistle(f_dn, rng)
down = one_pole(down, 6000 * (900 / 6000) ** k)
down *= (1 - 0.8 * k ** 1.2) * np.minimum(1, (len(t) - np.arange(len(t))) / (0.08 * SR))

whole = np.concatenate([up, down])
place(mix, whole, 0.0, 0.8)

# 3. Far below: a dull thud and a tiny "poink".
land = 2.3
place(mix, load('fist_bump_punch.wav', 0.85, 700), land, 0.25)
place(mix, load('bone_bonk_2.wav', 0.9, 1200), land, 0.13)
place(mix, one_pole(boing(0.4, 330, 470, 0.04, 18, 0.35, 0.18, 0.12), 2500), land + 0.03, 0.16)

mix = mix / max(1e-6, np.abs(mix).max()) * 10 ** (-1 / 20)
fade = int(0.03 * SR)
mix[-fade:] *= np.linspace(1, 0, fade)
with wave.open(f'{out}/Slime_Fall_Cartoon.wav', 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((mix * 32767).astype('<i2').tobytes())
print('Slime_Fall_Cartoon.wav', f'{len(mix)/SR:.2f} s')
