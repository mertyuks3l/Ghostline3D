using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// Voices for guards, androids and the targets. Each line comes from where the speaker stands and is muffled by walls,
    /// so listening tells the player who is near. Clips live in Resources/Voice; a line without a clip is skipped.
    public class Barks : MonoBehaviour
    {
        public enum Cast { Guard, Android, Mordane, Mirelle }

        // line numbers for each moment, first and last, matching VoiceSamples/RECORDING_SCRIPT.md
        static readonly Dictionary<string, (int from, int to)> lines = new()
        {
            ["guard idle"] = (1, 4), ["guard notice"] = (5, 8), ["guard noise"] = (9, 10), ["guard sight"] = (11, 14), ["guard chase"] = (15, 17),
            ["guard lost"] = (18, 20), ["guard clear"] = (21, 23), ["guard order"] = (24, 25), ["guard hacked"] = (26, 27), ["guard body"] = (28, 29),
            ["guard can"] = (36, 37), ["encore_guard idle"] = (30, 32), ["encore_guard noise"] = (33, 33), ["encore_guard body"] = (34, 35),
            ["android idle"] = (1, 1), ["android notice"] = (2, 3), ["android noise"] = (2, 2), ["android sight"] = (4, 4), ["android chase"] = (5, 5),
            ["android lost"] = (6, 6), ["android clear"] = (7, 7), ["android hacked"] = (8, 8),
            ["mordane desk"] = (1, 3), ["mordane monument"] = (4, 5), ["mordane chair"] = (6, 7), ["mordane bar"] = (8, 9), ["mordane seen"] = (10, 11),
            ["mordane panic"] = (12, 14), ["mordane after"] = (15, 16), ["mordane die"] = (17, 19),
            ["mirelle sing"] = (1, 4), ["mirelle holo"] = (5, 7), ["mirelle suite"] = (8, 10), ["mirelle seen"] = (11, 12),
            ["mirelle panic"] = (13, 15), ["mirelle after"] = (16, 17), ["mirelle die"] = (18, 20),
        };

        class Mouth { public AudioSource src; public AudioLowPassFilter wall; public Transform who; public float height, gain, open = 1; }

        const float Reach = 24;
        /// Somebody is talking within earshot: the music makes room.
        public static bool Talking { get { if (I && !I.held) foreach (var m in I.mouths) if (m.src.isPlaying) return true; return false; } }
        static Barks I;
        static readonly Dictionary<string, AudioClip[]> clips = new();
        static readonly Dictionary<string, AudioClip> lastPick = new();
        readonly Dictionary<string, float> readyAt = new();
        readonly List<Mouth> mouths = new();
        bool held;

        /// What was said last, for tests and debugging.
        public static string Last { get; private set; } = "";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { clips.Clear(); lastPick.Clear(); Last = ""; I = null; }

        void Awake()
        {
            I = this;
            for (int i = 0; i < 3; i++)
            {
                var go = new GameObject("Mouth"); go.transform.SetParent(transform);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 1; a.spread = 25; a.dopplerLevel = 0;
                a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 7; a.maxDistance = Reach + 16;
                mouths.Add(new Mouth { src = a, wall = go.AddComponent<AudioLowPassFilter>() });
                go.AddComponent<VoiceBoost>();
            }
        }

        /// All clips for a moment: the ones everybody shares, and the ones only this mission has.
        static AudioClip[] Find(Cast cast, string moment)
        {
            string who = cast.ToString().ToLowerInvariant(), key = who + " " + moment, mine = GameManager.I.Job.voice + key;
            if (clips.TryGetValue(mine, out var found)) return found;
            var list = new List<AudioClip>();
            void Add(string k)
            {
                if (!lines.TryGetValue(k, out var r)) return;
                for (int n = r.from; n <= r.to; n++) { var c = Resources.Load<AudioClip>("Voice/" + who + "_" + n.ToString("00")); if (c) list.Add(c); }
            }
            if (mine != key) Add(mine);
            if (list.Count == 0 || moment != "body") Add(key);               // the shared lines about the body name Mordane
            if (list.Count == 0 && moment == "can") return Find(cast, "noise");
            return clips[mine] = list.ToArray();
        }

        /// Say a line for this moment. False if it stays silent: no clip, out of earshot, or someone said it just now.
        /// Urgent lines cut the speaker off mid-sentence; others wait their turn.
        public static bool Say(Transform who, Cast cast, string moment, float cooldown, bool urgent = false, float pitch = 1, float height = 1.6f)
        {
            if (!I || !who) return false;
            string key = cast + moment;
            if (I.readyAt.TryGetValue(key, out float t) && Time.time < t) return false;
            Vector3 to = who.position - GameManager.I.player.transform.position;
            if (Mathf.Abs(to.y) > 5 || to.magnitude > Reach) return false;
            var pick = Find(cast, moment);
            if (pick.Length == 0) return false;

            Mouth m = null; int busy = 0;
            foreach (var x in I.mouths)
            {
                if (!x.src.isPlaying) continue;
                busy++;
                if (x.who == who) { if (!urgent) return false; m = x; }
            }
            if (m == null && busy > 0 && !urgent) return false;        // people take turns
            if (m == null) m = I.mouths.Find(x => !x.src.isPlaying);
            if (m == null) return false;

            lastPick.TryGetValue(key, out var last);
            var c = pick[Random.Range(0, pick.Length)];
            if (c == last && pick.Length > 1) c = pick[(System.Array.IndexOf(pick, c) + 1) % pick.Length];
            lastPick[key] = c;
            I.readyAt[key] = Time.time + cooldown;
            m.src.Stop();
            m.who = who; m.height = height; m.gain = moment == "idle" ? 0.85f : 1; m.open = Clear(m) ? 1 : 0;
            m.src.clip = c; m.src.pitch = pitch;
            I.Place(m);
            m.src.Play();
            Last = c.name + (m.open > 0 ? "" : " (through a wall)");
            return true;
        }

        static bool Clear(Mouth m) => !Physics.Linecast(m.who.position + Vector3.up * m.height, GameManager.I.player.HeadPos, Layers.Sight);

        void Place(Mouth m)
        {
            m.src.transform.position = m.who.position + Vector3.up * m.height;
            m.wall.cutoffFrequency = Mathf.Lerp(1900, 22000, m.open * m.open);
            m.src.volume = m.gain * Mathf.Lerp(0.75f, 1, m.open) * (Wren.I && Wren.I.Speaking ? 0.65f : 1);
        }

        void Update()
        {
            bool hold = GameManager.I.phase == GameManager.Phase.Paused || DebugMenu.Holding;
            if (hold != held) { held = hold; foreach (var m in mouths) if (hold) m.src.Pause(); else m.src.UnPause(); }
            if (hold) return;
            foreach (var m in mouths)
            {
                if (!m.src.isPlaying) continue;
                if (!m.who || !m.who.gameObject.activeInHierarchy) { m.src.Stop(); continue; }     // the player changed floors
                m.open = Mathf.MoveTowards(m.open, Clear(m) ? 1 : 0, Time.deltaTime * 4);
                Place(m);
            }
        }
    }
}
