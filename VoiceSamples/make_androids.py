"""Android lines, made with Kokoro (python make_androids.py). Pitch is held almost level so they sound like machines;
import_clips.py adds the metal. Needs Python 3.12 with: kokoro soundfile scipy"""
import os, re, warnings; warnings.filterwarnings("ignore")
import numpy as np, soundfile as sf, torch
from kokoro import KPipeline
from make_samples import SR, OUT, trim, level
VOICE, SPEED, MELODY = "am_michael", .92, .12       # MELODY: 1 = natural pitch movement, 0 = one single note

pipe = KPipeline(lang_code="a", repo_id="hexgrad/Kokoro-82M"); pred = pipe.model.predictor; natural = pred.F0Ntrain
def flat(*a, **k):
    f0, n = natural(*a, **k); on = f0 > 40
    return (torch.where(on, 105 + (f0 - f0[on].median()) * MELODY, f0) if on.any() else f0), n
pred.F0Ntrain = flat
script = open(os.path.join(OUT, "RECORDING_SCRIPT.md"), encoding="utf8").read()
for i, text in re.findall(r"- \[ \] `(android_\d+)` (.+)", script):
    a = level(trim(np.concatenate([np.asarray(r.audio) for r in pipe(text.strip(), voice=VOICE, speed=SPEED)])))
    assert np.isfinite(a).all(); sf.write(os.path.join(OUT, "ElevenLabs", i + ".wav"), a, SR, subtype="PCM_16"); print(i, text, f"{len(a)/SR:.1f}s")
