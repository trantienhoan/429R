# Cartoon splat for the Snowman Bridge slime racers when the snowman's fist hits one: a short wet slap
# (pumpkin_face_splat), a squish (Cartoon_bug_squash_2), a made "bloop" that drops in pitch, a wobbly jelly
# "wubba" and two little bubble pops. Writes a 16-bit mono 48 kHz WAV.
# Usage: python -I make_splat.py <sfx folder> <out folder>
import sys, wave, subprocess
import numpy as np
SR = 48000
sfx, out = sys.argv[1], sys.argv[2]

def load(name, pitch=1.0, start=0.0, length=None, fade=0.03):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{sfx}/{name}', '-ac', '1',
                          '-af', f'aresample={SR},asetrate={SR*pitch:.0f},aresample={SR}', '-f', 'f32le', '-'],
                         capture_output=True, check=True).stdout
    x = np.frombuffer(raw, dtype=np.float32).astype(np.float64)
    x = x[int(start * SR):]
    if length is not None:
        x = x[:int(length * SR)].copy()
        n = min(len(x), int(fade * SR))
        x[-n:] *= np.linspace(1, 0, n)
    return x

def bloop(length, f_start, f_end, drop, decay):
    t = np.arange(int(length * SR)) / SR
    f = f_end + (f_start - f_end) * np.exp(-t / drop)
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = np.sin(ph) + 0.35 * np.sin(2 * ph) + 0.12 * np.sin(3 * ph)
    return tone * (1 - np.exp(-t / 0.003)) * np.exp(-t / decay)

def jelly(length, f, wobble_rate, decay):
    t = np.arange(int(length * SR)) / SR
    wob = np.sin(2 * np.pi * wobble_rate * t)
    ph = 2 * np.pi * np.cumsum(f * (1 + 0.18 * wob)) / SR
    tone = np.sin(ph) + 0.3 * np.sin(2 * ph)
    return tone * (0.55 + 0.45 * wob) * (1 - np.exp(-t / 0.01)) * np.exp(-t / decay)

def place(mix, x, at, gain):
    i = int(at * SR)
    n = min(len(x), len(mix) - i)
    mix[i:i + n] += gain * x[:n]

mix = np.zeros(int(0.6 * SR))
place(mix, load('pumpkin_face_splat.wav', 1.15, 0.0, 0.12, 0.05), 0.0, 0.45)        # wet slap
place(mix, load('Cartoon_bug_squash_2.wav', 1.1, 0.09, 0.22, 0.07), 0.005, 0.35)     # squish
place(mix, bloop(0.32, 620, 140, 0.07, 0.13), 0.012, 1.0)                           # "bloop"
place(mix, jelly(0.45, 125, 13, 0.17), 0.07, 0.7)                                   # wobbly jelly
place(mix, load('bubble_pop_1.wav', 1.7, 0.0, 0.1), 0.2, 0.3)                       # blub
place(mix, load('bubble_pop_1.wav', 2.2, 0.0, 0.08), 0.31, 0.22)                    # blip

mix = mix / max(1e-6, np.abs(mix).max())
mix = np.tanh(mix * 1.5) / np.tanh(1.5)
mix = mix / np.abs(mix).max() * 10 ** (-1 / 20)
fade = int(0.02 * SR)
mix[-fade:] *= np.linspace(1, 0, fade)
with wave.open(f'{out}/Slime_Splat_Cartoon.wav', 'wb') as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
    w.writeframes((mix * 32767).astype('<i2').tobytes())
print('Slime_Splat_Cartoon.wav', f'{len(mix)/SR:.2f} s')
