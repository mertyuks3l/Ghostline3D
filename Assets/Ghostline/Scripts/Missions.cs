using System;
using System.Collections.Generic;

namespace Ghostline
{
    /// One job: who, where, and the steps from the way in to the way out.
    public class Mission
    {
        /// What the marker points at during a step.
        public enum Goal { Terminal, Lift, Target, Exit }

        public struct Step
        {
            public int floor;                        // counted inside the mission, 0 = where the job starts
            public string name, how;
            public Goal goal;
            public Terminal.Effect terminal;         // which one, when the goal is a terminal
            public Func<GameManager, bool> done;     // null for a lift: leaving the floor is what completes it
        }

        public int firstFloor, floors;               // which of GameManager.floors belong to this job
        public string title, place, target, shortName;
        public string pitch, looks, where, guardedBy, careful;       // the briefing
        public string main, here, away, dead;                        // the mission screen
        public string advice, adviceReady;                           // before and after the interlocks are broken
        public string interlocks, accident;                          // how to do the optional steps
        public string voice = "";                                    // put in front of the names of Wren's lines
        public string[][] brief;                                     // what Wren says on arriving at each floor
        public bool concert;                                         // loud music comes and goes, see Concert
        public Step[] steps;
    }

    /// Every job in the game, and how the current one is going. The objective line and the mission screen (Tab) both read this.
    public static class Missions
    {
        public enum State { Open, Done, Failed }
        public struct Extra { public string name, how, note; public State state; }

        public static readonly Mission[] All =
        {
            new Mission
            {
                firstFloor = 0, floors = 3, title = "Kill switch", place = "Mordane Tower", target = "Silas Mordane", shortName = "Mordane",
                pitch = "He runs this tower. Forty million people carry his kill switch in their heads, and tomorrow he sells it.",
                looks = "White suit, silver hair, one black and gold arm. No gun",
                where = "The penthouse, floor 3. He walks from desk to monument to immersion chair to bar, all night",
                guardedBy = "One very big enforcer who follows him everywhere",
                careful = "You have no gun and a few hits kill you. Running is loud. An alarm locks every lift and terminal until they lose you",
                main = "Kill Silas Mordane and get out alive",
                here = "White suit, silver hair, one black and gold arm. He is on this floor.",
                away = "White suit, silver hair, one black and gold arm. He is in the penthouse, floor 3.",
                dead = "He is dead. Get out.",
                advice = "Optional: break the safety interlocks to stage an accident",
                adviceReady = "Chair: overvolt it while he sits. Monument: drop it while he stands under it",
                interlocks = "Floor 3, in the security post. Needed for an accident.",
                accident = "Overvolt his chair while he sits in it, or drop the monument while he stands under it.",
                brief = new[] { new[] { "intro_1", "intro_2", "intro_3" }, new[] { "floor2_1", "floor2_2" }, new[] { "floor3_1", "floor3_2" } },
                steps = new[]
                {
                    new Mission.Step { floor = 0, name = "Breach the security mainframe", how = "Floor 1, in Security. The door is locked, so hack it from the corridor. It gives you clearance 1.", goal = Mission.Goal.Terminal, terminal = Terminal.Effect.Clearance1, done = gm => gm.clearance >= 1 },
                    new Mission.Step { floor = 0, name = "Take the staff lift", how = "Floor 1, in the lift lobby. Clearance 1 opens it. Lifts stay shut while an alarm is on.", goal = Mission.Goal.Lift },
                    new Mission.Step { floor = 1, name = "Shut down the laser grid", how = "Floor 2, in Monitoring. The server core is behind those lasers.", goal = Mission.Goal.Terminal, terminal = Terminal.Effect.Lasers, done = gm => gm.lasersOff },
                    new Mission.Step { floor = 1, name = "Steal executive clearance", how = "Floor 2, in the server core. It gives you clearance 2.", goal = Mission.Goal.Terminal, terminal = Terminal.Effect.Clearance2, done = gm => gm.clearance >= 2 },
                    new Mission.Step { floor = 1, name = "Take Mordane's private lift", how = "Floor 2, in the south-east corner. Clearance 2 opens it.", goal = Mission.Goal.Lift },
                    new Mission.Step { floor = 2, name = "Kill Silas Mordane", how = "Floor 3. Walk up behind him and upload the kill signal, or stage an accident with his chair or his monument.", goal = Mission.Goal.Target, done = gm => gm.targetDown },
                    new Mission.Step { floor = 2, name = "Get to the extraction craft", how = "Floor 3, on the terrace. They won't open up while an alarm is on.", goal = Mission.Goal.Exit, done = gm => gm.phase == GameManager.Phase.Won },
                }
            },
            new Mission
            {
                firstFloor = 3, floors = 2, title = "Encore", place = "Halo Arena", target = "Mirelle", shortName = "Mirelle", voice = "encore_", concert = true,
                pitch = "The biggest pop star in the city. She bought the kill switch from Mordane, and tonight she hides it in her last song, live to everyone with his implants.",
                looks = "Long blue hair, white and pink stage suit, both arms chrome. No gun",
                where = "The arena, floor 2. She goes from the stage to her hologram machine to her suite, all through the show",
                guardedBy = "One very big bodyguard who follows her everywhere",
                careful = "While the music is loud, nobody hears you run. When it goes quiet, walk. They can always see you",
                main = "Kill Mirelle before her last song and get out alive",
                here = "Long blue hair, white and pink stage suit, chrome arms. She is on this floor.",
                away = "Long blue hair, white and pink stage suit, chrome arms. She is in the arena, floor 2.",
                dead = "She is dead. Get out.",
                advice = "Optional: the control booth can turn the lights or her hologram into an accident",
                adviceReady = "Lights: drop them while she sings. Hologram: overload it while she stands in it",
                interlocks = "Floor 2, in the control booth. Needed for an accident.",
                accident = "Drop the lighting rig while she sings under it, or overload the hologram machine while she stands in it.",
                brief = new[] { new[] { "intro_1", "intro_2", "intro_3" }, new[] { "floor2_1", "floor2_2" } },
                steps = new[]
                {
                    new Mission.Step { floor = 0, name = "Steal a crew pass", how = "Backstage, in the security office. The door is locked, so hack it from the corridor. It gives you clearance 1.", goal = Mission.Goal.Terminal, terminal = Terminal.Effect.Clearance1, done = gm => gm.clearance >= 1 },
                    new Mission.Step { floor = 0, name = "Take the stage lift", how = "Backstage, next to the security office. Clearance 1 opens it. Lifts stay shut while an alarm is on.", goal = Mission.Goal.Lift },
                    new Mission.Step { floor = 1, name = "Take over the control booth", how = "The arena, behind the crowd. It opens the stage doors and lets you stage an accident.", goal = Mission.Goal.Terminal, terminal = Terminal.Effect.Booth, done = gm => gm.interlocksOff },
                    new Mission.Step { floor = 1, name = "Kill Mirelle", how = "The arena. Walk up behind her and upload the kill signal, or stage an accident with the lights or her hologram machine.", goal = Mission.Goal.Target, done = gm => gm.targetDown },
                    new Mission.Step { floor = 1, name = "Get to the extraction craft", how = "The arena, on the roof behind the stage. They won't open up while an alarm is on.", goal = Mission.Goal.Exit, done = gm => gm.phase == GameManager.Phase.Won },
                }
            },
        };

        /// The step the player is on: the one after the last thing done on this floor. Everything before it is done.
        public static int Current(GameManager gm)
        {
            var steps = gm.Job.steps;
            if (gm.phase == GameManager.Phase.Won) return steps.Length;
            int now = -1;
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i].floor != gm.Level) continue;
                if (now < 0 || steps[i - 1].done != null && steps[i - 1].done(gm)) now = i;
            }
            return UnityEngine.Mathf.Max(now, 0);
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
                    name = "Break the safety interlocks", how = gm.Job.interlocks,
                    state = gm.interlocksOff ? State.Done : gm.targetDown ? State.Failed : State.Open,
                    note = gm.interlocksOff ? "Broken" : gm.targetDown ? "Too late" : "Not yet"
                },
                new Extra
                {
                    name = "Make it look like an accident", how = gm.Job.accident,
                    state = accident ? State.Done : gm.targetDown ? State.Failed : State.Open,
                    note = gm.targetDown ? gm.method : "Not yet"
                },
            };
        }

        static string Times(int n) => n == 1 ? "once" : n == 2 ? "twice" : n + " times";
    }
}
