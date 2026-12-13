"""Turns MyRecordings/*.wav into previews with Wren's radio effect, at your own pitch and raised a little."""
import glob
from make_samples import *
from scipy.signal import resample_poly
def stretch(x, k):                      # WSOLA: k times longer, same pitch
    N, H, S = 960, 480, 240; w = np.hanning(N + 1)[:N]; x = np.pad(x, (S, N * 3)); n = int((len(x) - 3 * N) * k / H)
    y = np.zeros(n * H + N); z = np.zeros_like(y); p = S
    for i in range(n):
        c = int(i * H / k) + S
        if i:
            t = x[p + H:p + H + N]; seg = x[c - S:c + S + N]
            if len(t) < N or len(seg) < N + 2 * S: break
            e = np.sqrt(np.convolve(seg ** 2, np.ones(N), "valid")) + 1e-6
            c = c - S + int(np.argmax(np.correlate(seg, t, "valid") / e))
        f = x[c:c + N]; y[i * H:i * H + N] += f * w; z[i * H:i * H + N] += w; p = c
    return y / np.maximum(z, .1)
def shift(x, st):
    if not st: return x
    k = 2 ** (st / 12); return resample_poly(stretch(x, k), 1000, round(1000 * k))
def load(p):
    x, sr = sf.read(p, always_2d=True); x = resample_poly(x.mean(1), SR, sr)
    x = sosfilt(butter(2, 70, "high", fs=SR, output="sos"), x); return trim(x * .6 / np.abs(x).max())
if __name__ == "__main__":
    D = os.path.join(OUT, "MyRecordings"); P = os.path.join(D, "preview"); os.makedirs(P, exist_ok=True)
    order = [n for n in ("intro_1", "spotted_1", "lost_1") if os.path.exists(f"{D}/{n}.wav")]
    for tag, st in (("1_your_pitch", 0), ("2_slightly_higher", 3), ("3_higher", 6)):
        y = []
        for i, n in enumerate(order):
            a = shift(load(f"{D}/{n}.wav"), st); y += [level(radio(level(a), np.random.default_rng(i))), np.zeros(SR // 2)]
        y = np.concatenate(y); assert np.isfinite(y).all(); sf.write(f"{P}/{tag}.wav", y, SR, subtype="PCM_16"); print(tag, round(len(y) / SR, 1), np.abs(y).max().round(2))
    y = np.concatenate([np.concatenate([sf.read(f"{OUT}/Voice/{n}.wav")[0], np.zeros(SR // 2)]) for n in order]); sf.write(f"{P}/0_current_wren.wav", y, SR, subtype="PCM_16")
