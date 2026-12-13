"""Wren voice auditions. Needs Python 3.12 with: kokoro soundfile scipy"""
import os, warnings; warnings.filterwarnings("ignore")
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt
from kokoro import KPipeline
SR, OUT = 24000, os.path.dirname(os.path.abspath(__file__))
LINES = [  # text, speed, pause after
    ("Okay, Ghost. I'm in your ear. Forty million people are walking around with Mordane's kill switch in their heads. Tomorrow, he sells it.", 0.98, .7),
    ("Side door, loading dock. Cheap lock. You know what to do.", 1.0, .9),
    ("They've seen you. Move! Break line of sight, now!", 1.15, .9),
    ("Okay... okay. They lost you. Breathe.", 0.9, .3)]
VOICES = {"A": "af_heart", "B": "af_bella", "C": "af_nicole", "D": "bf_emma"}

def trim(a):
    k = np.flatnonzero(np.abs(a) > .01); return a[max(0, k[0] - 480):k[-1] + 1900]
def level(a, rms=.1):
    a = a * rms / np.sqrt(np.mean(a[np.abs(a) > .01] ** 2)); return a * min(1, .94 / np.abs(a).max())
def radio(a, rng):
    x = sosfilt(butter(4, [320, 3600], "band", fs=SR, output="sos"), np.pad(a, (2400, 2400)))
    x = np.tanh(x / np.abs(x).max() * 2.6) * .6
    x += sosfilt(butter(2, [800, 4500], "band", fs=SR, output="sos"), rng.normal(0, .006, len(x)))
    n = int(.028 * SR); t = np.arange(n) / SR
    for at, f in ((300, 1500), (len(x) - n - 300, 950)):   # key-up and key-down clicks
        x[at:at + n] += (np.sin(6.283 * f * t) * .12 + rng.normal(0, .05, n)) * np.exp(-t * 130)
    return x
if __name__ == "__main__":
    for key, v in VOICES.items():
        pipe = KPipeline(lang_code=v[0], repo_id="hexgrad/Kokoro-82M"); rng = np.random.default_rng(7); clean, rad = [], []
        for text, speed, gap in LINES:
            a = level(trim(np.concatenate([np.asarray(r.audio) for r in pipe(text, voice=v, speed=speed)])))
            for dst, s in ((clean, a), (rad, radio(a, rng))): dst += [s, np.zeros(int(gap * SR))]
        for kind, parts in (("clean", clean), ("radio", rad)):
            y = level(np.concatenate(parts)); name = f"Wren_{key}_{v[3:]}_{kind}.wav"; sf.write(os.path.join(OUT, name), y, SR, subtype="PCM_16")
            print(f"{name} {len(y)/SR:.1f}s peak {np.abs(y).max():.2f} finite {np.isfinite(y).all()}")
