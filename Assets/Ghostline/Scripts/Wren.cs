using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Ghostline
{
    /// Wren, the voice in the player's ear. Story lines queue up; reactions only speak when they matter.
    /// Clips and subtitles come from Resources/Voice, recorded by VoiceSamples/record_wren.py.
    public class Wren : MonoBehaviour
    {
        [Serializable] class Line { public string id, text; }
        [Serializable] class Script { public Line[] lines; }

        public static Wren I;
        static readonly Dictionary<string, string> lastPick = new();     // survives a retry, so variants rotate

        public string Subtitle { get; private set; } = "";
        /// The line she said last, for tests.
        public static string Last { get; private set; } = "";
        public bool Speaking { get; private set; }

        static readonly HashSet<string> told = new();                    // tips already given in this mission

        readonly Dictionary<string, Line> script = new();
        readonly List<string> story = new();
        string telling;        // the story line being spoken, if any
        readonly Dictionary<string, float> readyAt = new();
        AudioSource voice;
        Alarm.Level was;
        GameManager.Phase phaseWas;
        float endAt, gap, idle, clock, safeUntil, pullT;
        bool held, wasLoud;
        readonly float[] wave = new float[512];

        void Awake()
        {
            I = this;
            foreach (var l in JsonUtility.FromJson<Script>(Resources.Load<TextAsset>("Voice/wren").text).lines) script[l.id] = l;
            voice = gameObject.AddComponent<AudioSource>();
            voice.spatialBlend = 0; voice.playOnAwake = false; voice.volume = 0.95f; voice.priority = 0;
        }

        /// Queue story lines, in order.
        public static void Say(params string[] ids) { if (I) foreach (var id in ids) I.story.Add(id); }

        /// One variant of a reaction. Skipped while she is talking unless it is urgent, and never spammed.
        /// A mission can add its own variants: "idle" also finds "encore_idle_1" during Encore.
        public static void React(string group, float cooldown, bool urgent = false)
        {
            if (!I || string.IsNullOrEmpty(group) || !I.Free(urgent)) return;
            if (I.readyAt.TryGetValue(group, out float t) && I.clock < t) return;
            lastPick.TryGetValue(group, out var last);
            string mine = GameManager.I.Job.voice + group + "_";
            var pick = I.script.Keys.Where(k => k.StartsWith(group + "_") || k.StartsWith(mine)).ToArray();
            if (pick.Length > 1) pick = pick.Where(k => k != last).ToArray();
            if (pick.Length == 0) return;
            I.readyAt[group] = I.clock + cooldown;
            I.Interrupt(lastPick[group] = pick[UnityEngine.Random.Range(0, pick.Length)]);
        }

        /// Advice for the first time something happens: the first of these lines she has not said in this mission yet.
        public static void Tip(params string[] ids)
        {
            if (!I || !I.Free(false)) return;
            foreach (var id in ids) if (told.Add(id)) { I.Interrupt(id); return; }
        }

        /// A tip that can not wait, and that nothing else may cut off.
        public static void Warn(string id)
        {
            if (!I || !I.Free(true) || !told.Add(id)) return;
            I.Interrupt(id);
            I.safeUntil = I.endAt;
        }

        /// Forget the tips given so far, and everything still waiting to be said.
        public static void NewJob() { told.Clear(); DropStory(); if (I) I.pullT = 0; }
        public static void DropStory() { if (I) I.story.Clear(); }

        bool Free(bool urgent) => clock >= safeUntil && (urgent || !Speaking && story.Count == 0);

        void Interrupt(string id)
        {
            if (Speaking && telling != null) story.Insert(0, telling);     // cut off: say it again later
            telling = null;
            Speak(id);
        }

        void Speak(string id)
        {
            if (!script.TryGetValue(id, out var l)) { Debug.LogWarning("Wren has no line " + id); return; }
            Last = id;
            voice.Stop();
            voice.clip = Resources.Load<AudioClip>("Voice/" + id);
            Subtitle = l.text; Speaking = true;
            endAt = clock + (voice.clip ? voice.clip.length : 2 + l.text.Length * 0.05f);
            gap = 0.45f;
            if (voice.clip) voice.Play();
            if (WrenFeed.I) WrenFeed.I.Say(l.text);
        }

        void Update()
        {
            var gm = GameManager.I;
            bool paused = gm.phase == GameManager.Phase.Paused || DebugMenu.Holding;
            if (paused != held) { held = paused; if (held) voice.Pause(); else voice.UnPause(); }
            WrenFeed.Voice = Mouth(paused);
            if (paused) return;
            clock += Time.unscaledDeltaTime;

            if (gm.phase != phaseWas)
            {
                if (gm.phase is GameManager.Phase.Dead or GameManager.Phase.Won) { story.Clear(); telling = null; safeUntil = 0; }
                if (gm.phase == GameManager.Phase.Dead) React("dead", 0, true);
                if (gm.phase == GameManager.Phase.Won) Interrupt("win_" + gm.Rank(out _).Split(' ')[0].ToLowerInvariant());
                phaseWas = gm.phase;
            }
            if (gm.Live) Watch(gm);
            voice.volume = 0.95f * Signal(gm);
            if (Speaking && clock >= endAt) Speaking = false;
            if (!Speaking && story.Count > 0 && Alarm.I.level != Alarm.Level.Combat && (gap -= Time.unscaledDeltaTime) <= 0) { telling = story[0]; story.RemoveAt(0); Speak(telling); }
        }

        /// How far her mouth is open: the loudness of the voice right now. -1 lets the call window guess from the text.
        float Mouth(bool paused)
        {
            if (paused || !Speaking) return 0;
            if (!voice.clip) return -1;
            voice.GetOutputData(wave, 0);
            float sum = 0;
            foreach (float s in wave) sum += s * s;
            return Mathf.Clamp01((Mathf.Sqrt(sum / wave.Length) - 0.015f) * 10);
        }

        void Watch(GameManager gm)
        {
            var lv = Alarm.I.level;
            if (lv != was)
            {
                if (lv == Alarm.Level.Combat) React("spotted", 12, true);
                else if (was == Alarm.Level.Combat && lv == Alarm.Level.Caution) React("lost", 15, true);     // before any waiting story line
                else if (was == Alarm.Level.Caution && lv == Alarm.Level.Calm && !gm.targetDown) React("calm", 40);
                was = lv;
            }
            if (gm.player.Health.Part < 0.4f) React("hurt", 30);
            if (HackSystem.I.ram < 1.5f && lv != Alarm.Level.Combat) React("ram", 75);
            if (lv == Alarm.Level.Combat && gm.TargetHere && gm.Target.Panicking) React(gm.Job.voice + "panic", 90);
            if (lv == Alarm.Level.Combat && gm.player.Hands.Focus is Elevator or Terminal && !gm.player.Hands.PromptOk) Tip("lock_1");
            if (Concert.I.On) Listen(gm, lv == Alarm.Level.Calm);
            bool still = gm.Playing && lv == Alarm.Level.Calm && gm.player.Speed < 0.2f && !HackSystem.I.Hijacked && GameInput.Look.sqrMagnitude < 0.01f;
            idle = still ? idle + Time.deltaTime : 0;
            if (idle > 40) { idle = 0; React("idle", 60); }
        }

        /// During the concert: she calls the loud and the quiet parts, and the song gets to her.
        void Listen(GameManager gm, bool calm)
        {
            bool isLoud = Concert.I.Loud;
            if (isLoud != wasLoud && calm) React(isLoud ? "encore_loud" : "encore_quiet", 110);
            wasLoud = isLoud;
            if (!Pulled(gm) || !calm || Speaking || story.Count > 0 || (pullT += Time.deltaTime) < 35) return;
            pullT = 0;
            Tip("encore_pull_1", "encore_pull_2", "encore_pull_3", "encore_pull_4");
        }

        /// She has one of the implants too. While the target sings upstairs, the signal reaches her.
        static bool Pulled(GameManager gm) => gm.Job.concert && gm.Live && gm.TargetHere;

        /// How badly the song has got to her, 0..1. It tears short holes in the call, more of them after every attack.
        public float Trouble { get; private set; }
        float Signal(GameManager gm)
        {
            int attacks = 0;
            if (Pulled(gm)) foreach (var id in told) if (id.StartsWith("encore_pull")) attacks++;
            Trouble = attacks / 4f;
            return Mathf.PerlinNoise(clock * 9, 0.5f) < 0.16f + Trouble * 0.16f && attacks > 0 ? 0.25f : 1;
        }
    }
}
