using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Every page that covers the game: title, choosing a job, briefing, help, pause, missions, and the two endings.
    /// Which one is up follows the phase of the game.
    [RequireComponent(typeof(Hud))]
    public class MenuPages : MonoBehaviour
    {
        enum Screen { None, Other, Jobs, Briefing, Missions }

        Hud hud;
        VisualElement menu;
        Screen open;
        float openedAt;

        void Awake()
        {
            hud = GetComponent<Hud>();
            menu = Ui.Add(hud.Front, new VisualElement(), "full menu");
            menu.Show(false);
        }

        void OnEnable() => GameEvents.PhaseChanged += OnPhase;
        void OnDisable() => GameEvents.PhaseChanged -= OnPhase;

        void OnPhase(GameManager.Phase p)
        {
            switch (p)
            {
                case GameManager.Phase.Title: ShowTitle(); break;
                case GameManager.Phase.Paused: if (GameManager.I.MissionsOpen) ShowMissions(); else ShowPause(); break;
                case GameManager.Phase.Dead: ShowDead(); break;
                case GameManager.Phase.Won: ShowWin(); break;
                default: if (open != Screen.None) Hide(); break;
            }
        }

        void Update()
        {
            var gm = GameManager.I;
            // a target's camera only runs while their picture is on screen
            bool card = gm.TargetHere && (gm.Live || gm.phase == GameManager.Phase.Travel);
            for (int i = 0; i < Missions.All.Length; i++)
            {
                bool page = open == Screen.Jobs || i == gm.JobIndex && open is Screen.Briefing or Screen.Missions;
                if (page || i == gm.JobIndex && card) hud.Portrait(i).Show(page ? TargetFeed.Shot.Body : TargetFeed.Shot.Face);
                else hud.StopPortrait(i);
            }

            if (open == Screen.Jobs && GameInput.Down(GameInput.Key.Pause)) ShowTitle();
            if (open != Screen.Briefing) return;
            if (GameInput.Down(GameInput.Key.Pause)) ShowJobs();
            else if (Time.unscaledTime - openedAt > 0.3f && (GameInput.Down(GameInput.Key.Confirm) || GameInput.Down(GameInput.Key.Interact))) Infiltrate();
        }

        VisualElement Page(string cls)
        {
            open = Screen.Other;
            menu.Clear();
            menu.Show(true);
            return Ui.Add(menu, new VisualElement(), "page " + cls);
        }

        void Hide() { open = Screen.None; menu.Clear(); menu.Show(false); }

        void ShowTitle()
        {
            var p = Page("title-page");
            Ui.Text(p, "logo", "GHOSTLINE");
            Ui.Text(p, "logo-sub", "Kill switch");
            Ui.Text(p, "pitch", "One hacker, no gun, and a kill switch in forty million heads. You can't outfight what's inside, so make it fight for you.");
            Ui.Button(p, "Infiltrate", ShowJobs, true);
            Ui.Button(p, "How to play", ShowHelp);
            Ui.Button(p, "Quit", Quit);
        }

        static void Infiltrate() => GameManager.I.Begin(true);

        VisualElement Portrait(VisualElement p, string cls, int mission)
        {
            var e = Ui.Box(p, cls);
            e.style.backgroundImage = Background.FromRenderTexture(hud.Portrait(mission).Picture);
            return e;
        }

        /// Pick a mission by its target.
        void ShowJobs()
        {
            var p = Page("jobs-page");
            open = Screen.Jobs;
            Ui.Text(p, "h1", "Choose a job");
            var row = Ui.Box(p, "jobs-row");
            for (int i = 0; i < Missions.All.Length; i++)
            {
                int mine = i; var m = Missions.All[i];
                var b = Ui.Button(row, "", () => { GameManager.I.Choose(mine); ShowTarget(); });
                b.ClearClassList(); b.AddToClassList("pick");
                Portrait(b, "pick-picture", i);
                Ui.Text(b, "pick-title", m.title);
                Ui.Text(b, "pick-who", m.target);
                Ui.Text(b, "pick-where", m.place + ", " + m.floors + " floors");
            }
            Ui.Button(p, "Back", ShowTitle);
        }

        /// Easy, Normal, Hard. The choice is remembered for next time.
        static void ShowLevels(VisualElement p)
        {
            var gm = GameManager.I;
            var row = Ui.Box(p, "level-row");
            Ui.Text(row, "fact-k", "Difficulty");
            var note = Ui.Text(p, "level-note");
            var all = new Button[gm.difficulties.Length];
            void Pick(int i)
            {
                gm.HardnessIndex = i;
                note.text = gm.Difficulty.summary;
                for (int k = 0; k < all.Length; k++) all[k].EnableInClassList("level-on", k == i);
            }
            for (int i = 0; i < all.Length; i++)
            {
                int mine = i;
                all[i] = Ui.Button(row, gm.difficulties[i].label, () => Pick(mine));
                all[i].RemoveFromClassList("btn"); all[i].AddToClassList("level");
            }
            Pick(gm.HardnessIndex);
        }

        static void Fact(VisualElement p, string k, string v) { var r = Ui.Box(p, "fact"); Ui.Text(r, "fact-k", k); Ui.Text(r, "fact-v", v); }

        /// Who the job is about, before it starts. The player has to be able to pick them out of a crowd.
        void ShowTarget()
        {
            var p = Page("target-page");
            open = Screen.Briefing; openedAt = Time.unscaledTime;
            var m = GameManager.I.Job;
            Portrait(p, "portrait", GameManager.I.JobIndex);
            var t = Ui.Add(p, new VisualElement(), "target-side");
            Ui.Text(t, "target-tag", "Your target");
            Ui.Text(t, "h1 target-name", m.target);
            Ui.Text(t, "pitch", m.pitch);
            Fact(t, "Looks like", m.looks);
            Fact(t, "Where", m.where);
            Fact(t, "Guarded by", m.guardedBy);
            Fact(t, "Careful", m.careful);
            ShowLevels(t);
            var row = Ui.Add(t, new VisualElement(), "btn-row");
            Ui.Button(row, "Start the job", Infiltrate, true);
            Ui.Button(row, "Back", ShowJobs);
            Ui.Text(t, "small", "Space: start     Once you are in, Tab shows your mission");
        }

        /// Tab: the main mission, what to do now, what is optional and what is done.
        void ShowMissions()
        {
            var gm = GameManager.I;
            var m = gm.Job;
            int now = Mathf.Min(Missions.Current(gm), m.steps.Length - 1);
            var extras = Missions.Optional(gm);
            var page = Page("mission-page");
            open = Screen.Missions;

            var left = Ui.Box(page, "mission-left");
            Portrait(left, "mission-portrait", gm.JobIndex);
            Ui.Text(left, "mission-head", "Main mission");
            Ui.Text(left, "mission-main", m.main);
            Ui.Text(left, "mission-how", gm.targetDown ? m.dead : gm.TargetHere ? m.here : m.away);

            var right = Ui.Box(page, "mission-right");
            var cur = Ui.Box(right, "mission-current");
            Ui.Text(cur, "mission-head", "Current mission");
            Ui.Text(cur, "mission-now", m.steps[now].name);
            Ui.Text(cur, "mission-how", m.steps[now].how);

            var cols = Ui.Box(right, "mission-cols");
            var opt = Ui.Box(cols, "mission-col");
            Ui.Text(opt, "mission-head", "Optional");
            foreach (var x in extras) if (x.state != Missions.State.Done) Job(opt, x.name, x.state == Missions.State.Failed ? x.note : x.how, x.state);

            var done = Ui.Box(cols, "mission-col");
            Ui.Text(done, "mission-head", "Completed");
            for (int i = 0; i < now; i++)
                if (m.steps[i].floor < gm.Level || m.steps[i].done == null || m.steps[i].done(gm)) Job(done, m.steps[i].name, null, Missions.State.Done);
            foreach (var x in extras) if (x.state == Missions.State.Done) Job(done, x.name, "Optional", x.state);
            if (done.childCount == 1) Ui.Text(done, "mission-how", "Nothing yet");

            Ui.Text(page, "mission-foot", "Step " + (now + 1) + " of " + m.steps.Length + "     Tab: back to the game");
        }

        static void Job(VisualElement p, string name, string note, Missions.State s)
        {
            var r = Ui.Box(p, "job");
            r.EnableInClassList("job-done", s == Missions.State.Done);
            r.EnableInClassList("job-failed", s == Missions.State.Failed);
            Ui.Box(r, "job-box");
            var t = Ui.Box(r, "job-text");
            Ui.Text(t, "job-name", name);
            if (note != null) Ui.Text(t, "job-note", (s == Missions.State.Failed ? "Failed: " : "") + note);
        }

        static readonly string[,] Help =
        {
            { "W A S D", "Move. Hold Shift to run. The ring on the map shows how far you are heard" },
            { "Space", "Jump. Landing makes a noise" },
            { "C", "Crouch: quiet, harder to see, fits through yellow vents" },
            { "Mouse", "Look. Centre a device to target it" },
            { "1 2 3", "Run an exploit on the target. It costs chips, which refill slowly. Running stops the upload, and a guard who sees you knows it was you" },
            { "Q", "Network vision: see devices and tagged enemies through walls, and your current goal" },
            { "E", "Use terminals and lifts, pick up a can. Leave a hijacked camera" },
            { "Click", "Throw what you are holding at the crosshair. Guards go and look where it lands" },
            { "Tab", "Mission: your target, what to do now, what is optional and what is done" },
            { "Esc", "Pause" },
            { "F1", "Debug menu: change the game's values while you play" },
        };

        void HelpRows(VisualElement p)
        {
            for (int i = 0; i < Help.GetLength(0); i++)
            {
                var r = Ui.Box(p, "help-row");
                Ui.Text(r, "key wide", Help[i, 0]); Ui.Text(r, "help-text", Help[i, 1]);
            }
        }

        void ShowHelp()
        {
            var p = Page("help-page");
            Ui.Text(p, "h1", "How to play");
            HelpRows(p);
            Ui.Text(p, "note", "Guards fill a warning arc before they are sure of you. Break line of sight while it is still amber. An alarm locks every lift and terminal until they lose you, and each new alarm makes the floor harder. Hijack a camera to hack things from the other side of the building. Cut the lights to walk past people.");
            Ui.Button(p, "Back", ShowTitle, true);
        }

        void ShowPause()
        {
            var p = Page("help-page");
            Ui.Text(p, "h1", "Paused");
            Ui.Text(p, "note", GameManager.I.Step.name + (GameManager.I.clearance > 0 ? ". You have clearance " + GameManager.I.clearance : "") + ". Difficulty: " + GameManager.I.Difficulty.label + ".");
            HelpRows(p);
            Ui.Slide(p, "Mouse sensitivity", 0.03f, 0.35f, GameInput.Sensitivity, v => GameInput.Sensitivity = v);
            Ui.Slide(p, "Volume", 0, 1, AudioListener.volume, v => AudioListener.volume = v);
            var row = Ui.Add(p, new VisualElement(), "btn-row");
            Ui.Button(row, "Resume", () => GameManager.I.SetPaused(false), true);
            Ui.Button(row, "Restart floor", () => GameManager.I.Retry());
            Ui.Button(row, "Title screen", () => GameManager.I.ToTitle());
            Ui.Button(row, "Debug menu", () => DebugMenu.I.Show(true));
        }

        void ShowDead()
        {
            var p = Page("end-page dead");
            Ui.Text(p, "h1 big", "Signal lost");
            Ui.Text(p, "pitch", "They found you on floor " + (GameManager.I.Level + 1) + ". You keep the clearance you stole before this floor.");
            Ui.Button(p, "Try this floor again", () => GameManager.I.Retry(), true);
            Ui.Button(p, "Return to title", () => GameManager.I.ToTitle());
        }

        void ShowWin()
        {
            var gm = GameManager.I;
            var p = Page("end-page");
            string rank = gm.Rank(out string line);
            Ui.Text(p, "h1 big", rank);
            Ui.Text(p, "pitch", line);
            var s = Ui.Box(p, "stats");
            void Stat(string k, string v) { var b = Ui.Box(s, "stat"); Ui.Text(b, "stat-v", v); Ui.Text(b, "stat-k", k); }
            Stat("Cause of death", gm.method);
            Stat("Time inside", Mathf.FloorToInt(gm.missionTime / 60) + ":" + Mathf.FloorToInt(gm.missionTime % 60).ToString("00"));
            Stat("Times seen", gm.timesSeen.ToString());
            Stat("Difficulty", gm.Difficulty.label);
            var extra = Ui.Box(p, "win-extras");
            foreach (var x in Missions.Optional(gm)) Job(extra, x.name, x.state == Missions.State.Done ? null : x.note, x.state);
            Ui.Button(p, "Play again", () => GameManager.I.PlayAgain(), true);
            Ui.Button(p, "Return to title", () => GameManager.I.ToTitle());
            Ui.Button(p, "Quit", Quit);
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
