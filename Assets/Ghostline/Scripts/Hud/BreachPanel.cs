using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Runs the terminal minigame: opens with the terminal, feeds it key presses, and reports how it went.
    [RequireComponent(typeof(Hud))]
    public class BreachPanel : MonoBehaviour
    {
        public BreachView View { get; private set; }
        Terminal terminal;

        void Awake()
        {
            View = Ui.Add(GetComponent<Hud>().Front, new BreachView(), "full breach");
            View.Show(false);
        }

        void OnEnable() { GameEvents.TerminalOpened += Open; GameEvents.PhaseChanged += OnPhase; }
        void OnDisable() { GameEvents.TerminalOpened -= Open; GameEvents.PhaseChanged -= OnPhase; }

        void Open(Terminal t) { terminal = t; View.Open(t.label, t.difficulty); View.Show(true); }
        /// Dying, or finishing, ends the breach.
        void OnPhase(GameManager.Phase p) { if (p != GameManager.Phase.Breach) { terminal = null; View.Show(false); } }

        void Update()
        {
            if (!terminal) return;
            var t = terminal;
            // an alarm shuts the terminal in the player's face
            if (GameInput.Down(GameInput.Key.Pause) || Alarm.I.Lockdown) { t.Finish(false); return; }
            // The E press that opened the terminal is still "down" this frame; it must not count as a lock attempt.
            bool hit = View.Armed && (GameInput.Down(GameInput.Key.Confirm) || GameInput.Down(GameInput.Key.Interact));
            var r = View.Step(Time.deltaTime, hit);
            if (r == BreachView.Result.Success) { Sfx.Play("hackDone", 0.8f); t.Finish(true); }
            else if (r == BreachView.Result.Failed) t.Traced();
        }
    }
}
