using UnityEngine;

namespace Ghostline
{
    /// Building-wide alert state shared by every guard, robot, drone and camera.
    public class Alarm : MonoBehaviour
    {
        public enum Level { Calm, Caution, Combat }
        public static Alarm I;

        public AlarmRules data;
        AlarmRules own;
        /// A private copy, so the debug menu can change numbers without changing the asset.
        public AlarmRules Rules => own ? own : own = Instantiate(data);

        public Level level { get; private set; }
        public Vector3 lastKnown;
        public int timesRaised;            // on this floor

        float combatT, cautionT;

        /// While they are hunting the player, lifts, terminals, the way out and the target's implants all stop answering.
        public bool Lockdown => level == Level.Combat;
        /// Alarms before this one on this floor. The building stays on edge, so a second mistake costs more than the first.
        int Again => Mathf.Clamp(timesRaised - 1, 0, 3);
        public float SearchTime => (Rules.cautionHold + Rules.extraSearch * Again) * GameManager.I.Difficulty.search;
        public float Reach => Rules.reach + Rules.extraReach * Again;
        /// How fast everyone notices the player: the difficulty, and every alarm on this floor makes it worse.
        public float Wary => GameManager.I.Difficulty.notice * (1 + Rules.extraNotice * Mathf.Min(timesRaised, 4));

        void Awake() => I = this;

        /// Someone has eyes on the player right now.
        public void Sighted(Vector3 pos)
        {
            lastKnown = pos;
            combatT = Rules.combatHold;
            if (level == Level.Combat) return;
            level = Level.Combat;
            timesRaised++;
            Sfx.Play("alarm", 0.7f);
            GameEvents.Say(timesRaised > 1 ? "DETECTED AGAIN" : "DETECTED", true);
            GameEvents.RaiseAlarm(pos);
        }

        /// Something is wrong, but nobody sees the player.
        public void Caution(Vector3 pos)
        {
            if (level == Level.Combat) return;
            lastKnown = pos;
            cautionT = SearchTime;
            level = Level.Caution;
        }

        public void Stand_Down() { level = Level.Calm; combatT = cautionT = 0; timesRaised = 0; }

        Level told;
        int toldLeft = -1;
        /// Tell the HUD when the level or the number of seconds changes, and stay quiet otherwise.
        void Report()
        {
            int left = level == Level.Caution ? Mathf.CeilToInt(cautionT) : 0;
            if (level == told && left == toldLeft) return;
            told = level; toldLeft = left;
            GameEvents.RaiseAlarmLevel(level, left);
        }

        void Update()
        {
            if (level == Level.Combat && (combatT -= Time.deltaTime) <= 0)
            {
                level = Level.Caution;
                cautionT = SearchTime;
                GameEvents.Say("THEY LOST YOU", false);
            }
            else if (level == Level.Caution && (cautionT -= Time.deltaTime) <= 0)
            {
                level = Level.Calm;
                GameEvents.Say("ALL CLEAR", false);
            }
            Report();
        }
    }
}
