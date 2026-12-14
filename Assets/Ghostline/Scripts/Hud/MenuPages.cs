using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Every page that covers the game: title, briefing, help, pause, missions, and the two endings.
    /// Which one is up follows the phase of the game.
    [RequireComponent(typeof(Hud))]
    public class MenuPages : MonoBehaviour
    {
        enum Screen { None, Other, Briefing, Missions }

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
            // Mordane's camera only runs while his picture is on screen
            bool card = gm.floor == 2 && !gm.targetDown && (gm.Live || gm.phase == GameManager.Phase.Travel);
            bool page = open is Screen.Briefing or Screen.Missions;
            if (page || card) hud.Portrait.Show(page ? TargetFeed.Shot.Body : TargetFeed.Shot.Face);
            else hud.StopPortrait();

            if (open != Screen.Briefing) return;
            if (GameInput.Down(GameInput.Key.Pause)) ShowTitle();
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
            Ui.Text(p, "pitch", "One hacker. One tower. One man who owns forty million off switches. You can't outfight what's inside, so make it fight for you.");
            Ui.Button(p, "Infiltrate", ShowTarget, true);
            Ui.Button(p, "How to play", ShowHelp);
            Ui.Button(p, "Quit", Quit);
        }

        static void Infiltrate() => GameManager.I.Begin(true);

        VisualElement Portrait(VisualElement p, string cls)
        {
            var e = Ui.Box(p, cls);
            e.style.backgroundImage = Background.FromRenderTexture(hud.Portrait.Picture);
            return e;
        }

        static void Fact(VisualElement p, string k, string v) { var r = Ui.Box(p, "fact"); Ui.Text(r, "fact-k", k); Ui.Text(r, "fact-v", v); }

        /// Who the job is about, before it starts. The player has to be able to pick him out of a crowd.
        void ShowTarget()
        {
            var p = Page("target-page");
            open = Screen.Briefing; openedAt = Time.unscaledTime;
            Portrait(p, "portrait");
            var t = Ui.Add(p, new VisualElement(), "target-side");
            Ui.Text(t, "target-tag", "Your target");
            Ui.Text(t, "h1 target-name", "Silas Mordane");
            Ui.Text(t, "pitch", "He runs this tower. Forty million people carry his kill switch in their heads, and tomorrow he sells it.");
            Fact(t, "Looks like", "White suit, silver hair, one black and gold arm. No gun");
            Fact(t, "Where", "The penthouse, floor 3. He walks from desk to monument to immersion chair to bar, all night");
            Fact(t, "Guarded by", "One very big enforcer who follows him everywhere");
            Fact(t, "Careful", "You have no gun and a few hits kill you. Running is loud. An alarm locks every lift and terminal until they lose you");
            var row = Ui.Add(t, new VisualElement(), "btn-row");
            Ui.Button(row, "Start the job", Infiltrate, true);
            Ui.Button(row, "Back", ShowTitle);
            Ui.Text(t, "small", "Space: start     In the tower, Tab shows your mission");
        }

        /// Tab: the main mission, what to do now, what is optional and what is done.
        void ShowMissions()
        {
            var gm = GameManager.I;
            int now = Mathf.Min(Missions.Current(gm), Missions.Steps.Length - 1);
            var extras = Missions.Optional(gm);
            var page = Page("mission-page");
            open = Screen.Missions;

            var left = Ui.Box(page, "mission-left");
            Portrait(left, "mission-portrait");
            Ui.Text(left, "mission-head", "Main mission");
            Ui.Text(left, "mission-main", Missions.Main);
            Ui.Text(left, "mission-how", gm.targetDown ? "He is dead. Get out." : "White suit, silver hair, one black and gold arm. " + (gm.floor == 2 ? "He is on this floor." : "He is in the penthouse, floor 3."));

            var right = Ui.Box(page, "mission-right");
            var cur = Ui.Box(right, "mission-current");
            Ui.Text(cur, "mission-head", "Current mission");
            Ui.Text(cur, "mission-now", Missions.Steps[now].name);
            Ui.Text(cur, "mission-how", Missions.Steps[now].how);

            var cols = Ui.Box(right, "mission-cols");
            var opt = Ui.Box(cols, "mission-col");
            Ui.Text(opt, "mission-head", "Optional");
            foreach (var x in extras) if (x.state != Missions.State.Done) Job(opt, x.name, x.state == Missions.State.Failed ? x.note : x.how, x.state);

            var done = Ui.Box(cols, "mission-col");
            Ui.Text(done, "mission-head", "Completed");
            for (int i = 0; i < now; i++) Job(done, Missions.Steps[i].name, null, Missions.State.Done);
            foreach (var x in extras) if (x.state == Missions.State.Done) Job(done, x.name, "Optional", x.state);
            if (done.childCount == 1) Ui.Text(done, "mission-how", "Nothing yet");

            Ui.Text(page, "mission-foot", "Step " + (now + 1) + " of " + Missions.Steps.Length + "     Tab: back to the game");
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
            { "1 2 3", "Run an exploit on the target. It costs the chips shown, and they refill slowly" },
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
            Ui.Text(p, "note", GameManager.I.Objective + (GameManager.I.clearance > 0 ? ". You have clearance " + GameManager.I.clearance + "." : "."));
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
            Ui.Text(p, "pitch", "They found you on floor " + (GameManager.I.floor + 1) + ". You keep the clearance you stole before this floor.");
            Ui.Button(p, "Try this floor again", () => GameManager.I.Retry(), true);
            Ui.Button(p, "Title screen", () => GameManager.I.ToTitle());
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
            var extra = Ui.Box(p, "win-extras");
            foreach (var x in Missions.Optional(gm)) Job(extra, x.name, x.state == Missions.State.Done ? null : x.note, x.state);
            Ui.Button(p, "Play again", () => GameManager.I.ToTitle(), true);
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
