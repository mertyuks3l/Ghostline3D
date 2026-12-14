"""Brings finished clips into the game: python import_clips.py [source folder, default ElevenLabs]
Trims, evens out volume and adds each character's effect. Needs Python with numpy, scipy and soundfile.
Wren is only replaced once all of her lines are there, so she never switches voice mid-mission (--partial overrides)."""
import os, re, sys, zlib
import numpy as np, soundfile as sf
from scipy.signal import butter, sosfilt, resample_poly
SR, HERE = 24000, os.path.dirname(os.path.abspath(__file__))
DEST = os.path.join(HERE, "..", "Assets", "Ghostline", "Resources", "Voice")

def filt(a, kind, f, order=2): return sosfilt(butter(order, f, kind, fs=SR, output="sos"), a)
def level(a, rms=.1):
    a = a * rms / np.sqrt(np.mean(a[np.abs(a) > np.abs(a).max() * .03] ** 2)); return a * min(1, .94 / np.abs(a).max())
def load(p):
    x, sr = sf.read(p, always_2d=True); x = filt(resample_poly(x.mean(1), SR, sr), "high", 70); x *= .9 / np.abs(x).max()
    k = np.flatnonzero(np.abs(x) > .015); return np.pad(x[max(0, k[0] - 480):k[-1] + 2400], (0, 240))
def wren(a, rng):                                   # earpiece: narrow, gritty, clicks on and off
    x = filt(np.pad(a, (2400, 2400)), "band", [320, 3600], 4); x = np.tanh(x / np.abs(x).max() * 2.6) * .6
    x += filt(rng.normal(0, .006, len(x)), "band", [800, 4500]); n = int(.028 * SR); t = np.arange(n) / SR
    for at, f in ((300, 1500), (len(x) - n - 300, 950)): x[at:at + n] += (np.sin(6.283 * f * t) * .12 + rng.normal(0, .05, n)) * np.exp(-t * 130)
    return x
def guard(a, rng):                                  # behind a visor: boxy, slightly driven
    x = filt(a, "band", [170, 5200]); x = np.tanh(x / np.abs(x).max() * 1.7); d = int(.0042 * SR)
    return x + .28 * np.pad(x, (d, 0))[:len(x)]
def android(a, rng):                                # metal: ring modulation over short resonances
    t = np.arange(len(a) + 4800) / SR; x = np.pad(a, (0, 4800)); x = .6 * x + .55 * x * np.sin(6.283 * 62 * t)
    for ms, g in ((7.1, .5), (11.3, .35), (17.9, .22)): d = int(ms / 1000 * SR); x = x + g * np.pad(x, (d, 0))[:len(x)]
    return np.tanh(filt(x, "band", [140, 6500]) / np.abs(x).max() * 2)
def mordane(a, rng):                                # clean, with a little of the large room around him
    x = np.pad(a, (0, 7200)); w = np.zeros_like(x)
    for ms, g in ((23, .16), (41, .12), (67, .08), (109, .05)): d = int(ms / 1000 * SR); w += g * np.pad(x, (d, 0))[:len(x)]
    return x + filt(w, "low", 3200)
def mirelle(a, rng):                                # close and glossy: the pop star's own microphone, a short bright hall behind it
    x = np.pad(a, (0, 12000)); w = np.zeros_like(x)
    for ms, g in ((31, .15), (53, .12), (97, .10), (163, .08), (241, .06), (330, .04)): d = int(ms / 1000 * SR); w += g * np.pad(x, (d, 0))[:len(x)]
    return x + .25 * filt(x, "high", 4500) + filt(w, "band", [300, 7000])

if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--")]; src = os.path.join(HERE, args[0] if args else "ElevenLabs")
    ids = re.findall(r"- \[ \] `(\w+)`", open(os.path.join(HERE, "RECORDING_SCRIPT.md"), encoding="utf8").read())
    have, odd = {}, []
    for f in sorted(os.listdir(src)):
        n, e = os.path.splitext(f)
        if e.lower() in (".mp3", ".wav", ".ogg", ".flac"): (have.__setitem__(n.lower(), os.path.join(src, f)) if n.lower() in ids else odd.append(f))
    who = lambda i: i.split("_")[0] if i.split("_")[0] in ("guard", "android", "mordane", "mirelle") else "wren"
    for c, fx in (("wren", wren), ("guard", guard), ("android", android), ("mordane", mordane), ("mirelle", mirelle)):
        mine = [i for i in ids if who(i) == c]; got = [i for i in mine if i in have]; wait = c == "wren" and len(got) < len(mine) and "--partial" not in sys.argv
        for i in [] if wait else got:
            y = level(fx(load(have[i]), np.random.default_rng(zlib.crc32(i.encode())))); assert np.isfinite(y).all(), i
            sf.write(os.path.join(DEST, i + ".wav"), y, SR, subtype="PCM_16")
        print(f"{c}: {len(got)} of {len(mine)} clips" + (", kept back until complete" if wait and got else ", imported" if got else ""), "| missing:" if 0 < len(got) < len(mine) else "", *([i for i in mine if i not in have] if 0 < len(got) < len(mine) else []))
    if odd: print("Not recognised, check the names:", *odd)
