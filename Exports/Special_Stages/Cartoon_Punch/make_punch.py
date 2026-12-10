# Cartoon punch for the Snowman Bridge stretch punch: a thud (fist_bump_punch) + a bonk (bone_bonk_2) + a synthesized
# spring "boing". Writes 16-bit mono 48 kHz WAVs. Usage: python -I make_punch.py <sfx folder> <out folder>
import sys, wave, subprocess
import numpy as np
SR = 48000
sfx, out = sys.argv[1], sys.argv[2]

def load(name, pitch=1.0):
    raw = subprocess.run(['ffmpeg', '-v', 'error', '-i', f'{sfx}/{name}', '-ac', '1',
                          '-af', f'aresample={SR},asetrate={SR*pitch:.0f},aresample={SR}', '-f', 'f32le', '-'],
                         capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)

def boing(length, f_start, f_end, rise, vib_rate, vib_depth, vib_fall, decay):
    t = np.arange(int(length * SR)) / SR
    f0 = f_start + (f_end - f_start) * (1 - np.exp(-t / rise))
    depth = vib_depth * np.exp(-t / vib_fall)
    rate = vib_rate * (1 + 0.4 * t)
    f = f0 * (1 + depth * np.sin(2 * np.pi * np.cumsum(rate) / SR))
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = sum(np.sin(k * ph) / k ** 1.3 for k in range(1, 8)) + 0.35 * np.sin(2.01 * ph)
    env = (1 - np.exp(-t / 0.004)) * np.exp(-t / decay)
    return tone * env

def place(mix, x, at, gain):
    i = int(at * SR)
    n = min(len(x), len(mix) - i)
    mix[i:i + n] += gain * x[:n]

def finish(mix, name):
    mix = mix / max(1e-6, np.abs(mix).max())
    mix = np.tanh(mix * 1.6) / np.tanh(1.6)              # a soft limit (punchier), then
    mix = mix / np.abs(mix).max() * 10 ** (-1 / 20)       # peak at -1 dB
    fade = int(0.02 * SR)
    mix[-fade:] *= np.linspace(1, 0, fade)
    with wave.open(f'{out}/{name}', 'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((mix * 32767).astype('<i2').tobytes())
    print(name, f'{len(mix)/SR:.2f} s')

# The player's: a deep thud, a bonk, then a big wobbly boing.
mix = np.zeros(int(0.85 * SR))
place(mix, load('fist_bump_punch.wav', 1.1), 0.0, 0.9)
place(mix, load('bone_bonk_2.wav', 1.0), 0.0, 0.75)
place(mix, boing(0.8, 150, 260, 0.06, 15, 0.45, 0.32, 0.24), 0.025, 0.5)
finish(mix, 'Snowman_Punch_Cartoon.wav')

# The racers': smaller and higher, a quick boing.
mix = np.zeros(int(0.5 * SR))
place(mix, load('fist_bump_punch.wav', 1.45), 0.0, 0.8)
place(mix, load('bone_bonk_2.wav', 1.35), 0.0, 0.7)
place(mix, boing(0.45, 280, 440, 0.04, 20, 0.4, 0.2, 0.13), 0.02, 0.45)
finish(mix, 'Snowman_Punch_Cartoon_Small.wav')
