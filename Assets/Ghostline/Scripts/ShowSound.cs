using System;
using UnityEngine;

namespace Ghostline
{
    /// The concert, made in code like every other sound in the game: Mirelle's song, the pause between two songs, and the crowd.
    /// The music is 96 beats a minute, the same clock as the lamps and the dancing (Concert.Beat), so all of it stays in time.
    /// Each method returns plain samples; Sfx turns them into clips.
    public static class ShowSound
    {
        public const int Rate = 32000;
        const float Beat = 60f / 96, Bar = Beat * 4, Tau = Mathf.PI * 2;

        // A minor and the most common pop chords: Am, F, C, G, one a bar. Semitones from A3 (220 Hz).
        static readonly float[] Root = { 55, 43.65f, 65.41f, 49 };
        static readonly int[][] Chord = { new[] { 0, 3, 7 }, new[] { -4, 0, 3 }, new[] { 3, 7, 10 }, new[] { -2, 2, 5 } };

        // The three loudest resonances of a voice (formants) for five vowels. They are what makes a buzz sound like "ah" or "ee".
        static readonly float[][] Vowels = { new[] { 850f, 1250, 2850 }, new[] { 600f, 2100, 2900 }, new[] { 330f, 2600, 3200 }, new[] { 520f, 920, 2700 }, new[] { 380f, 850, 2600 } };
        const int Ah = 0, Eh = 1, Ee = 2, Oh = 3, Oo = 4;

        static float Pitch(float from, float semitones) => from * Mathf.Pow(2, semitones / 12f);

        /// Random numbers with a fixed start, so the sound is the same every time.
        sealed class Dice
        {
            uint s;
            public Dice(uint seed) => s = seed * 2654435761u + 1;
            public float Noise() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s / 2147483648f - 1; }
            public float Range(float a, float b) => a + (Noise() + 1) * 0.5f * (b - a);
        }

        /// A filter that rings at one frequency (a two-pole resonator). Three of them turn a buzz into a vowel.
        sealed class Ring
        {
            float a1, a2, g, y1, y2;
            public void Tune(float hz, float width)
            {
                float r = Mathf.Exp(-Mathf.PI * width / Rate);
                a1 = 2 * r * Mathf.Cos(Tau * hz / Rate); a2 = r * r; g = 1 - r;
            }
            public float Run(float x) { float y = g * x + a1 * y1 - a2 * y2; y2 = y1; y1 = y; return y; }
        }

        /// One singing or shouting person: a buzz at a pitch, shaped by three rings into a vowel.
        sealed class Voice
        {
            readonly Ring r1 = new(), r2 = new(), r3 = new();
            float phase, f0 = 200, amp, f1 = 600, f2 = 1500, f3 = 2800;
            int tick;
            public float glide = 0.003f, fade = 0.004f, scale = 1;       // how fast pitch and loudness follow; scale < 1 for deeper voices

            public float Run(float pitch, float level, int vowel, float breath, Dice dice)
            {
                f0 += (pitch - f0) * glide; amp += (level - amp) * fade;
                var v = Vowels[vowel];
                f1 += (v[0] * scale - f1) * 0.004f; f2 += (v[1] * scale - f2) * 0.004f; f3 += (v[2] * scale - f3) * 0.004f;
                if ((tick++ & 15) == 0) { r1.Tune(f1, 140); r2.Tune(f2, 180); r3.Tune(f3, 260); }     // retuning every sample would be slow
                phase += f0 / Rate; phase -= (int)phase;
                float buzz = 2 * phase - 1 + dice.Noise() * breath;
                return (r1.Run(buzz) + r2.Run(buzz) * 0.7f + r3.Run(buzz) * 0.35f) * amp;
            }
        }

        /// Takes the top off: people far away and a big hall sound duller than a microphone.
        static void Dull(float[] d, float amount)
        {
            float lo = 0;
            for (int i = 0; i < d.Length; i++) d[i] = lo += (d[i] - lo) * amount;
        }

        static void Normalise(float[] d, float peak = 0.9f)
        {
            float top = 0.0001f;
            foreach (var x in d) top = Mathf.Max(top, Mathf.Abs(x));
            for (int i = 0; i < d.Length; i++) d[i] *= peak / top;
        }

        /// Fades the extra second at the end into the start, so the loop has no seam.
        static float[] Seamless(float[] d, float seconds)
        {
            int fade = (int)(seconds * Rate), n = d.Length - fade;
            var o = new float[n];
            Array.Copy(d, o, n);
            for (int i = 0; i < fade; i++) { float k = i / (float)fade; o[i] = d[i] * k + d[n + i] * (1 - k); }
            return o;
        }

        // ---------------------------------------------------------------- the music

        /// Mirelle's song: 16 bars, 40 seconds, the length of a loud part. Intro, verse with her voice, a drum roll, then the chorus.
        public static float[] Song()
        {
            // the tune she sings: bar, beat, length in beats, semitones from A4, vowel
            float[,] tune =
            {
                { 4, 0, 1, 0, Ah }, { 4, 1, 1, 3, Oh }, { 4, 2, 2, 7, Ah },
                { 5, 0, 1, 8, Ee }, { 5, 1, 1, 7, Eh }, { 5, 2, 2, 3, Oh },
                { 6, 0, 1, 3, Ah }, { 6, 1, 1, 5, Ee }, { 6, 2, 1, 7, Ah }, { 6, 3, 1, 10, Oh },
                { 7, 0, 3, 2, Ah }, { 7, 3, 1, -2, Oo },
                { 8, 0, 1.5f, 12, Oh }, { 8, 1.5f, 0.5f, 10, Ee }, { 8, 2, 2, 7, Ah },
                { 9, 0, 1.5f, 8, Eh }, { 9, 1.5f, 0.5f, 7, Ee }, { 9, 2, 2, 3, Ah },
                { 10, 0, 1, 7, Oh }, { 10, 1, 1, 10, Ee }, { 10, 2, 2, 12, Ah },
                { 11, 0, 2, 10, Eh }, { 11, 2, 1, 7, Oo }, { 11, 3, 1, 5, Ah },
                { 12, 0, 1.5f, 12, Oh }, { 12, 1.5f, 0.5f, 10, Ee }, { 12, 2, 2, 7, Ah },
                { 13, 0, 1.5f, 8, Eh }, { 13, 1.5f, 0.5f, 7, Ee }, { 13, 2, 2, 3, Ah },
                { 14, 0, 1, 7, Oh }, { 14, 1, 1, 10, Ee }, { 14, 2, 2, 12, Ah },
                { 15, 0, 4, 7, Ah },
            };
            int n = (int)(Bar * 16 * Rate), next = 0, note = -1;
            var d = new float[n];
            var dice = new Dice(7);
            var voice = new Voice { glide = 0.0025f, fade = 0.006f };
            var echo = new float[(int)(Beat * 0.75f * Rate)];
            float[] pad = new float[6];
            float kick = 0, bass = 0, arp = 0, lpBass = 0, lpPad = 0, lpArp = 0, lpHat = 0, lpSnare = 0, lpRoll = 0;
            int lastBeat = -1;

            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int bar = (int)(t / Bar), beat = (int)(t / Beat), s16 = (int)(t / (Beat / 4)), ch = bar % 4;
                float b = t - beat * Beat, x16 = t - s16 * Beat / 4, x8 = t - (s16 / 2) * Beat / 2;
                bool intro = bar < 4, chorus = bar >= 8, fill = bar == 7;
                if (beat != lastBeat) { lastBeat = beat; kick = 0; }

                // drums: a kick on every beat, a clap on two and four, hats in between
                kick += (44 + 120 * Mathf.Exp(-b * 32)) / Rate;
                float drums = Mathf.Sin(kick * Tau) * Mathf.Exp(-b * 6.5f) * 0.95f;
                float noise = dice.Noise();
                lpHat += (noise - lpHat) * 0.35f; float hiss = noise - lpHat;
                lpSnare += (noise - lpSnare) * 0.5f;
                if (!intro && beat % 2 == 1 && !(fill && b > 0 && beat % 4 == 3)) drums += (lpSnare * 0.8f + Mathf.Sin(t * 190 * Tau) * 0.5f * Mathf.Exp(-b * 30)) * Mathf.Exp(-b * 15) * 0.5f;
                if (s16 % 4 == 2) drums += hiss * Mathf.Exp(-x16 * (chorus ? 20 : 50)) * (chorus ? 0.1f : 0.08f);
                else if (chorus || bar >= 2) drums += hiss * Mathf.Exp(-x16 * 70) * 0.035f;
                if (fill && beat % 4 >= 2)                                                      // the roll before the chorus
                {
                    float step = beat % 4 == 2 ? Beat / 4 : Beat / 8, x = t % step, k = (t - (bar * Bar + Beat * 2)) / (Beat * 2);
                    lpRoll += (noise - lpRoll) * 0.45f;
                    drums += lpRoll * Mathf.Exp(-x * 40) * (0.25f + 0.45f * k);
                    drums += hiss * k * k * 0.18f;                                              // and a rising hiss
                }
                if (bar == 8 || bar == 12) drums += hiss * Mathf.Exp(-(t - bar * Bar) * 1.6f) * 0.22f;     // a cymbal crash

                float pump = 1 - Mathf.Exp(-b * 8) * (chorus ? 0.75f : 0.5f);                   // everything ducks under the kick

                // bass: off the beat in the verse, rolling sixteenths in the chorus
                float bassNote = Root[ch] * (chorus && s16 % 2 == 1 ? 2 : 1);
                bass += bassNote / Rate; bass -= (int)bass;
                float bassAmp = bar < 2 ? 0 : chorus ? Mathf.Exp(-x16 * 6) : s16 % 4 == 2 || s16 % 4 == 3 ? Mathf.Exp(-x8 * 5) : 0;
                lpBass += ((2 * bass - 1) * bassAmp - lpBass) * (chorus ? 0.12f : 0.07f);

                // chords: a soft pad in the verse, wide and bright in the chorus
                float chords = 0;
                for (int k = 0; k < 6; k++)
                {
                    pad[k] += Pitch(220, Chord[ch][k / 2]) * (k % 2 == 0 ? 0.996f : 1.004f) / Rate; pad[k] -= (int)pad[k];
                    chords += 2 * pad[k] - 1;
                }
                lpPad += (chords - lpPad) * (chorus ? 0.22f : 0.05f + 0.04f * Mathf.Sin(t * 0.4f));

                // a plucked arpeggio through the chord, an octave up
                int arpStep = s16 % 6;
                arp += Pitch(440, Chord[ch][arpStep % 3] + (arpStep >= 3 ? 12 : 0)) / Rate; arp -= (int)arp;
                lpArp += ((arp < 0.3f ? 1 : -1) * Mathf.Exp(-x16 * 16) - lpArp) * 0.18f;

                // Mirelle
                while (next < tune.GetLength(0) && t >= (tune[next, 0] * 4 + tune[next, 1]) * Beat) note = next++;
                float sing = 0;
                if (note >= 0)
                {
                    float start = (tune[note, 0] * 4 + tune[note, 1]) * Beat, len = tune[note, 2] * Beat - 0.05f, tn = t - start;
                    bool on = tn < len;
                    float vib = 1 + Mathf.Sin(t * 5.6f * Tau) * 0.014f * Mathf.Clamp01(tn / 0.4f);
                    sing = voice.Run(Pitch(440, tune[note, 3]) * vib, on ? 1 : 0, (int)tune[note, 4], 0.25f, dice);
                }
                int e = i % echo.Length; float wet = echo[e]; echo[e] = sing + wet * 0.35f;    // a short echo gives her some room

                float mix = drums + (lpBass * 0.75f + lpPad * (chorus ? 0.16f : 0.07f) + lpArp * (chorus ? 0.08f : 0.16f) * (intro || !chorus ? 1 : 0.8f)) * pump
                          + (sing + wet * 0.4f) * 0.16f;
                d[i] = mix;
            }
            Dull(d, 0.6f);
            Normalise(d);
            return d;
        }

        /// Between two songs: 8 bars of soft chords and a bell-like piano while the crowd waits. No drums.
        public static float[] Pause()
        {
            int n = (int)(Bar * 8 * Rate);
            var d = new float[n];
            float[] pad = new float[6];
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate, inBar = t % Bar; int bar = (int)(t / Bar), ch = bar % 4, q = (int)(t / Beat);
                float chords = 0;
                for (int k = 0; k < 6; k++) { pad[k] += Pitch(110, Chord[ch][k / 2]) * (k % 2 == 0 ? 0.997f : 1.003f) / Rate; pad[k] -= (int)pad[k]; chords += 2 * pad[k] - 1; }
                lp += (chords - lp) * 0.035f;
                float swell = Mathf.Min(1, inBar * 2, (Bar - inBar) * 3);

                // the piano: one chord note a beat, a sine bent by another sine (FM), dying away like a struck bell
                float f = Pitch(440, Chord[ch][q % 3] + (q % 4 == 3 ? 12 : 0)), tn = t - q * Beat;
                float piano = Mathf.Sin(Tau * f * t + 1.4f * Mathf.Exp(-tn * 4) * Mathf.Sin(Tau * f * 2 * t)) * Mathf.Exp(-tn * 2.2f);
                float sub = Mathf.Sin(Tau * Root[ch] * t) * Mathf.Exp(-inBar * 1.5f);
                d[i] = lp * swell * 0.2f + piano * 0.22f + sub * 0.25f;
            }
            Normalise(d, 0.8f);
            return d;
        }

        // ---------------------------------------------------------------- the crowd

        /// Many people at once. Each talks in syllables: a burst of a vowel at a pitch, then the next, sometimes a pause.
        static float[] People(float seconds, int count, float lowPitch, float highPitch, float shortest, float longest, float pauses, float slide, int[] vowels, uint seed)
        {
            int n = (int)(seconds * Rate);
            var d = new float[n];
            var dice = new Dice(seed);
            for (int p = 0; p < count; p++)
            {
                bool deep = dice.Noise() < 0;
                var v = new Voice { scale = deep ? 0.85f : 1, glide = 0.0015f };
                float basePitch = deep ? dice.Range(lowPitch, (lowPitch + highPitch) / 2) : dice.Range((lowPitch + highPitch) / 2, highPitch);
                float level = dice.Range(0.4f, 1), until = 0, pitch = basePitch, loud = 0, from = 0, len = 1;
                int vowel = Ah;
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate;
                    if (t >= until)
                    {
                        len = dice.Range(shortest, longest); from = t; until = t + len;
                        loud = dice.Noise() * 0.5f + 0.5f < pauses ? 0 : level * dice.Range(0.5f, 1);
                        vowel = vowels[(int)((dice.Noise() * 0.5f + 0.5f) * vowels.Length) % vowels.Length];
                        pitch = basePitch * dice.Range(0.9f, 1.15f);
                    }
                    float k = (t - from) / len;
                    d[i] += v.Run(pitch * (1 + slide * k), loud, vowel, 0.35f, dice);
                }
            }
            return d;
        }

        /// The mass of a big crowd: noise around the frequencies of voices, rising and falling slowly.
        static void Rumble(float[] d, float level, float brightness, uint seed)
        {
            var dice = new Dice(seed);
            float lo = 0, lo2 = 0, slow = 0;
            for (int i = 0; i < d.Length; i++)
            {
                float x = dice.Noise();
                lo += (x - lo) * brightness; lo2 += (lo - lo2) * 0.02f;
                slow += (dice.Noise() - slow) * 0.0004f;
                d[i] += (lo - lo2) * level * (1 + slow * 3);
            }
        }

        static float Edge(float t, float len, float rise, float fall) => Mathf.Min(1, t / rise) * Mathf.Clamp01((len - t) / fall);

        /// People talking while they wait. A loop of 8 seconds.
        public static float[] Chatter()
        {
            var d = People(9, 14, 100, 240, 0.08f, 0.26f, 0.3f, 0.12f, new[] { Ah, Eh, Ee, Oh, Oo }, 11);
            Rumble(d, 0.6f, 0.25f, 12);
            Dull(d, 0.35f);
            Normalise(d, 0.8f);
            return Seamless(d, 1);
        }

        /// Fans shouting along with the song: long rising "woo"s. A loop of 6 seconds.
        public static float[] Roar()
        {
            var d = People(7, 12, 260, 520, 0.4f, 1.3f, 0.15f, 0.35f, new[] { Oo, Oh, Ah }, 21);
            Rumble(d, 1.4f, 0.45f, 22);
            Dull(d, 0.45f);
            Normalise(d, 0.8f);
            return Seamless(d, 1);
        }

        /// The cheer when a song starts or ends: a roar that swells and fades, with two whistles.
        public static float[] Cheer()
        {
            const float len = 4.5f;
            var d = People(len, 16, 240, 560, 0.5f, 1.6f, 0.05f, 0.4f, new[] { Oo, Oh, Ah, Eh }, 31);
            Rumble(d, 1.6f, 0.45f, 32);
            Dull(d, 0.45f);
            var dice = new Dice(33);
            for (int w = 0; w < 2; w++)                                     // whistles: a quick slide up, a long slide down
            {
                float start = dice.Range(0.3f, 1.2f), top = dice.Range(2400, 3000), ph = 0;
                for (int i = (int)(start * Rate); i < d.Length; i++)
                {
                    float tw = i / (float)Rate - start; if (tw > 1.1f) break;
                    float f = tw < 0.15f ? top * (0.75f + tw / 0.6f) : top * (1 - (tw - 0.15f) * 0.25f);
                    ph += f / Rate;
                    d[i] += Mathf.Sin(ph * Tau) * Edge(tw, 1.1f, 0.03f, 0.3f) * 0.5f;
                }
            }
            for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] *= Mathf.Min(1, t / 0.35f) * Mathf.Exp(-Mathf.Max(0, t - 0.8f) * 0.9f) * Mathf.Clamp01((len - t) / 0.4f); }
            Normalise(d);
            return d;
        }

        /// Applause at the end of a song: hundreds of short claps, thick at first, then thinning out. Cheering underneath.
        public static float[] Applause()
        {
            const float len = 5.5f;
            var d = Cheer();
            Array.Resize(ref d, (int)(len * Rate));
            for (int i = 0; i < d.Length; i++) d[i] *= 0.45f;
            var dice = new Dice(41);
            for (int c = 0; c < 2600; c++)
            {
                float t = dice.Range(0, len) * dice.Range(0.35f, 1);           // more claps early on
                float bright = dice.Range(0.2f, 0.45f), level = dice.Range(0.3f, 1) * Mathf.Clamp01((len - t) / 2), lo = 0, lo2 = 0;
                int at = (int)(t * Rate);
                for (int i = 0; i < 0.03f * Rate && at + i < d.Length; i++)
                {
                    float x = dice.Noise(); lo += (x - lo) * bright; lo2 += (lo - lo2) * 0.06f;     // a clap is a band of noise around 1-2 kHz
                    d[at + i] += (lo - lo2) * Mathf.Exp(-i / (0.006f * Rate)) * level * 0.6f;
                }
            }
            Dull(d, 0.5f);
            Normalise(d);
            return d;
        }

        /// The crowd chanting her name between songs: "Mi-RELLE!", clap, clap. 4 bars, in time with the music.
        public static float[] Chant()
        {
            int n = (int)(Bar * 4 * Rate);
            var d = new float[n];
            var dice = new Dice(51);
            for (int p = 0; p < 16; p++)
            {
                bool deep = p % 2 == 0;
                var v = new Voice { scale = deep ? 0.85f : 1, glide = 0.004f, fade = 0.01f };
                float basePitch = (deep ? 150 : 290) * dice.Range(0.94f, 1.06f), late = dice.Range(-0.03f, 0.05f), level = dice.Range(0.5f, 1);
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)Rate - late, inBar = Mathf.Repeat(t, Bar);
                    bool mi = inBar < Beat * 0.45f, relle = inBar >= Beat && inBar < Beat * 2.1f;
                    float pitch = mi ? basePitch : basePitch * (relle ? 1.19f - (inBar - Beat) * 0.12f : 1);
                    d[i] += v.Run(pitch, mi || relle ? level : 0, mi ? Ee : Eh, 0.4f, dice);
                }
            }
            Rumble(d, 0.5f, 0.3f, 52);
            var claps = new Dice(53);
            for (int bar = 0; bar < 4; bar++)
                foreach (float beat in new[] { 2.5f, 3f })
                    for (int c = 0; c < 60; c++)
                    {
                        int at = (int)(((bar * 4 + beat) * Beat + claps.Range(-0.02f, 0.03f)) * Rate); float lo = 0, level = claps.Range(0.4f, 1);
                        float lo2 = 0;
                        for (int i = 0; i < 0.03f * Rate && at + i < n; i++) { float x = claps.Noise(); lo += (x - lo) * 0.35f; lo2 += (lo - lo2) * 0.06f; d[at + i] += (lo - lo2) * Mathf.Exp(-i / (0.007f * Rate)) * level * 0.4f; }
                    }
            Normalise(d, 0.85f);
            return d;
        }

        /// The moment she dies: screams that rise and break, then fall.
        public static float[] Screams()
        {
            const float len = 4.5f;
            var d = new float[(int)(len * Rate)];
            var dice = new Dice(61);
            for (int p = 0; p < 12; p++)
            {
                var v = new Voice { glide = 0.002f, fade = 0.002f };
                float start = dice.Range(0, 1.2f), dur = dice.Range(0.7f, 2.2f), top = dice.Range(550, 1100), shake = dice.Range(6, 10);
                int vowel = p % 3 == 0 ? Eh : Ah;
                for (int i = (int)(start * Rate); i < d.Length; i++)
                {
                    float t = i / (float)Rate - start, k = t / dur;
                    float pitch = top * (t < 0.12f ? 0.8f + t / 0.6f : 1 - (k - 0.1f) * 0.3f) * (1 + Mathf.Sin(t * shake * Tau) * 0.03f);
                    d[i] += v.Run(pitch, t < dur ? 1 : 0, vowel, 0.35f, dice);
                }
            }
            Rumble(d, 2.5f, 0.5f, 62);
            Dull(d, 0.5f);
            for (int i = 0; i < d.Length; i++) { float t = i / (float)Rate; d[i] *= Mathf.Min(1, t / 0.15f) * Mathf.Clamp01((len - t) / 1.5f); }
            Normalise(d);
            return d;
        }

        /// After she dies: a frightened crowd, everyone shouting at once, now and then a scream. A loop of 7 seconds.
        public static float[] Panic()
        {
            var d = People(8, 16, 180, 650, 0.12f, 0.7f, 0.15f, -0.25f, new[] { Ah, Eh, Ee, Oh }, 71);
            Rumble(d, 1.6f, 0.4f, 72);
            Dull(d, 0.45f);
            Normalise(d, 0.8f);
            return Seamless(d, 1);
        }
    }
}
