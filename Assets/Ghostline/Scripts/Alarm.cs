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
        public int timesRaised;
        public float combatHold = 5f, cautionHold = 15f, reach = 20;

        float combatT, cautionT;

        public float SearchLeft => cautionT;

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
            Hud.I?.Banner("DETECTED", true);
            foreach (var e in FindObjectsByType<Enemy>(FindObjectsSortMode.None)) e.OnAlarm(pos);
        }

        /// Something is wrong, but nobody sees the player.
        public void Caution(Vector3 pos)
        {
            if (level == Level.Combat) return;
            lastKnown = pos;
            cautionT = cautionHold;
            level = Level.Caution;
        }

        public void Stand_Down() { level = Level.Calm; combatT = cautionT = 0; }

        void Update()
        {
            if (level == Level.Combat && (combatT -= Time.deltaTime) <= 0)
            {
                level = Level.Caution;
                cautionT = cautionHold;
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
