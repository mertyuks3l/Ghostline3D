using UnityEngine;

namespace Ghostline
{
    /// The show in the Encore mission: loud, then quiet, over and over. While it is loud nobody hears footsteps.
    /// The two music loops always run together and only their volumes change, so they never drift out of time.
    public class Concert : MonoBehaviour
    {
        public static Concert I;

        public float loudTime = 40, quietTime = 20;
        [Tooltip("How far footsteps carry while it is loud, as a part of normal")] public float cover = 0.15f;

        AudioSource loud, quiet;
        AudioLowPassFilter walls;
        float clock;
        bool held;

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
            if (!loud) StartMusic();
            var gm = GameManager.I;

            bool hold = gm.phase == GameManager.Phase.Paused || DebugMenu.Holding;
            if (hold != held) { held = hold; foreach (var a in new[] { loud, quiet }) if (hold) a.Pause(); else a.UnPause(); }
            if (hold) return;

            if (gm.Live || gm.phase == GameManager.Phase.Travel) clock = Mathf.Repeat(clock + Time.deltaTime, Mathf.Max(1, loudTime + quietTime));

            // out among the crowd it is all around; indoors, and above all backstage, only the bass comes through
            var room = gm.player.Room;
            bool outside = room && room.openAir, backstage = gm.Level == 0, over = gm.phase is GameManager.Phase.Dead or GameManager.Phase.Won;
            float full = (over ? 0.15f : outside ? 0.5f : backstage ? 0.6f : 0.45f) * Sfx.Duck;
            loud.volume = Mathf.MoveTowards(loud.volume, Loud ? full : 0, Time.unscaledDeltaTime * 0.6f);
            quiet.volume = Mathf.MoveTowards(quiet.volume, Loud ? 0 : full * 0.55f, Time.unscaledDeltaTime * 0.6f);
            walls.cutoffFrequency = Mathf.Lerp(walls.cutoffFrequency, outside ? 22000 : backstage ? 420 : 1600, Time.unscaledDeltaTime * 3);
        }

        void StartMusic()
        {
            var go = new GameObject("Concert music"); go.transform.SetParent(transform);
            Sfx.MakeConcert(out var loudClip, out var quietClip);
            loud = Loop(go, loudClip); quiet = Loop(go, quietClip);
            walls = go.AddComponent<AudioLowPassFilter>(); walls.cutoffFrequency = 420;
        }

        static AudioSource Loop(GameObject go, AudioClip clip)
        {
            var a = go.AddComponent<AudioSource>();
            a.clip = clip; a.loop = true; a.volume = 0; a.Play();
            return a;
        }
    }
}
