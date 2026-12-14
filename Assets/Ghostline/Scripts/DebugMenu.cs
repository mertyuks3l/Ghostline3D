using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// F1: change the game's numbers while it runs. Changes last until the game is closed, also after dying
    /// or restarting a floor. Save keeps them for another day, and Load brings them back.
    public class DebugMenu : MonoBehaviour
    {
        /// One number or switch. Reads and writes the real field, so the menu always shows what the game uses.
        public class Value
        {
            public string tab, label;
            public float min, max, step, normal;
            public bool isSwitch;
            public Func<float> get;
            public Action<float> set;
            public Action refresh;

            public string Id => tab + "/" + label;
            public bool Changed => Mathf.Abs(get() - normal) > step * 0.25f;
            public string Show(float v) => isSwitch ? (v > 0.5f ? "on" : "off") : v.ToString(step >= 1 ? "0" : step >= 0.1f ? "0.#" : "0.##", CultureInfo.InvariantCulture);
        }

        public static DebugMenu I;
        public static bool Open { get; private set; }
        /// The world stands still while the menu is open, unless the player asked for it to carry on.
        public static bool Holding => Open && !keepRunning;
        /// Also true for the rest of the frame that closed the menu, so Esc does not pause the game as well.
        public static bool Blocking => Open || closedFrame == Time.frameCount;

        static bool keepRunning;
        static int closedFrame = -1;
        static string tab = "Player";
        static readonly Dictionary<string, float> changes = new();
        const string SaveKey = "debugValues";

        public readonly List<Value> values = new();
        VisualElement panel, tabs, rows;
        Label status;
        Button[] floorButtons;
        Button access, calm, refill;
        float messageT;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { changes.Clear(); Open = keepRunning = false; closedFrame = -1; tab = "Player"; }

        void Awake() { I = this; Open = false; }

        void Start()
        {
            List();
            foreach (var v in values)
            {
                v.normal = v.get();
                if (changes.TryGetValue(v.Id, out float c)) v.set(c);
            }
            HackSystem.I.ram = HackSystem.I.maxRam;
            Build();
        }

        void Update()
        {
            if (GameInput.Down(GameInput.Key.Debug, true)) Show(!Open);
            else if (Open && GameInput.Down(GameInput.Key.Pause, true)) Show(false);
            if (!Open) return;
            var gm = GameManager.I;
            foreach (var b in floorButtons) b.SetEnabled(gm.Playing);
            access.SetEnabled(gm.Live); calm.SetEnabled(gm.Live); refill.SetEnabled(gm.Live);
            if (messageT > 0 && (messageT -= Time.unscaledDeltaTime) <= 0) Count();
        }

        public void Show(bool on)
        {
            if (on == Open) return;
            if (!on) (panel.panel.focusController.focusedElement as VisualElement)?.Blur();      // a half-typed number counts
            Open = on;
            if (!on) closedFrame = Time.frameCount;
            panel.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
            if (on) { foreach (var v in values) v.refresh?.Invoke(); Count(); }
            GameManager.I.Sync();
        }

        // ------------------------------------------------------------------ values

        void Num(string t, string label, float min, float max, float step, Func<float> get, Action<float> set) =>
            values.Add(new Value { tab = t, label = label, min = min, max = max, step = step, get = get, set = set });
        void Switch(string t, string label, Func<bool> get, Action<bool> set) =>
            values.Add(new Value { tab = t, label = label, max = 1, step = 1, isSwitch = true, get = () => get() ? 1 : 0, set = v => set(v > 0.5f) });
        /// The same number on every object in the list.
        void All<T>(string t, string label, float min, float max, float step, T[] on, Func<T, float> get, Action<T, float> set)
        {
            if (on.Length > 0) Num(t, label, min, max, step, () => get(on[0]), v => { foreach (var o in on) set(o, v); });
        }
        /// Every floor's objects, not just the ones on the floor that is switched on.
        static T[] Every<T>() where T : Component => FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None);

        void List()
        {
            var gm = GameManager.I; var p = gm.player; var cam = gm.cam; var hs = HackSystem.I; var al = Alarm.I; var ceo = gm.ceo; var br = Hud.I.Breach;

            Switch("Player", "Can't be seen", () => p.unseen, v => p.unseen = v);
            Switch("Player", "Takes no damage", () => p.unhurt, v => p.unhurt = v);
            Num("Player", "Health", 5, 500, 5, () => p.maxHealth, v => { p.health = v * p.Health01; p.maxHealth = v; });
            Num("Player", "Walk speed", 0.5f, 10, 0.1f, () => p.walkSpeed, v => p.walkSpeed = v);
            Num("Player", "Run speed", 0.5f, 15, 0.1f, () => p.sprintSpeed, v => p.sprintSpeed = v);
            Num("Player", "Crouch speed", 0.5f, 8, 0.1f, () => p.crouchSpeed, v => p.crouchSpeed = v);
            Num("Player", "Walking is heard from (m)", 0, 30, 0.5f, () => p.walkNoise, v => p.walkNoise = v);
            Num("Player", "Running is heard from (m)", 0, 30, 0.5f, () => p.runNoise, v => p.runNoise = v);
            Num("Player", "Visibility when crouched", 0, 1.5f, 0.05f, () => p.crouchExposure, v => p.crouchExposure = v);
            Num("Player", "Visibility in the dark", 0, 1.5f, 0.05f, () => p.darkExposure, v => p.darkExposure = v);
            Num("Player", "Visibility when running", 0, 5, 0.1f, () => p.runExposure, v => p.runExposure = v);
            Num("Player", "Healing starts after (s)", 0, 20, 0.5f, () => p.healDelay, v => p.healDelay = v);
            Num("Player", "Healing per second", 0, 100, 1, () => p.healRate, v => p.healRate = v);

            Switch("Hacking", "Hacks are free", () => hs.freeHacks, v => hs.freeHacks = v);
            Num("Hacking", "RAM chips", 1, 20, 1, () => hs.maxRam, v => { bool full = hs.ram >= hs.maxRam; hs.maxRam = Mathf.RoundToInt(v); hs.ram = full ? hs.maxRam : Mathf.Min(hs.ram, hs.maxRam); });
            Num("Hacking", "RAM per second", 0, 5, 0.05f, () => hs.regen, v => hs.regen = v);
            Num("Hacking", "Hack range (m)", 2, 60, 1, () => hs.range, v => hs.range = v);
            Num("Hacking", "Upload time (s)", 0.05f, 3, 0.05f, () => hs.upload, v => hs.upload = v);
            All("Hacking", "Jammed door lasts (s)", 1, 60, 1, Every<Door>(), d => d.jamTime, (d, v) => d.jamTime = v);
            All("Hacking", "Looped camera lasts (s)", 1, 60, 1, Every<SecurityCam>(), c => c.loopTime, (c, v) => c.loopTime = v);
            Num("Hacking", "Terminal: time limit (s)", 5, 120, 1, () => br.traceTime, v => br.traceTime = v);
            Num("Hacking", "Terminal: cost of a miss", 0, 0.5f, 0.01f, () => br.missPenalty, v => br.missPenalty = v);
            Num("Hacking", "Terminal: ring speed", 0.1f, 3, 0.05f, () => br.spin, v => br.spin = v);
            Num("Hacking", "Terminal: gap size", 0.3f, 3, 0.05f, () => br.gapSize, v => br.gapSize = v);

            var enemies = Every<Enemy>();
            foreach (var (t, kind) in new[] { ("Guards", Enemy.Kind.Guard), ("Robots", Enemy.Kind.Sentry), ("Drones", Enemy.Kind.Drone) })
            {
                var e = enemies.Where(x => x.kind == kind).ToArray();
                All(t, "Sight distance (m)", 1, 30, 0.5f, e, x => x.viewDistance, (x, v) => x.viewDistance = v);
                All(t, "Sight angle", 10, 180, 1, e, x => x.viewAngle, (x, v) => x.viewAngle = v);
                All(t, "Notices you (speed)", 0, 4, 0.05f, e, x => x.noticeSpeed, (x, v) => x.noticeSpeed = v);
                All(t, "Hearing", 0, 3, 0.05f, e, x => x.hearing, (x, v) => x.hearing = v);
                All(t, "Patrol speed", 0.1f, 8, 0.1f, e, x => x.patrolSpeed, (x, v) => x.patrolSpeed = v);
                All(t, "Searching speed", 0.1f, 8, 0.1f, e, x => x.alertSpeed, (x, v) => x.alertSpeed = v);
                All(t, "Chase speed", 0.1f, 10, 0.1f, e, x => x.chaseSpeed, (x, v) => x.chaseSpeed = v);
                All(t, "Damage per hit", 0, 100, 1, e, x => x.damage, (x, v) => x.damage = v);
                All(t, "Accuracy", 0, 3, 0.05f, e, x => x.accuracy, (x, v) => x.accuracy = v);
                All(t, "Waits before shooting (s)", 0, 5, 0.1f, e, x => x.windup, (x, v) => x.windup = v);
                All(t, "Shots in a burst", 1, 20, 1, e, x => x.burst, (x, v) => x.burst = Mathf.RoundToInt(v));
                All(t, "Time between bursts (s)", 0, 5, 0.1f, e, x => x.burstPause, (x, v) => x.burstPause = v);
                All(t, "Down after a hack (s)", 1, 60, 1, e, x => x.DownTime, (x, v) => x.DownTime = v);
            }

            Num("Alarm", "Alarm lasts (s)", 1, 60, 1, () => al.combatHold, v => al.combatHold = v);
            Num("Alarm", "Search lasts (s)", 1, 90, 1, () => al.cautionHold, v => al.cautionHold = v);
            Num("Alarm", "Alarm calls enemies from (m)", 0, 80, 1, () => al.reach, v => al.reach = v);
            Num("Alarm", "Next alarm: longer search (s)", 0, 60, 1, () => al.extraSearch, v => al.extraSearch = v);
            Num("Alarm", "Next alarm: reaches further (m)", 0, 60, 1, () => al.extraReach, v => al.extraReach = v);
            Num("Alarm", "Each alarm: notices you faster (x)", 0, 2, 0.05f, () => al.extraNotice, v => al.extraNotice = v);
            var cams = Every<SecurityCam>();
            All("Alarm", "Camera: sight distance (m)", 1, 30, 0.5f, cams, c => c.viewDistance, (c, v) => c.viewDistance = v);
            All("Alarm", "Camera: sight angle", 5, 150, 1, cams, c => c.viewAngle, (c, v) => c.viewAngle = v);
            All("Alarm", "Camera: notices you (speed)", 0, 4, 0.05f, cams, c => c.noticeSpeed, (c, v) => c.noticeSpeed = v);
            All("Alarm", "Camera: time for one sweep (s)", 2, 30, 0.5f, cams, c => c.period, (c, v) => c.period = v);
            All("Alarm", "Laser damage", 0, 100, 1, Every<LaserGate>(), l => l.damage, (l, v) => l.damage = v);

            Num("Mordane", "Walk speed", 0.1f, 6, 0.05f, () => ceo.walkSpeed, v => ceo.walkSpeed = v);
            Num("Mordane", "Panic speed", 0.1f, 10, 0.1f, () => ceo.panicSpeed, v => ceo.panicSpeed = v);
            Num("Mordane", "Time at each stop (x)", 0.1f, 5, 0.1f, () => ceo.stopTime, v => ceo.stopTime = v);
            Num("Mordane", "Notices you (speed)", 0, 4, 0.05f, () => ceo.noticeSpeed, v => ceo.noticeSpeed = v);

            Num("View", "Game speed", 0.1f, 3, 0.05f, () => gm.speed, v => { gm.speed = v; gm.Sync(); });
            All("View", "Voices: guards and Mordane (x)", 0, 5, 0.1f, Every<VoiceBoost>(), b => b.loudness, (b, v) => b.loudness = v);
            Num("View", "Camera distance", 0.8f, 10, 0.1f, () => cam.distance, v => cam.distance = v);
            Num("View", "Camera to the side", -1.5f, 1.5f, 0.05f, () => cam.shoulder, v => cam.shoulder = v);
            Num("View", "Field of view", 30, 110, 1, () => cam.fov, v => cam.fov = v);
        }

        /// Set a value the way the menu does: rounded, within its limits, and remembered.
        public void Set(Value v, float to)
        {
            if (float.IsNaN(to)) to = v.normal;
            // Through decimal, so 0.1 steps give 0.3 and not 0.3000001.
            to = Mathf.Clamp((float)((decimal)v.step * Math.Round((decimal)Mathf.Clamp(to, v.min, v.max) / (decimal)v.step)), v.min, v.max);
            if (Mathf.Abs(to - v.normal) <= v.step * 0.25f) { to = v.normal; changes.Remove(v.Id); } else changes[v.Id] = to;
            v.set(to);
            v.refresh?.Invoke();
            Count();
        }

        public void ResetAll() { foreach (var v in values) if (v.Changed) Set(v, v.normal); changes.Clear(); Count(); }

        public void Save()
        {
            PlayerPrefs.SetString(SaveKey, string.Join("\n", changes.Select(c => c.Key + "=" + c.Value.ToString("R", CultureInfo.InvariantCulture))));
            PlayerPrefs.Save();
            Say(changes.Count == 0 ? "Saved the normal values" : "Saved");
        }

        public void Load()
        {
            if (!PlayerPrefs.HasKey(SaveKey)) { Say("Nothing saved yet"); return; }
            ResetAll();
            foreach (var line in PlayerPrefs.GetString(SaveKey).Split('\n'))
            {
                int eq = line.LastIndexOf('=');
                if (eq < 0) continue;
                var v = values.Find(x => x.Id == line[..eq]);
                if (v != null && float.TryParse(line[(eq + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out float n)) Set(v, n);
            }
            Say("Loaded");
        }

        /// The changed values as text, ready to paste into a message or a note.
        public string Report()
        {
            var lines = values.Where(v => v.Changed).Select(v => $"{v.tab} / {v.label}: {v.Show(v.normal)} -> {v.Show(v.get())}").ToArray();
            return lines.Length == 0 ? "Ghostline values: all normal" : "Ghostline values I changed:\n" + string.Join("\n", lines);
        }

        // --------------------------------------------------------------- shortcuts

        public void GoTo(int floor)
        {
            var gm = GameManager.I;
            if (!gm.Playing) return;
            HackSystem.I.ExitCamera();
            gm.clearance = Mathf.Max(gm.clearance, floor);      // what the player would have by then
            Show(false);
            gm.Travel(floor);
        }

        public void OpenEverything()
        {
            var gm = GameManager.I;
            gm.clearance = 2; gm.lasersOff = gm.interlocksOff = true;
            Say("Doors, lasers and interlocks are open");
        }

        public void EndAlarm() { Alarm.I.Stand_Down(); Say("Alarm ended"); }
        public void Refill() { GameManager.I.player.Heal(); HackSystem.I.ram = HackSystem.I.maxRam; Say("Health and RAM are full"); }

        // --------------------------------------------------------------- interface

        static T Put<T>(VisualElement parent, T e, string cls) where T : VisualElement { e.AddToClassList(cls); parent.Add(e); return e; }
        static Button Press(VisualElement parent, string text, Action a) => Put(parent, new Button(a) { text = text }, "dbg-btn");

        void Build()
        {
            panel = Put(GetComponent<UIDocument>().rootVisualElement, new VisualElement(), "dbg");
            var head = Put(panel, new VisualElement(), "dbg-line");
            Put(head, new Label("Debug menu"), "dbg-title");
            var run = Put(head, new Toggle("Keep the game running") { value = keepRunning }, "dbg-run");
            run.RegisterValueChangedCallback(e => { keepRunning = e.newValue; GameManager.I.Sync(); });
            Press(head, "Close", () => Show(false));

            tabs = Put(panel, new VisualElement(), "dbg-tabs");
            foreach (var t in values.Select(v => v.tab).Distinct()) Press(tabs, t, () => Pick(t)).name = t;
            rows = Put(panel, new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden }, "dbg-rows");

            var go = Put(panel, new VisualElement(), "dbg-line");
            floorButtons = new[] { 0, 1, 2 }.Select(i => Press(go, "Floor " + (i + 1), () => GoTo(i))).ToArray();
            access = Press(go, "Open everything", OpenEverything);
            calm = Press(go, "End alarm", EndAlarm);
            refill = Press(go, "Refill", Refill);

            var keep = Put(panel, new VisualElement(), "dbg-line");
            Press(keep, "Save", Save); Press(keep, "Load", Load);
            Press(keep, "Copy changes", () => { GUIUtility.systemCopyBuffer = Report(); Say("Copied"); });
            Press(keep, "Reset all", ResetAll);
            status = Put(keep, new Label(), "dbg-status");

            panel.style.display = DisplayStyle.None;
            Pick(tab);
            Count();
        }

        public void Pick(string t)
        {
            tab = t;
            foreach (var b in tabs.Children()) b.EnableInClassList("dbg-on", b.name == t);
            foreach (var v in values) v.refresh = null;
            rows.Clear();
            foreach (var v in values) if (v.tab == t) Row(v);
            ((ScrollView)rows).scrollOffset = Vector2.zero;
        }

        void Row(Value v)
        {
            var r = Put(rows, new VisualElement(), "dbg-row");
            Put(r, new Label(v.label), "dbg-name");
            if (v.isSwitch)
            {
                var s = Put(r, new Toggle(), "dbg-switch");
                s.RegisterValueChangedCallback(e => Set(v, e.newValue ? 1 : 0));
                v.refresh = () => { s.SetValueWithoutNotify(v.get() > 0.5f); r.EnableInClassList("dbg-changed", v.Changed); };
            }
            else
            {
                var s = Put(r, new Slider(v.min, v.max), "dbg-slider");
                var n = Put(r, new TextField { isDelayed = true, maxLength = 7 }, "dbg-num");      // applies on Enter or when leaving the box
                var back = Press(r, "Reset", () => Set(v, v.normal)); back.AddToClassList("dbg-back");
                s.RegisterValueChangedCallback(e => Set(v, e.newValue));
                n.RegisterValueChangedCallback(e =>
                {
                    if (float.TryParse(e.newValue.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out float f)) Set(v, f); else v.refresh();
                });
                v.refresh = () =>
                {
                    s.SetValueWithoutNotify(v.get()); n.SetValueWithoutNotify(v.Show(v.get()));
                    r.EnableInClassList("dbg-changed", v.Changed);
                };
            }
            v.refresh();
        }

        void Say(string t) { if (status == null) return; status.text = t; messageT = 2.5f; }
        void Count()
        {
            if (status == null) return;
            messageT = 0;
            int n = values.Count(v => v.Changed);
            status.text = n == 0 ? "All values normal" : n == 1 ? "1 value changed" : n + " values changed";
        }
    }
}
