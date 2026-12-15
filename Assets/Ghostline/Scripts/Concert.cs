using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// The show in the Encore mission: loud, then quiet, over and over. While it is loud nobody hears footsteps.
    /// Loud: Mirelle's song and the fans shouting along. Quiet: soft music, people talking, now and then a chant of her name.
    /// A cheer when a song starts, applause when it ends. When she dies the music stops and the crowd panics:
    /// the panic is as loud as the song was, so footsteps are still hidden on the same clock and nothing changes for the guards.
    public class Concert : MonoBehaviour
    {
        public static Concert I;

        public float loudTime = 40, quietTime = 20;
        [Tooltip("How far footsteps carry while it is loud, as a part of normal")] public float cover = 0.15f;

        AudioSource song, pause, chatter, roar, chant, panic, shouts;
        readonly List<AudioSource> all = new();
        AudioLowPassFilter walls;
        float clock;
        bool held, wasLoud, wasDown;

        /// Is there a show in this mission?
        public bool On => GameManager.I.Job.concert && GameManager.I.phase != GameManager.Phase.Title;
        public bool Loud => On && clock < loudTime;
        /// Seconds until it changes, and the same as a part of 1.
        public float Left => Loud ? loudTime - clock : loudTime + quietTime - clock;
        public float LeftPart => Mathf.Clamp01(Left / Mathf.Max(0.1f, Loud ? loudTime : quietTime));

        /// Beats since the music started, for everything that moves in time with it.
        public float Beat => (On ? clock : Time.time) * 96 / 60;

        /// What to multiply the sound of footsteps with.
        public static float Cover => I && I.Loud ? I.cover : 1;

        void Awake() => I = this;

        void Update()
        {
            if (!On) return;
            if (!song) StartMusic();                    // false while the sounds are still being made: a moment of silence at the start
            var gm = GameManager.I;

            bool hold = gm.phase == GameManager.Phase.Paused || DebugMenu.Holding;
            if (hold != held) { held = hold; foreach (var a in all) if (hold) a.Pause(); else a.UnPause(); }
            if (hold) return;

            if (gm.Live || gm.phase == GameManager.Phase.Travel) clock = Mathf.Repeat(clock + Time.deltaTime, Mathf.Max(1, loudTime + quietTime));
            if (!song) return;

            bool loud = Loud, down = gm.targetDown;
            if (loud != wasLoud)
            {
                wasLoud = loud; InTime();
                if (!down) shouts.PlayOneShot(Sfx.ShowClips()[loud ? "cheer" : "applause"], loud ? 0.7f : 0.9f);
            }
            if (down != wasDown)
            {
                wasDown = down; InTime();
                if (down) { shouts.PlayOneShot(Sfx.ShowClips()["screams"], 1); Sfx.Play("powerdown", 0.6f); }
            }

            // out among the crowd it is all around; indoors, and above all backstage, only the bass comes through
            var room = gm.player.Room;
            bool outside = room && room.openAir, backstage = gm.Level == 0, over = gm.phase is GameManager.Phase.Dead or GameManager.Phase.Won;
            float music = (over ? 0.15f : outside ? 0.5f : backstage ? 0.6f : 0.45f) * Sfx.Duck;
            float people = (over ? 0.12f : outside ? 0.5f : backstage ? 0.3f : 0.4f) * Sfx.Duck;
            float since = clock - loudTime;             // seconds into the quiet part
            Fade(song, loud && !down ? music : 0, down ? 3 : 0.6f);
            Fade(pause, !loud && !down ? music * 0.55f : 0, down ? 3 : 0.6f);
            Fade(roar, loud && !down ? people * 0.35f : 0);
            Fade(chatter, down ? 0 : people * (loud ? 0.15f : 0.55f));
            Fade(chant, !loud && !down && since > 5 && Left > 2.5f ? people * 0.5f : 0, 0.8f);
            Fade(panic, down ? people * (loud ? 0.85f : 0.45f) : 0, 0.8f);
            shouts.volume = people * 1.4f;
            walls.cutoffFrequency = Mathf.Lerp(walls.cutoffFrequency, outside ? 22000 : backstage ? 420 : 1600, Time.unscaledDeltaTime * 3);
        }

        static void Fade(AudioSource a, float to, float speed = 0.6f) => a.volume = Mathf.MoveTowards(a.volume, to, Time.unscaledDeltaTime * speed);

        /// Puts every loop where the clock says it should be. The clock stops in menus but the music does not, so they drift apart a little.
        void InTime()
        {
            static void At(AudioSource a, float t) => a.time = Mathf.Repeat(Mathf.Max(0, t), a.clip.length - 0.01f);
            At(song, clock); At(pause, clock - loudTime); At(chant, clock - loudTime);
        }

        bool StartMusic()
        {
            var clips = Sfx.ShowClips();
            if (clips == null) return false;
            var go = new GameObject("Concert sound"); go.transform.SetParent(transform);
            AudioSource Loop(string name)
            {
                var a = go.AddComponent<AudioSource>();          // all on one object, so the walls filter muffles all of them
                a.clip = clips[name]; a.loop = true; a.volume = 0; a.Play();
                all.Add(a);
                return a;
            }
            song = Loop("song"); pause = Loop("pause"); chatter = Loop("chatter"); roar = Loop("roar"); chant = Loop("chant"); panic = Loop("panic");
            shouts = go.AddComponent<AudioSource>(); all.Add(shouts);
            walls = go.AddComponent<AudioLowPassFilter>(); walls.cutoffFrequency = 420;
            wasDown = GameManager.I.targetDown;
            InTime();
            return true;
        }
    }
}
