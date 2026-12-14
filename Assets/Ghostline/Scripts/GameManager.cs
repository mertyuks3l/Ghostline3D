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
        public Ceo ceo;
        public FloorMap[] floors;
        public Transform[] spawns;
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
        static bool resume;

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
                SetFloor(save.floor);
                Begin(false);
            }
            else
            {
                SetFloor(0);
                phase = Phase.Title;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        public void Begin(bool fresh)
        {
            phase = Phase.Playing;
            Sync();
            if (fresh) { missionTime = 0; timesSeen = timesHurt = 0; clearance = 0; }
            MakeSave();
            GameEvents.RaiseFade(0);
            if (floor == 0)
            {
                Wren.Say("intro_1", "intro_2", "intro_3");
            }
            else Brief();
        }

        void Brief()
        {
            if (floor == 1)
            {
                Wren.Say("floor2_1", "floor2_2");
            }
            else if (floor == 2)
            {
                Wren.Say("floor3_1", "floor3_2");
            }
        }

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
                    Wren.Say("clear1");
                    break;
                case Terminal.Effect.Lasers:
                    lasersOff = true;
                    GameEvents.Say("LASER GRID DOWN", false);
                    Wren.Say("lasers");
                    break;
                case Terminal.Effect.Clearance2:
                    clearance = Mathf.Max(clearance, 2);
                    GameEvents.Say("CLEARANCE 2", false);
                    Wren.Say("clear2");
                    break;
                case Terminal.Effect.Interlocks:
                    interlocksOff = true;
                    GameEvents.Say("INTERLOCKS BROKEN", false);
                    Wren.Say("interlocks");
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
            Wren.Say("down");
            StartCoroutine(BodyFound());
        }

        IEnumerator BodyFound()
        {
            yield return new WaitForSeconds(14);
            if (!Live || Alarm.I.level == Alarm.Level.Combat) yield break;
            Alarm.I.Caution(ceo.transform.position);
            GameEvents.Say("BODY FOUND", true);
            Enemy near = null;
            foreach (var e in Enemy.Active)
                if (e.kind == Enemy.Kind.Guard && e.state != Enemy.State.Disabled && (!near || Vector3.Distance(e.transform.position, ceo.transform.position) < Vector3.Distance(near.transform.position, ceo.transform.position))) near = e;
            if (near) near.Bark("body", 0, true);
            foreach (var e in Enemy.Active) e.Hear(ceo.transform.position, 60, true);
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

        /// A terminal takes over the screen; the world keeps moving.
        public void OpenTerminal(Terminal t) { phase = Phase.Breach; GameEvents.RaiseTerminal(t); }
        public void LeaveTerminal() { if (phase == Phase.Breach) phase = Phase.Playing; }

        // -------------------------------------------------------------- objective

        int Step => Mathf.Min(Missions.Current(this), Missions.Steps.Length - 1);
        public string Objective => Missions.Steps[Step].name;
        string Advice => Step != 5 ? null : interlocksOff ? "Chair: overvolt it while he sits. Monument: drop it while he stands under it" : "Optional: break the safety interlocks to stage an accident";

        /// Where the current objective is, for the marker and the minimap.
        public Vector3? ObjectivePoint => Step switch
        {
            0 => Terminal.Find(Terminal.Effect.Clearance1),
            2 => Terminal.Find(Terminal.Effect.Lasers),
            3 => Terminal.Find(Terminal.Effect.Clearance2),
            5 => ceo.Head,
            6 => Extraction.Find(),
            _ => Elevator.Find()
        };

        string toldGoal, toldAdvice;
        void CheckObjective()
        {
            string goal = Objective, advice = Advice;
            if (goal == toldGoal && advice == toldAdvice) return;
            toldGoal = goal; toldAdvice = advice;
            GameEvents.RaiseObjective(goal, advice);
        }
    }
}
