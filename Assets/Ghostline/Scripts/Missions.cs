using System.Collections.Generic;

namespace Ghostline
{
    /// What there is to do, and how it is going. The objective line and the mission screen (Tab) both read this.
    public static class Missions
    {
        public enum State { Open, Done, Failed }

        public struct Step { public string name, how; }
        public struct Extra { public string name, how, note; public State state; }

        public const string Main = "Kill Silas Mordane and get out alive";

        /// The job from start to finish, in order.
        public static readonly Step[] Steps =
        {
            new Step { name = "Breach the security mainframe", how = "Floor 1, in Security. The door is locked, so hack it from the corridor. It gives you clearance 1." },
            new Step { name = "Take the staff lift", how = "Floor 1, in the lift lobby. Clearance 1 opens it. Lifts stay shut while an alarm is on." },
            new Step { name = "Shut down the laser grid", how = "Floor 2, in Monitoring. The server core is behind those lasers." },
            new Step { name = "Steal executive clearance", how = "Floor 2, in the server core. It gives you clearance 2." },
            new Step { name = "Take Mordane's private lift", how = "Floor 2, in the south-east corner. Clearance 2 opens it." },
            new Step { name = "Kill Silas Mordane", how = "Floor 3. Walk up behind him and upload the kill signal, or stage an accident with his chair or his monument." },
            new Step { name = "Get to the extraction craft", how = "Floor 3, on the terrace. They won't open up while an alarm is on." },
        };

        /// The step the player is on. Everything before it is done.
        public static int Current(GameManager gm)
        {
            if (gm.phase == GameManager.Phase.Won) return Steps.Length;
            if (gm.floor == 0) return gm.clearance < 1 ? 0 : 1;
            if (gm.floor == 1) return gm.clearance >= 2 ? 4 : gm.lasersOff ? 3 : 2;
            return gm.targetDown ? 6 : 5;
        }

        /// Nothing here is needed to win.
        public static List<Extra> Optional(GameManager gm)
        {
            bool won = gm.phase == GameManager.Phase.Won, accident = gm.targetDown && gm.method != GameManager.Spike;
            return new List<Extra>
            {
                new Extra
                {
                    name = "Never be seen", how = "Finish without setting off an alarm.",
                    state = gm.timesSeen > 0 ? State.Failed : won ? State.Done : State.Open,
                    note = gm.timesSeen > 0 ? "Seen " + Times(gm.timesSeen) : "So far, so good"
                },
                new Extra
                {
                    name = "Never be hurt", how = "Finish without taking a single hit.",
                    state = gm.timesHurt > 0 ? State.Failed : won ? State.Done : State.Open,
                    note = gm.timesHurt > 0 ? "Hit " + Times(gm.timesHurt) : "So far, so good"
                },
                new Extra
                {
                    name = "Break the safety interlocks", how = "Floor 3, in the security post. Needed for an accident.",
                    state = gm.interlocksOff ? State.Done : gm.targetDown ? State.Failed : State.Open,
                    note = gm.interlocksOff ? "Broken" : gm.targetDown ? "Too late" : "Not yet"
                },
                new Extra
                {
                    name = "Make it look like an accident", how = "Overvolt his chair while he sits in it, or drop the monument while he stands under it.",
                    state = accident ? State.Done : gm.targetDown ? State.Failed : State.Open,
                    note = gm.targetDown ? gm.method : "Not yet"
                },
            };
        }

        static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : n + " times";
    }
}
