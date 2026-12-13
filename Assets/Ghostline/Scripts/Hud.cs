using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// The whole interface, built in code on one UI Toolkit document and styled by Hud.uss.
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public StyleSheet sheet;

        VisualElement root, play, markers, hurt, tint, feed, fade, hackPanel, hackRows, promptBox, health, healthFill, menu;
        Label objective, optional, tabHint, subtitle, caller, banner, state, hackTitle, hackStatus, prompt, title, ceoLine;
        VisualElement ceoCard, ceoFace;
        TargetFeed target;
        bool briefing; float briefedAt;
        ChipRow ram;
        CallWindow call;
        float objectiveT;
        readonly List<Label> pool = new();
        Reticle reticle;
        MiniMap map;
        BreachView breach;
        Terminal breaching;
        float lineT, bannerT, titleT, fadeGoal;
        int used;

        static readonly Color Cyan = new(0.13f, 0.9f, 1), Red = new(1, 0.23f, 0.3f), Amber = new(1, 0.69f, 0.18f), White = new(0.87f, 0.96f, 1), Gold = new(1, 0.8f, 0.35f);

        void Awake()
        {
            I = this;
            root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(sheet);
            root.AddToClassList("root");
            var font = FontAsset.CreateFontAsset("Bahnschrift", "Regular") ?? FontAsset.CreateFontAsset("Segoe UI", "Regular") ?? FontAsset.CreateFontAsset("Arial", "Regular");
            if (font) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            Build();
            gameObject.AddComponent<DebugMenu>();
        }

        // ------------------------------------------------------------ construction

        static T Add<T>(VisualElement parent, T e, string cls) where T : VisualElement
        {
            foreach (var c in cls.Split(' ')) e.AddToClassList(c);
            parent.Add(e);
            return e;
        }
        static VisualElement Box(VisualElement p, string cls) => Add(p, new VisualElement { pickingMode = PickingMode.Ignore }, cls);
        static Label Text(VisualElement p, string cls, string t = "") => Add(p, new Label(t) { pickingMode = PickingMode.Ignore }, cls);

        void Build()
        {
            tint = Box(root, "full tint");
            hurt = Box(root, "full hurt");
            feed = Box(root, "full feed");
            Text(feed, "feed-tag", "Hijacked camera");
            Text(feed, "feed-help", "E: leave");

            play = Box(root, "full");
            markers = Box(play, "full");
            reticle = Add(play, new Reticle { pickingMode = PickingMode.Ignore }, "full");

            var obj = Box(play, "objective");
            ceoCard = Box(obj, "ceo");
            ceoFace = Box(ceoCard, "ceo-face");
            var who = Box(ceoCard, "ceo-text");
            Text(who, "ceo-name", "Silas Mordane");
            ceoLine = Text(who, "ceo-line");
            objective = Text(obj, "objective-main");
            optional = Text(obj, "objective-opt");
            tabHint = Text(obj, "objective-tab", "Tab: mission");

            state = Text(play, "state");
            banner = Text(play, "banner");
            title = Text(play, "floor-title");

            map = Add(play, new MiniMap { pickingMode = PickingMode.Ignore }, "map");

            var vitals = Box(play, "vitals");
            health = Box(vitals, "health");
            healthFill = Box(health, "health-fill");
            ram = Add(vitals, new ChipRow(FindAnyObjectByType<HackSystem>().maxRam), "ram");

            hackPanel = Box(play, "hack");
            hackTitle = Text(hackPanel, "hack-title");
            hackStatus = Text(hackPanel, "hack-status");
            hackRows = Box(hackPanel, "hack-rows");

            promptBox = Box(play, "prompt");
            Text(promptBox, "key", "E");
            prompt = Text(promptBox, "prompt-text");

            var sub = Box(play, "subtitle");
            subtitle = Text(sub, "line");
            call = Add(play, new CallWindow(), "call");
            caller = Text(play, "caller", "Wren");

            breach = Add(root, new BreachView(), "full breach");
            breach.style.display = DisplayStyle.None;

            menu = Add(root, new VisualElement(), "full menu");
            fade = Box(root, "full fade");
            fade.style.opacity = 1; fadeGoal = 0;
        }

        void Start()
        {
            target = TargetFeed.Make(GameManager.I.ceo);
            ceoFace.style.backgroundImage = Background.FromRenderTexture(target.Picture);
            if (GameManager.I.phase == GameManager.Phase.Title) ShowTitle();
        }

        // ---------------------------------------------------------------- messages

        public void Banner(string t, bool bad) { banner.text = t; banner.EnableInClassList("bad", bad); bannerT = 2.4f; }
        public void Title(string t) { title.text = t; titleT = 4; }
        public void Fade(float to) => fadeGoal = to;

        public void OpenBreach(Terminal t)
        {
            breaching = t;
            breach.Open(t.label, t.difficulty);
            breach.style.display = DisplayStyle.Flex;
        }

        public void CloseBreach()
        {
            breaching = null;
            breach.style.display = DisplayStyle.None;
        }

        // ------------------------------------------------------------------- frame

        void Update()
        {
            var gm = GameManager.I; var hs = HackSystem.I; var p = gm.player;
            float dt = Time.unscaledDeltaTime;
            fade.style.opacity = Mathf.MoveTowards(fade.resolvedStyle.opacity, fadeGoal, dt * 1.6f);

            bool show = gm.phase is GameManager.Phase.Playing or GameManager.Phase.Breach or GameManager.Phase.Travel;
            play.style.display = show ? DisplayStyle.Flex : DisplayStyle.None;
            feed.style.display = show && hs.Hijacked ? DisplayStyle.Flex : DisplayStyle.None;
            tint.style.opacity = Mathf.MoveTowards(tint.resolvedStyle.opacity, show && (hs.Vision || hs.Hijacked) ? 1 : 0, dt * 5);
            hurt.style.opacity = gm.phase == GameManager.Phase.Dead ? 0.8f : show ? Mathf.Clamp01(1 - (Time.time - p.LastHurt) * 1.8f) * 0.4f + Mathf.Clamp01(0.45f - p.Health01) * 0.7f : 0;

            if (gm.phase == GameManager.Phase.Breach && breaching) RunBreach(Time.deltaTime);
            bool ceoHere = gm.floor == 2 && !gm.targetDown;
            target.Show(briefing || gm.MissionsOpen ? TargetFeed.Shot.Body : show && ceoHere ? TargetFeed.Shot.Face : TargetFeed.Shot.Off);
            if (briefing && Time.unscaledTime - briefedAt > 0.3f && (GameInput.Down(GameInput.Key.Confirm) || GameInput.Down(GameInput.Key.Interact))) Infiltrate();
            else if (briefing && GameInput.Down(GameInput.Key.Pause)) ShowTitle();
            if (!show) return;

            // The goal shows when it changes, then gets out of the way. Network vision (Q) brings it back.
            string goal = gm.Objective(out var at, out var opt);
            if (goal != objective.text) { objective.text = goal; objectiveT = 8; }
            if (hs.Vision) objectiveT = Mathf.Max(objectiveT, 1);
            objectiveT -= dt;
            objective.style.opacity = optional.style.opacity = tabHint.style.opacity = Mathf.Clamp01(objectiveT);
            optional.text = opt ?? "";
            optional.style.display = opt == null ? DisplayStyle.None : DisplayStyle.Flex;
            ceoCard.style.display = ceoHere ? DisplayStyle.Flex : DisplayStyle.None;
            if (ceoHere) ceoLine.text = gm.ceo.Doing;

            Status(gm, p);
            ram.Set(hs.maxRam, Mathf.FloorToInt(hs.ram + 0.001f), hs.Denied == "Not enough RAM" ? Red : Cyan);
            health.style.opacity = Mathf.MoveTowards(health.resolvedStyle.opacity, p.Health01 < 0.995f ? 1 : 0, dt * 2);
            healthFill.style.width = Length.Percent(p.Health01 * 100);
            healthFill.style.backgroundColor = p.Health01 > 0.45f ? White : Red;

            HackPanel(hs);
            promptBox.style.display = p.FocusPrompt != null && gm.Playing ? DisplayStyle.Flex : DisplayStyle.None;
            prompt.text = p.FocusPrompt ?? "";
            promptBox.EnableInClassList("locked", !p.FocusOk);

            Subtitles(dt);
            bannerT -= dt; banner.style.opacity = Mathf.Clamp01(bannerT * 2.5f);
            titleT -= dt; title.style.opacity = Mathf.Clamp01(titleT);

            Markers(gm, hs, at);
            reticle.Refresh(gm, hs);
            map.Refresh(gm, at);
        }

        void Status(GameManager gm, Player p)
        {
            string t; Color c;
            bool seen = false;
            foreach (var e in Enemy.Active) seen |= e.SeesPlayer;
            switch (Alarm.I.level)
            {
                case Alarm.Level.Combat: t = seen ? "Compromised" : "Break line of sight"; c = Red; break;
                case Alarm.Level.Caution: t = "Searching " + Mathf.CeilToInt(Alarm.I.SearchLeft); c = Amber; break;
                default: t = seen ? "In view" : ""; c = Amber; break;     // nothing to say means nobody knows you are here
            }
            state.text = t; state.style.color = c;
        }

        void HackPanel(HackSystem hs)
        {
            var t = hs.Target;
            hackPanel.style.display = t ? DisplayStyle.Flex : DisplayStyle.None;
            if (!t) return;
            hackTitle.text = t.title;
            hackStatus.text = hs.Denied ?? t.Status ?? "";
            hackStatus.EnableInClassList("bad", hs.Denied != null);
            while (hackRows.childCount < t.options.Count)
            {
                var r = Box(hackRows, "row");
                Text(r, "key"); Text(r, "row-label"); Add(r, new ChipRow(1, 0.62f), "row-cost"); Box(r, "row-progress");
            }
            for (int i = 0; i < hackRows.childCount; i++)
            {
                var r = hackRows[i];
                bool on = i < t.options.Count;
                r.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;
                if (!on) continue;
                var o = t.options[i];
                ((Label)r[0]).text = (i + 1).ToString();
                ((Label)r[1]).text = o.label;
                ((ChipRow)r[2]).Set(o.cost, o.cost, !hs.CanPay(o) && hs.UploadIndex != i ? Red : Cyan);
                r.EnableInClassList("off", o.blocked() != null || !hs.CanPay(o) && hs.UploadIndex != i);
                r[3].style.width = Length.Percent(hs.UploadIndex == i ? hs.Uploading * 100 : 0);
            }
        }

        void Subtitles(float dt)
        {
            // The words stay up for as long as Wren is saying them.
            lineT = Wren.I.Speaking ? 0.6f : lineT - dt;
            subtitle.text = Wren.I.Subtitle;
            subtitle.parent.style.opacity = Mathf.Clamp01(lineT * 3);
            caller.style.opacity = call.Step(lineT > 0, dt);
        }

        // ----------------------------------------------------------- world markers

        Label Mark(Vector3 world, string cls, string text, Color c, bool clampToEdge = false)
        {
            var cam = GameManager.I.cam.Cam;
            Vector3 v = cam.WorldToViewportPoint(world);
            if (v.z < 0) { if (!clampToEdge) return null; v.x = 1 - v.x; v.y = 0.04f; }
            if (clampToEdge) { v.x = Mathf.Clamp(v.x, 0.05f, 0.95f); v.y = Mathf.Clamp(v.y, 0.1f, 0.88f); }
            else if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) return null;
            if (used == pool.Count) pool.Add(new Label { pickingMode = PickingMode.Ignore });
            var l = pool[used++];
            if (l.parent == null) markers.Add(l);
            l.ClearClassList();
            l.AddToClassList("mark"); foreach (var c1 in cls.Split(' ')) l.AddToClassList(c1);
            l.text = text; l.style.color = c; l.style.borderTopColor = l.style.borderBottomColor = l.style.borderLeftColor = l.style.borderRightColor = c;
            l.style.left = Length.Percent(v.x * 100); l.style.top = Length.Percent((1 - v.y) * 100);
            l.style.display = DisplayStyle.Flex;
            return l;
        }

        /// Close enough to the crosshair to be worth naming, so labels never pile up.
        static bool Near(Vector3 world)
        {
            Vector3 v = GameManager.I.cam.Cam.WorldToViewportPoint(world);
            return v.z > 0 && new Vector2((v.x - 0.5f) * 1.78f, v.y - 0.5f).magnitude < 0.13f;
        }

        void Markers(GameManager gm, HackSystem hs, Vector3? goal)
        {
            used = 0;
            Vector3 eye = gm.cam.transform.position;
            if (goal is Vector3 g)
            {
                float d = Vector3.Distance(gm.player.transform.position, g);
                bool him = gm.floor == 2 && !gm.targetDown;        // say who it is, not just how far
                Mark(g, him ? "goal goal-him" : "goal", (him ? "Mordane  " : "") + Mathf.RoundToInt(d) + "m", Gold, true);
            }
            foreach (var h in Hackable.All)
            {
                if (h == hs.Hijack) continue;
                if (h is Enemy e)
                {
                    Vector3 top = e.Anchor + Vector3.up * (e.kind == Enemy.Kind.Guard ? 0.75f : 0.8f);
                    if (e.state == Enemy.State.Combat) Mark(top, "alert", "!", Red);
                    else if (e.state is Enemy.State.Investigate or Enemy.State.Search) Mark(top, "alert", "?", Amber);
                    else if (e.state == Enemy.State.Disabled) Mark(top, "node", e.Status, Cyan);
                    if (hs.Vision || e.tagged) Mark(e.Anchor, "foe", "", e.state == Enemy.State.Combat ? Red : Amber);
                }
                else if (hs.Vision && h.Targetable && Vector3.Distance(eye, h.Anchor) < 40) Mark(h.Anchor, "device", h is Door || !Near(h.Anchor) ? "" : h.title, Cyan);
            }
            if (hs.Target) Mark(hs.Target.Anchor, "target", "", White);
            for (int i = used; i < pool.Count; i++) pool[i].style.display = DisplayStyle.None;
        }

        // ------------------------------------------------------------------ breach

        void RunBreach(float dt)
        {
            // an alarm shuts the terminal in the player's face
            if (GameInput.Down(GameInput.Key.Pause) || Alarm.I.Lockdown) { var t = breaching; CloseBreach(); t.Finish(false); return; }
            // The E press that opened the terminal is still "down" this frame; it must not count as a lock attempt.
            bool hit = breach.Armed && (GameInput.Down(GameInput.Key.Confirm) || GameInput.Down(GameInput.Key.Interact));
            var r = breach.Step(dt, hit);
            if (r == BreachView.Result.Running) return;
            var term = breaching;
            CloseBreach();
            if (r == BreachView.Result.Success) { Sfx.Play("hackDone", 0.8f); term.Finish(true); } else term.Traced();
        }

        public BreachView Breach => breach;

        // ------------------------------------------------------------------- menus

        Button Btn(VisualElement p, string t, System.Action a, bool main = false)
        {
            var b = new Button(() => { Sfx.Play("tick", 0.6f); a(); }) { text = t };
            b.AddToClassList("btn"); if (main) b.AddToClassList("btn-main");
            p.Add(b);
            return b;
        }

        VisualElement Page(string cls)
        {
            menu.Clear();
            menu.style.display = DisplayStyle.Flex;
            return Add(menu, new VisualElement(), "page " + cls);
        }

        void HideMenu() { briefing = false; menu.Clear(); menu.style.display = DisplayStyle.None; }

        void ShowTitle()
        {
            briefing = false;
            var p = Page("title-page");
            Text(p, "logo", "GHOSTLINE");
            Text(p, "logo-sub", "Kill switch");
            Text(p, "pitch", "One hacker. One tower. One man who owns forty million off switches. You can't outfight what's inside, so make it fight for you.");
            Btn(p, "Infiltrate", ShowTarget, true);
            Btn(p, "How to play", ShowHelp);
            Btn(p, "Quit", Quit);
        }

        void Infiltrate() { HideMenu(); GameManager.I.Begin(true); }

        VisualElement Portrait(VisualElement p, string cls)
        {
            var e = Box(p, cls);
            e.style.backgroundImage = Background.FromRenderTexture(target.Picture);
            return e;
        }

        static void Fact(VisualElement p, string k, string v) { var r = Box(p, "fact"); Text(r, "fact-k", k); Text(r, "fact-v", v); }

        /// Who the job is about, before it starts. The player has to be able to pick him out of a crowd.
        void ShowTarget()
        {
            briefing = true; briefedAt = Time.unscaledTime;
            var p = Page("target-page");
            Portrait(p, "portrait");
            var t = Add(p, new VisualElement(), "target-side");
            Text(t, "target-tag", "Your target");
            Text(t, "h1 target-name", "Silas Mordane");
            Text(t, "pitch", "He runs this tower. Forty million people carry his kill switch in their heads, and tomorrow he sells it.");
            Fact(t, "Looks like", "White suit, silver hair, one black and gold arm. No gun");
            Fact(t, "Where", "The penthouse, floor 3. He walks from desk to monument to immersion chair to bar, all night");
            Fact(t, "Guarded by", "One very big enforcer who follows him everywhere");
            Fact(t, "Careful", "You have no gun and a few hits kill you. Running is loud. An alarm locks every lift and terminal until they lose you");
            var row = Add(t, new VisualElement(), "btn-row");
            Btn(row, "Start the job", Infiltrate, true);
            Btn(row, "Back", ShowTitle);
            Text(t, "small", "Space: start     In the tower, Tab shows your mission");
        }

        /// Tab: the main mission, what to do now, what is optional and what is done.
        public void ShowMissions(bool on)
        {
            if (!on) { HideMenu(); return; }
            var gm = GameManager.I;
            int now = Mathf.Min(Missions.Current(gm), Missions.Steps.Length - 1);
            var extras = Missions.Optional(gm);
            var page = Page("mission-page");

            var left = Box(page, "mission-left");
            Portrait(left, "mission-portrait");
            Text(left, "mission-head", "Main mission");
            Text(left, "mission-main", Missions.Main);
            Text(left, "mission-how", gm.targetDown ? "He is dead. Get out." : "White suit, silver hair, one black and gold arm. " + (gm.floor == 2 ? "He is on this floor." : "He is in the penthouse, floor 3."));

            var right = Box(page, "mission-right");
            var cur = Box(right, "mission-current");
            Text(cur, "mission-head", "Current mission");
            Text(cur, "mission-now", Missions.Steps[now].name);
            Text(cur, "mission-how", Missions.Steps[now].how);

            var cols = Box(right, "mission-cols");
            var opt = Box(cols, "mission-col");
            Text(opt, "mission-head", "Optional");
            foreach (var x in extras) if (x.state != Missions.State.Done) Job(opt, x.name, x.state == Missions.State.Failed ? x.note : x.how, x.state);

            var done = Box(cols, "mission-col");
            Text(done, "mission-head", "Completed");
            for (int i = 0; i < now; i++) Job(done, Missions.Steps[i].name, null, Missions.State.Done);
            foreach (var x in extras) if (x.state == Missions.State.Done) Job(done, x.name, "Optional", x.state);
            if (done.childCount == 1) Text(done, "mission-how", "Nothing yet");

            Text(page, "mission-foot", "Step " + (now + 1) + " of " + Missions.Steps.Length + "     Tab: back to the game");
        }

        static void Job(VisualElement p, string name, string note, Missions.State s)
        {
            var r = Box(p, "job");
            r.EnableInClassList("job-done", s == Missions.State.Done);
            r.EnableInClassList("job-failed", s == Missions.State.Failed);
            Box(r, "job-box");
            var t = Box(r, "job-text");
            Text(t, "job-name", name);
            if (note != null) Text(t, "job-note", (s == Missions.State.Failed ? "Failed: " : "") + note);
        }

        static readonly string[,] Help =
        {
            { "W A S D", "Move. Hold Shift to run. The ring on the map shows how far you are heard" },
            { "C", "Crouch: quiet, harder to see, fits through yellow vents" },
            { "Mouse", "Look. Centre a device to target it" },
            { "1 2 3", "Run an exploit on the target. It costs the chips shown, and they refill slowly" },
            { "Q", "Network vision: see devices and tagged enemies through walls, and your current goal" },
            { "E", "Use terminals and lifts. Leave a hijacked camera" },
            { "Tab", "Mission: your target, what to do now, what is optional and what is done" },
            { "Esc", "Pause" },
            { "F1", "Debug menu: change the game's values while you play" },
        };

        void HelpRows(VisualElement p)
        {
            for (int i = 0; i < Help.GetLength(0); i++)
            {
                var r = Box(p, "help-row");
                Text(r, "key wide", Help[i, 0]); Text(r, "help-text", Help[i, 1]);
            }
        }

        void ShowHelp()
        {
            var p = Page("help-page");
            Text(p, "h1", "How to play");
            HelpRows(p);
            Text(p, "note", "Guards fill a warning arc before they are sure of you. Break line of sight while it is still amber. An alarm locks every lift and terminal until they lose you, and each new alarm makes the floor harder. Hijack a camera to hack things from the other side of the building. Cut the lights to walk past people.");
            Btn(p, "Back", ShowTitle, true);
        }

        public void ShowPause(bool on)
        {
            if (!on) { HideMenu(); return; }
            var p = Page("help-page");
            Text(p, "h1", "Paused");
            Text(p, "note", GameManager.I.Objective(out _, out _) + (GameManager.I.clearance > 0 ? ". You have clearance " + GameManager.I.clearance + "." : "."));
            HelpRows(p);
            Slide(p, "Mouse sensitivity", 0.03f, 0.35f, GameInput.Sensitivity, v => GameInput.Sensitivity = v);
            Slide(p, "Volume", 0, 1, AudioListener.volume, v => AudioListener.volume = v);
            var row = Add(p, new VisualElement(), "btn-row");
            Btn(row, "Resume", () => GameManager.I.SetPaused(false), true);
            Btn(row, "Restart floor", () => GameManager.I.Retry());
            Btn(row, "Title screen", () => GameManager.I.ToTitle());
            Btn(row, "Debug menu", () => DebugMenu.I.Show(true));
        }

        static void Slide(VisualElement p, string name, float a, float b, float v, System.Action<float> set)
        {
            var s = new Slider(name, a, b) { value = v };
            s.AddToClassList("slide");
            s.RegisterValueChangedCallback(e => set(e.newValue));
            p.Add(s);
        }

        public void ShowDead()
        {
            var p = Page("end-page dead");
            Text(p, "h1 big", "Signal lost");
            Text(p, "pitch", "They found you on floor " + (GameManager.I.floor + 1) + ". You keep the clearance you stole before this floor.");
            Btn(p, "Try this floor again", () => GameManager.I.Retry(), true);
            Btn(p, "Title screen", () => GameManager.I.ToTitle());
        }

        public void ShowWin()
        {
            var gm = GameManager.I;
            var p = Page("end-page");
            string rank = gm.Rank(out string line);
            Text(p, "h1 big", rank);
            Text(p, "pitch", line);
            var s = Box(p, "stats");
            void Stat(string k, string v) { var b = Box(s, "stat"); Text(b, "stat-v", v); Text(b, "stat-k", k); }
            Stat("Cause of death", gm.method);
            Stat("Time inside", Mathf.FloorToInt(gm.missionTime / 60) + ":" + Mathf.FloorToInt(gm.missionTime % 60).ToString("00"));
            Stat("Times seen", gm.timesSeen.ToString());
            var extra = Box(p, "win-extras");
            foreach (var x in Missions.Optional(gm)) Job(extra, x.name, x.state == Missions.State.Done ? null : x.note, x.state);
            Btn(p, "Play again", () => GameManager.I.ToTitle(), true);
            Btn(p, "Quit", Quit);
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
