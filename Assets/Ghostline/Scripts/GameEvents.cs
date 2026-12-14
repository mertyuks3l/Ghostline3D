using System;
using UnityEngine;

namespace Ghostline
{
    /// News the game sends out. The systems raise these and never know who listens: the HUD, the menus and the
    /// guards subscribe when they switch on and unsubscribe when they switch off.
    public static class GameEvents
    {
        // game flow
        public static event Action<GameManager.Phase> PhaseChanged;
        public static event Action<string> FloorEntered;
        public static event Action<float> ScreenFade;                      // 1 = to black, 0 = back
        public static event Action<string, bool> Message;                  // text, bad news?
        public static event Action<string, string> ObjectiveChanged;       // goal, extra advice or null
        public static event Action<Terminal> TerminalOpened;
        public static event Action<string> TargetActivity;                 // what the target is doing

        // the player
        public static event Action<float> HealthChanged;                   // 0..1
        public static event Action PlayerHurt;
        public static event Action<string, bool> PromptChanged;            // text or null, can it be used?
        public static event Action<string> HeldChanged;                    // what is in the player's hand, or null

        // hacking
        public static event Action<int, int> RamChanged;                   // chips left, chips in total
        public static event Action<Hackable> AimChanged;                   // device under the crosshair, or null
        public static event Action<string> HackDenied;                     // reason, or null when it clears
        public static event Action<bool, bool> ViewChanged;                // network vision, hijacked camera

        // the building
        public static event Action<Vector3> AlarmRaised;                   // where the player was seen
        public static event Action<Alarm.Level, int> AlarmChanged;         // level, seconds of searching left
        public static event Action<int> WatchersChanged;                   // how many enemies see the player right now

        public static void RaisePhase(GameManager.Phase p) => PhaseChanged?.Invoke(p);
        public static void RaiseFloor(string title) => FloorEntered?.Invoke(title);
        public static void RaiseFade(float to) => ScreenFade?.Invoke(to);
        public static void Say(string text, bool bad) => Message?.Invoke(text, bad);
        public static void RaiseObjective(string goal, string extra) => ObjectiveChanged?.Invoke(goal, extra);
        public static void RaiseTerminal(Terminal t) => TerminalOpened?.Invoke(t);
        public static void RaiseActivity(string doing) => TargetActivity?.Invoke(doing);
        public static void RaiseHealth(float part) => HealthChanged?.Invoke(part);
        public static void RaiseHurt() => PlayerHurt?.Invoke();
        public static void RaisePrompt(string text, bool ok) => PromptChanged?.Invoke(text, ok);
        public static void RaiseHeld(string item) => HeldChanged?.Invoke(item);
        public static void RaiseRam(int left, int total) => RamChanged?.Invoke(left, total);
        public static void RaiseAim(Hackable h) => AimChanged?.Invoke(h);
        public static void RaiseDenied(string why) => HackDenied?.Invoke(why);
        public static void RaiseView(bool vision, bool hijacked) => ViewChanged?.Invoke(vision, hijacked);
        public static void RaiseAlarm(Vector3 at) => AlarmRaised?.Invoke(at);
        public static void RaiseAlarmLevel(Alarm.Level l, int seconds) => AlarmChanged?.Invoke(l, seconds);
        public static void RaiseWatchers(int n) => WatchersChanged?.Invoke(n);
    }
}
