using UnityEngine;

namespace Ghostline
{
    /// Building-wide alert state shared by every guard, robot, drone and camera.
    public class Alarm : MonoBehaviour
    {
        public enum Level { Calm, Caution, Combat }
        public static Alarm I;

        public Level level;
        public Vector3 lastKnown;
        public int timesRaised;            // on this floor
        public float combatHold = 6f, cautionHold = 15f, reach = 22;
        [Header("Every further alarm on the same floor")]
        public float extraSearch = 8, extraReach = 10, extraNotice = 0.15f;

        float combatT, cautionT;

        public float SearchLeft => cautionT;
        /// While they are hunting the player, lifts, terminals, the way out and Mordane's implants all stop answering.
        public bool Lockdown => level == Level.Combat;
        /// Alarms before this one on this floor. The building stays on edge, so a second mistake costs more than the first.
        int Again => Mathf.Clamp(timesRaised - 1, 0, 3);
        public float SearchTime => cautionHold + extraSearch * Again;
        public float Reach => reach + extraReach * Again;
        /// How much faster everyone notices the player after alarms on this floor.
        public float Wary => 1 + extraNotice * Mathf.Min(timesRaised, 4);

        void Awake() => I = this;

        /// Someone has eyes on the player right now.
        public void Sighted(Vector3 pos)
        {
            lastKnown = pos;
            combatT = combatHold;
            if (level == Level.Combat) return;
            level = Level.Combat;
            timesRaised++;
            Sfx.Play("alarm", 0.7f);
            Hud.I?.Banner(timesRaised > 1 ? "DETECTED AGAIN" : "DETECTED", true);
            foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) e.OnAlarm(pos);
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

        void Update()
        {
            if (level == Level.Combat && (combatT -= Time.deltaTime) <= 0)
            {
                level = Level.Caution;
                cautionT = SearchTime;
                Hud.I?.Banner("THEY LOST YOU", false);
            }
            else if (level == Level.Caution && (cautionT -= Time.deltaTime) <= 0)
            {
                level = Level.Calm;
                Hud.I?.Banner("ALL CLEAR", false);
            }
        }
    }
}
