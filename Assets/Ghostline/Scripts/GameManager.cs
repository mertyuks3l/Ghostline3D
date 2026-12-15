using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Ghostline
{
    /// Mission flow: phases, floors, clearance, checkpoints and the ending.
    [DefaultExecutionOrder(-50)]     // must settle title-or-resume before the HUD draws its first menu
    public class GameManager : MonoBehaviour
    {
        public enum Phase { Title, Playing, Breach, Travel, Paused, Dead, Won }
        public const string Spike = "Neural spike";
        public static GameManager I;

        public Player player;
        public PlayerCamera cam;
        public Target[] targets;              // one per mission, in the order of Missions.All
        public FloorMap[] floors;             // every floor of every mission
        public Transform[] spawns;
        public GameObject[] skylines;         // one per mission: the building as seen from its own windows and roof
        public Difficulty[] difficulties;
        public Transform titleView;

        Phase now = Phase.Title;
        /// Every change of phase is announced: the menus, the HUD and the terminals all follow it.
        public Phase phase { get => now; private set { now = value; changedAt = Time.unscaledTime; GameEvents.RaisePhase(value); } }
        float changedAt;
        /// Seconds since the last change of phase. The key that closed a page must not also make the player jump.
        public float PhaseAge => Time.unscaledTime - changedAt;
        public int floor, clearance;
        public bool lasersOff, interlocksOff, targetDown;
        public string method = "";
        public float missionTime;
        public int timesSeen, timesHurt;
        public float speed = 1;

        struct Save { public int floor, clearance, seen, hurt; public float time; }
        static Save save;
        static bool resume, replay;

        // Chosen on the title screen. Static, so trying a floor again keeps them.
        static int job;
        internal static int hardness = -1;
        const string HardnessKey = "difficulty";

        /// The mission being played, and how far into it the player is: 0 on its first floor.
        public Mission Job => Missions.All[job];
        public int JobIndex => job;
        public int Level => floor - Job.firstFloor;
        public Target Target => targets[job];
        /// Alive, and on this very floor.
        public bool TargetHere => Level == Job.floors - 1 && !targetDown;

        public Difficulty Difficulty => difficulties[HardnessIndex];
        public int HardnessIndex
        {
            get { if (hardness < 0) hardness = Mathf.Clamp(PlayerPrefs.GetInt(HardnessKey, 1), 0, difficulties.Length - 1); return hardness; }
            set { hardness = value; PlayerPrefs.SetInt(HardnessKey, value); }
        }

        public FloorMap Map => floors[floor];
        public bool Playing => phase == Phase.Playing;
        /// The world keeps moving during a breach, which is what makes breaching tense.
        public bool Live => phase == Phase.Playing || phase == Phase.Breach;

        void Awake()
        {
            I = this;
            Time.timeScale = speed;
            Application.targetFrameRate = 120;
            // Guards never body-block the player. Brushing past one still makes him suspicious.
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Enemy);
            Physics.IgnoreLayerCollision(Layers.Player, Layers.Prop);        // a thrown can must not hit the thrower
        }

        void Start()
        {
            if (resume)
            {
                resume = false;
                clearance = save.clearance;
                missionTime = save.time;
                timesSeen = save.seen; timesHurt = save.hurt;
                Choose(job);
                SetFloor(save.floor);
                Begin(false);
            }
            else if (replay)                                    // Play again: the same mission and difficulty, from the start
            {
                replay = false;
                Choose(job);
                Begin(true);
            }
            else
            {
                Choose(0);
                SetFloor(0);
                phase = Phase.Title;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        /// Pick a mission. Nothing starts yet, but the briefing now shows this one.
        public void Choose(int mission)
        {
            job = mission;
            for (int i = 0; i < skylines.Length; i++) skylines[i].SetActive(i == mission);
        }

        public void Begin(bool fresh)
        {
            if (fresh)
            {
                SetFloor(Job.firstFloor);
                missionTime = 0; timesSeen = timesHurt = 0; clearance = 0;
                Wren.NewJob();
            }
            player.Health.Heal();             // full, whatever the difficulty made of that
            phase = Phase.Playing;
            Sync();
            MakeSave();
            GameEvents.RaiseFade(0);
            Brief();
            if (fresh && HardnessIndex != 1) Wren.Say(HardnessIndex == 0 ? "easy_1" : "hard_1");
        }

        void Brief() { foreach (var line in Job.brief[Level]) Tell(line); }

        /// Wren's line about this mission.
        void Tell(string line) => Wren.Say(Job.voice + line);

        void MakeSave() => save = new Save { floor = floor, clearance = clearance, time = missionTime, seen = timesSeen, hurt = timesHurt };

        void Update()
        {
            if (Live) missionTime += Time.deltaTime;
            CheckObjective();
            if (GameInput.Down(GameInput.Key.Pause))
            {
                if (phase == Phase.Playing && HackSystem.I.Hijacked) HackSystem.I.ExitCamera();
                else if (phase == Phase.Playing) SetPaused(true);
                else if (phase == Phase.Paused) SetPaused(false);
            }
            else if (GameInput.Down(GameInput.Key.Missions) && phase is Phase.Playing or Phase.Paused) ShowMissions(!MissionsOpen);
        }

        /// The mission screen. The game waits while it is open.
        public bool MissionsOpen { get; private set; }
        public void ShowMissions(bool on)
        {
            MissionsOpen = on;
            phase = on ? Phase.Paused : Phase.Playing;
            Sync();
            Sfx.Play(on ? "visionOn" : "visionOff", 0.3f);
        }

        public void SetPaused(bool on)
        {
            MissionsOpen = false;
            phase = on ? Phase.Paused : Phase.Playing;
            Sync();
        }

        /// Sets the clock and the cursor to suit the phase and the debug menu. Call after either changes.
        public void Sync()
        {
            Time.timeScale = phase == Phase.Paused || DebugMenu.Holding ? 0 : speed;
            LockCursor(!DebugMenu.Open && phase is Phase.Playing or Phase.Breach or Phase.Travel);
        }

        static void LockCursor(bool on)
        {
            Cursor.lockState = on ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !on;
        }

        void SetFloor(int i)
        {
            floor = i;
            for (int f = 0; f < floors.Length; f++) floors[f].gameObject.SetActive(f == i);
            (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (floors[i].ambient[0], floors[i].ambient[1], floors[i].ambient[2]);
            player.Teleport(spawns[i].position, spawns[i].eulerAngles.y);
            cam.Snap(spawns[i].eulerAngles.y);
            Alarm.I.Stand_Down();
        }

        public void Travel(int to) => StartCoroutine(TravelRoutine(to));

        IEnumerator TravelRoutine(int to)
        {
            phase = Phase.Travel;
            Sfx.Play("lift", 0.8f);
            GameEvents.RaiseFade(1);
            yield return new WaitForSeconds(0.9f);
            SetFloor(to);
            Wren.DropStory();                 // whatever she still had to say about the last floor is old news
            player.Health.Heal();
            GameEvents.RaiseFloor(floors[to].title);
            yield return new WaitForSeconds(0.7f);
            phase = Phase.Playing;
            MakeSave();
            GameEvents.RaiseFade(0);
            Brief();
        }

        public void Grant(Terminal.Effect e)
        {
            switch (e)
            {
                case Terminal.Effect.Clearance1:
                    clearance = Mathf.Max(clearance, 1);
                    GameEvents.Say("CLEARANCE 1", false);
                    Tell("clear1");
                    break;
                case Terminal.Effect.Lasers:
                    lasersOff = true;
                    GameEvents.Say("LASER GRID DOWN", false);
                    Tell("lasers");
                    break;
                case Terminal.Effect.Clearance2:
                    clearance = Mathf.Max(clearance, 2);
                    GameEvents.Say("CLEARANCE 2", false);
                    Tell("clear2");
                    break;
                case Terminal.Effect.Interlocks:
                    interlocksOff = true;
                    GameEvents.Say("INTERLOCKS BROKEN", false);
                    Tell("interlocks");
                    break;
                case Terminal.Effect.Booth:
                    clearance = Mathf.Max(clearance, 2);
                    interlocksOff = true;
                    GameEvents.Say("BOOTH TAKEN OVER", false);
                    Tell("booth");
                    break;
            }
        }

        public void TargetDown(string how)
        {
            if (targetDown) return;
            targetDown = true;
            method = how;
            Sfx.Play("kill", 1f);
            GameEvents.Say("TARGET DOWN", false);
            Wren.DropStory();
            Tell("down");
            StartCoroutine(BodyFound());
        }

        IEnumerator BodyFound()
        {
            yield return new WaitForSeconds(14);
            if (!Live || Alarm.I.level == Alarm.Level.Combat) yield break;
            Alarm.I.Caution(Target.transform.position);
            GameEvents.Say("BODY FOUND", true);
            Enemy near = null;
            foreach (var e in Enemy.Active)
                if (e.kind == Enemy.Kind.Guard && e.state != Enemy.State.Disabled && (!near || Vector3.Distance(e.transform.position, Target.transform.position) < Vector3.Distance(near.transform.position, Target.transform.position))) near = e;
            if (near) near.Bark("body", 0, true);
            foreach (var e in Enemy.Active) e.Hear(Target.transform.position, 60, true);
            Wren.React("body", 0, true);
        }

        public void PlayerDied()
        {
            if (phase == Phase.Dead || phase == Phase.Won) return;
            HackSystem.I.ExitCamera();
            phase = Phase.Dead;
            save.seen = timesSeen; save.hurt = timesHurt;
            Sync();
        }

        public void Win()
        {
            phase = Phase.Won;
            Sync();
            Sfx.Play("win", 1f);
        }

        public string Rank(out string line)
        {
            bool accident = method != Spike;
            if (timesSeen == 0 && accident) { line = "They will call it an accident. Nobody will ever look for you."; return "Ghost"; }
            if (timesSeen == 0) { line = "In and out without a single witness."; return "Silent process"; }
            if (timesSeen <= 2) { line = "They saw a shape. They never got a name."; return "Glitch"; }
            line = "Every screen in the city has your silhouette on it."; return "Loud noise";
        }

        public void Retry() { resume = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void ToTitle() { resume = false; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }
        public void PlayAgain() { resume = false; replay = true; SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex); }

        /// A terminal takes over the screen; the world keeps moving.
        public void OpenTerminal(Terminal t) { phase = Phase.Breach; GameEvents.RaiseTerminal(t); }
        public void LeaveTerminal() { if (phase == Phase.Breach) phase = Phase.Playing; }

        // -------------------------------------------------------------- objective

        public Mission.Step Step => Job.steps[Mathf.Min(Missions.Current(this), Job.steps.Length - 1)];
        string Advice => Step.goal != Mission.Goal.Target ? null : interlocksOff ? Job.adviceReady : Job.advice;

        /// Where the current objective is, for the marker and the minimap.
        public Vector3? ObjectivePoint => Step.goal switch
        {
            Mission.Goal.Terminal => Terminal.Find(Step.terminal),
            Mission.Goal.Target => Target.Head,
            Mission.Goal.Exit => Extraction.Find(),
            _ => Elevator.Find()
        };

        string toldGoal, toldAdvice;
        void CheckObjective()
        {
            string goal = Step.name, advice = Advice;
            if (goal == toldGoal && advice == toldAdvice) return;
            toldGoal = goal; toldAdvice = advice;
            GameEvents.RaiseObjective(goal, advice);
        }
    }
}
