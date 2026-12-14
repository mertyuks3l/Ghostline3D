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
        public bool Speaking { get; private set; }

        readonly Dictionary<string, Line> script = new();
        readonly List<string> story = new();
        string telling;        // the story line being spoken, if any
        readonly Dictionary<string, float> readyAt = new();
        AudioSource voice;
        Alarm.Level was;
        GameManager.Phase phaseWas;
        float endAt, gap, idle, clock;
        bool held;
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
        public static void React(string group, float cooldown, bool urgent = false)
        {
            if (!I || (I.Speaking && !urgent) || (!urgent && I.story.Count > 0)) return;
            if (I.readyAt.TryGetValue(group, out float t) && I.clock < t) return;
            lastPick.TryGetValue(group, out var last);
            var pick = I.script.Keys.Where(k => k.StartsWith(group + "_") && k != last).ToArray();
            if (pick.Length == 0) return;
            I.readyAt[group] = I.clock + cooldown;
            if (I.Speaking && I.telling != null) I.story.Insert(0, I.telling);     // cut off: say it again later
            I.telling = null;
            I.Speak(lastPick[group] = pick[UnityEngine.Random.Range(0, pick.Length)]);
        }

        void Speak(string id)
        {
            if (!script.TryGetValue(id, out var l)) { Debug.LogWarning("Wren has no line " + id); return; }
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
                if (gm.phase == GameManager.Phase.Dead) { story.Clear(); telling = null; React("dead", 0, true); }
                phaseWas = gm.phase;
            }
            if (gm.Live) Watch(gm);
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
            bool still = gm.Playing && lv == Alarm.Level.Calm && gm.player.Speed < 0.2f && !HackSystem.I.Hijacked && GameInput.Look.sqrMagnitude < 0.01f;
            idle = still ? idle + Time.deltaTime : 0;
            if (idle > 40) { idle = 0; React("idle", 60); }
        }
    }
}
