using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// Every sound effect and the music are synthesised at load. Only the voices are recorded.
    public class Sfx : MonoBehaviour
    {
        const int Rate = 32000;
        static Sfx I;
        readonly Dictionary<string, AudioClip> clips = new();
        AudioSource ui, feet, calm, tense;
        const int Steps = 6;
        int lastStep;
        readonly List<AudioSource> world = new();
        int next;
        static uint seed = 1;

        static float N() { seed = seed * 1664525 + 1013904223; return (seed >> 8) / 8388608f - 1; }
        static float Sin(float f, float t) => Mathf.Sin(t * f * Mathf.PI * 2);
        static float Saw(float f, float t) => 2 * Mathf.Repeat(t * f, 1) - 1;
        static float Sq(float f, float t) => Mathf.Repeat(t * f, 1) < 0.5f ? 1 : -1;
        static float E(float t, float k) => Mathf.Exp(-t * k);

        void Make(string name, float len, Func<float, float> f)
        {
            var d = new float[(int)(len * Rate)];
            for (int i = 0; i < d.Length; i++)
            {
                float t = i / (float)Rate, edge = Mathf.Min(1, t * 400, (len - t) * 120);
                d[i] = Mathf.Clamp(f(t), -1, 1) * edge * 0.7f;
            }
            var c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            clips[name] = c;
        }

        void Awake()
        {
            I = this;
            gameObject.AddComponent<Wren>();
            gameObject.AddComponent<Barks>();
            float lp = 0;
            float Low(float x, float a) => lp += (x - lp) * a;

            // Soft shoes: a dull heel, then a lighter toe. Each one a little different, so walking never ticks like a clock.
            for (int i = 0; i < Steps; i++)
            {
                float toe = 0.05f + i * 5 % Steps * 0.005f, tone = 98 + i * 7 % 5 * 5, dull = 0.07f + i % 3 * 0.012f, a = 0, b = 0;
                Make("step" + i, 0.22f, t =>
                {
                    a += (N() - a) * dull; b += (a - b) * dull;          // two filters in a row take the hiss out
                    float heel = Mathf.Min(1, t * 130) * E(t, 36), tip = t < toe ? 0 : Mathf.Min(1, (t - toe) * 110) * E(t - toe, 44);
                    return b * (heel * 4 + tip * 2.4f) + Sin(tone - t * 160, t) * heel * 0.4f;
                });
            }
            Make("cloth", 0.18f, t => Low(N(), 0.3f) * Mathf.Sin(t / 0.18f * Mathf.PI) * 0.5f);
            Make("hack", 0.5f, t => Sq(420 + Mathf.Floor(t * 28) % 5 * 160, t) * 0.18f * (1 - t * 1.4f) + N() * 0.04f);
            Make("hackDone", 0.34f, t => (Sin(t < 0.09f ? 880 : 1320, t) + Sin(t < 0.09f ? 1760 : 2640, t) * 0.3f) * E(t, 9) * 0.5f);
            Make("deny", 0.28f, t => Sq(t < 0.12f ? 190 : 140, t) * 0.3f * E(t, 6));
            Make("tick", 0.07f, t => Sin(1500, t) * E(t, 60) * 0.6f);
            Make("lock", 0.2f, t => (Sin(660, t) + Sin(990, t)) * E(t, 16) * 0.4f);
            Make("visionOn", 0.4f, t => Sin(200 + t * 1500, t) * E(t, 6) * 0.35f);
            Make("visionOff", 0.35f, t => Sin(760 - t * 1400, t) * E(t, 7) * 0.35f);
            Make("door", 0.45f, t => Low(N(), 0.1f) * Mathf.Sin(t / 0.45f * Mathf.PI) * 1.1f + Saw(60 + t * 70, t) * 0.08f * E(t, 4));
            Make("unlock", 0.25f, t => (N() * E(t, 70) + Sin(320, t) * E(Mathf.Abs(t - 0.09f), 40)) * 0.7f);
            Make("overload", 1.1f, t => (N() * (N() > 0.2f ? 1 : 0.1f) * 0.6f + Saw(90, t) * 0.4f) * E(t, 2.6f));
            Make("stun", 0.6f, t => (Saw(1200 - t * 1500, t) * 0.3f + N() * 0.3f) * E(t, 5));
            Make("powerdown", 1.0f, t => (Saw(260 * E(t, 2.4f), t) * 0.35f + Sin(120 * E(t, 2), t) * 0.5f) * (1 - t));
            Make("radio", 0.6f, t => (N() * 0.2f + Sq(900, t) * (t % 0.2f < 0.07f ? 0.2f : 0)) * (t < 0.55f ? 1 : 0));
            Make("huh", 0.3f, t => Sin(t < 0.12f ? 330 : 440, t) * 0.4f * E(t % 0.12f, 8));
            Make("shot", 0.3f, t => (N() * E(t, 24) + Sin(150 * E(t, 14), t) * E(t, 10)) * 0.9f);
            Make("zap", 0.3f, t => (Saw(1800 * E(t, 9) + 80, t) * 0.4f + N() * 0.3f) * E(t, 11));
            Make("hurt", 0.3f, t => (Sin(110 - t * 120, t) + Low(N(), 0.25f)) * E(t, 11));
            Make("alarm", 1.5f, t => Saw(t % 0.5f < 0.25f ? 520 : 390, t) * 0.26f * (1 - t * 0.5f));
            Make("lift", 1.8f, t => Sin(62 + t * 14, t) * 0.4f * Mathf.Sin(t / 1.8f * Mathf.PI) + Sin(990, t) * E(Mathf.Abs(t - 1.5f), 14) * 0.4f);
            Make("clank", 0.4f, t => (Sin(1870, t) * E(t, 16) + Sin(2930, t) * E(t, 24) * 0.7f + Sin(760, t) * E(t, 12) * 0.6f + N() * E(t, 90)) * 0.5f);
            Make("crash", 1.3f, t => (N() * E(t, 5) + Sin(46, t) * E(t, 3)) * 1f);
            Make("kill", 2.6f, t => (Sin(55, t) * 0.5f + Sin(82.4f, t) * 0.3f + Saw(1320, t) * 0.06f * (t < 0.9f ? 1 : 0)) * E(t, 1.2f));
            Make("win", 2.8f, t => { float f = t < 0.3f ? 220 : t < 0.6f ? 277.2f : t < 0.9f ? 329.6f : 440; return (Sin(f, t) + Sin(f * 2, t) * 0.4f + Saw(f / 2, t) * 0.1f) * E(Mathf.Max(0, t - 0.9f), 1.6f) * 0.4f; });

            ui = gameObject.AddComponent<AudioSource>();
            feet = gameObject.AddComponent<AudioSource>();
            for (int i = 0; i < 12; i++)
            {
                var go = new GameObject("Voice"); go.transform.SetParent(transform);
                var a = go.AddComponent<AudioSource>();
                a.spatialBlend = 1; a.minDistance = 3; a.maxDistance = 32; a.rolloffMode = AudioRolloffMode.Linear;
                world.Add(a);
            }
            Music();
        }

        /// Two loops on the same clock: a slow pulse for sneaking and a driving layer for being hunted.
        void Music()
        {
            const float beat = 60f / 96, bars = 8;
            float len = beat * 4 * bars;
            float[] root = { 55, 55, 43.65f, 49 };
            int[] arp = { 0, 7, 12, 15, 12, 7, 3, 7 };
            float lp = 0, lp2 = 0;
            Make("musicCalm", len, t =>
            {
                int bar = (int)(t / (beat * 4)); float r = root[bar / 2 % 4];
                float bt = t % (beat * 4), step = t % (beat / 2); int n = (int)(t / (beat / 2));
                float edge = Mathf.Min(1, bt * 2, (beat * 4 - bt) * 2);
                float pad = (Saw(r * 2, t) + Saw(r * 2.007f, t) + Saw(r * 3, t) * 0.7f) * 0.16f * edge;
                lp += (pad - lp) * (0.04f + 0.03f * Sin(0.1f, t));
                float pulse = Sin(r, t) * E(t % beat, 5) * 0.5f;
                float pluck = Sin(r * 4 * Mathf.Pow(2, arp[n % 8] / 12f), t) * E(step, 13) * (n % 16 < 11 ? 0.13f : 0.04f);
                return lp * 1.5f + pulse + pluck;
            });
            Make("musicTense", len, t =>
            {
                int bar = (int)(t / (beat * 4)); float r = root[bar / 2 % 4];
                float s16 = t % (beat / 4); int n = (int)(t / (beat / 4));
                float bass = Saw(r * (n % 8 == 6 ? 2 : 1) * 2, t) * E(s16, 9) * 0.6f;
                lp2 += (bass - lp2) * 0.22f;
                float kick = Sin(50 + 90 * E(t % beat, 40), t % beat) * E(t % beat, 9) * 0.8f;
                float hat = n % 4 == 2 ? N() * E(s16, 60) * 0.22f : 0, snare = n % 8 == 4 ? N() * E(s16, 22) * 0.35f : 0;
                return lp2 + kick + hat + snare;
            });
            calm = Loop("musicCalm"); tense = Loop("musicTense");
        }

        static AudioClip showLoud, showQuiet;       // kept, so trying a floor again does not make them twice

        /// The show: a pounding song, and the breathing space between two songs. Both 8 bars at the speed of the music above.
        public static void MakeConcert(out AudioClip loud, out AudioClip quiet)
        {
            if (!showLoud) I.Show();
            loud = showLoud; quiet = showQuiet;
        }

        void Show()
        {
            const float beat = 60f / 96, bars = 8;
            float len = beat * 4 * bars;
            float[] root = { 55, 43.65f, 65.41f, 49 };
            int[] tune = { 12, 12, 15, 19, 17, 15, 12, 10, 12, 12, 15, 22, 19, 17, 15, 19 };
            float lpBass = 0, lpPad = 0, lpLead = 0, lpQuiet = 0;
            Make("showLoud", len, t =>
            {
                int bar = (int)(t / (beat * 4)), n = (int)(t / (beat / 4)), e = (int)(t / (beat / 2)); float r = root[bar % 4];
                float s16 = t % (beat / 4), s8 = t % (beat / 2), b = t % beat;
                float pump = 1 - E(b, 7) * 0.85f;                                             // everything ducks under the kick
                float kick = Sin(46 + 120 * E(b, 38), b) * E(b, 7);
                float clap = (int)(t / beat) % 2 == 1 ? N() * E(b, 19) * 0.42f : 0, hat = n % 2 == 0 && n % 4 != 0 ? N() * E(s16, 42) * 0.2f : 0;
                lpBass += ((Saw(r, t) + Saw(r * 1.005f, t)) * 0.5f - lpBass) * 0.10f;
                float f = r * 4, pad = (Saw(f, t) + Saw(f * 1.006f, t) + Saw(f * 1.498f, t) + Saw(f * 1.189f, t)) * 0.12f;
                lpPad += (pad - lpPad) * 0.3f;
                float lead = Saw(110 * Mathf.Pow(2, tune[e % 16] / 12f) * 2, t) * E(s8, 5) * 0.24f;
                lpLead += (lead - lpLead) * 0.4f;
                return kick * 0.85f + clap + hat + (lpBass * 0.6f + lpPad + (bar % 8 >= 2 ? lpLead : 0)) * pump;
            });
            Make("showQuiet", len, t =>
            {
                int bar = (int)(t / (beat * 4)); float r = root[bar % 4] * 4, bt = t % (beat * 4), b = t % (beat * 2);
                float pad = (Saw(r, t) + Saw(r * 1.004f, t) + Saw(r * 1.498f, t)) * 0.16f * Mathf.Min(1, bt * 1.5f, (beat * 4 - bt) * 1.5f);
                lpQuiet += (pad - lpQuiet) * 0.05f;
                return lpQuiet * 1.6f + Sin(r * 2, t) * E(b, 2.5f) * 0.1f;
            });
            showLoud = clips["showLoud"]; showQuiet = clips["showQuiet"];
        }

        AudioSource Loop(string clip)
        {
            var a = gameObject.AddComponent<AudioSource>();
            a.clip = clips[clip]; a.loop = true; a.volume = 0; a.Play();
            return a;
        }

        /// Make room for voices.
        public static float Duck => Wren.I.Speaking ? 0.45f : Barks.Talking ? 0.55f : 1;

        void Update()
        {
            var lv = Alarm.I.level; var ph = GameManager.I.phase;
            bool over = ph is GameManager.Phase.Dead or GameManager.Phase.Won;
            float dt = Time.unscaledDeltaTime * 0.8f, duck = Duck;
            calm.volume = Mathf.MoveTowards(calm.volume, (Concert.I.On ? 0 : over ? 0.12f : 0.34f) * duck, dt);
            tense.volume = Mathf.MoveTowards(tense.volume, (over ? 0 : lv == Alarm.Level.Combat ? 0.42f : lv == Alarm.Level.Caution ? 0.12f : 0) * duck, dt);
        }

        public static void Play(string name, float vol, float pitch = 1)
        {
            if (!I || !I.clips.TryGetValue(name, out var c)) return;
            I.ui.pitch = pitch;
            I.ui.PlayOneShot(c, vol);
        }

        /// The player's own footstep. It has its own source, so its pitch does not bend other sounds.
        public static void Step(float vol)
        {
            if (!I) return;
            I.lastStep = (I.lastStep + UnityEngine.Random.Range(1, Steps)) % Steps;      // never the same one twice
            I.feet.pitch = UnityEngine.Random.Range(0.94f, 1.06f);
            I.feet.PlayOneShot(I.clips["step" + I.lastStep], vol * UnityEngine.Random.Range(0.8f, 1));
        }

        public static void At(string name, Vector3 pos, float vol)
        {
            if (!I || !I.clips.TryGetValue(name, out var c)) return;
            var a = I.world[I.next++ % I.world.Count];
            a.transform.position = pos; a.clip = c; a.volume = vol; a.Play();
        }
    }
}
