using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Words at the top of the screen: the goal, Mordane's card, the alarm, and short messages that fade.
    [RequireComponent(typeof(Hud))]
    public class HudStatus : MonoBehaviour
    {
        Hud hud;
        VisualElement goalBox, card, face;
        Label goal, advice, hint, activity, state, banner, title;
        float goalT, bannerT, titleT;
        bool vision, withMordane;
        int watchers, seconds;
        Alarm.Level level;

        void Awake()
        {
            hud = GetComponent<Hud>();
            goalBox = Ui.Box(hud.Play, "objective");
            card = Ui.Box(goalBox, "ceo");
            face = Ui.Box(card, "ceo-face");
            var who = Ui.Box(card, "ceo-text");
            Ui.Text(who, "ceo-name", "Silas Mordane");
            activity = Ui.Text(who, "ceo-line");
            goal = Ui.Text(goalBox, "objective-main");
            advice = Ui.Text(goalBox, "objective-opt");
            hint = Ui.Text(goalBox, "objective-tab", "Tab: mission");
            state = Ui.Text(hud.Play, "state");
            banner = Ui.Text(hud.Play, "banner");
            title = Ui.Text(hud.Play, "floor-title");
            card.Show(false);
        }

        void OnEnable()
        {
            GameEvents.ObjectiveChanged += OnObjective; GameEvents.Message += OnMessage; GameEvents.FloorEntered += OnFloor;
            GameEvents.AlarmChanged += OnAlarm; GameEvents.WatchersChanged += OnWatchers; GameEvents.TargetActivity += OnActivity;
            GameEvents.ViewChanged += OnView; GameEvents.PhaseChanged += OnPhase;
        }

        void OnDisable()
        {
            GameEvents.ObjectiveChanged -= OnObjective; GameEvents.Message -= OnMessage; GameEvents.FloorEntered -= OnFloor;
            GameEvents.AlarmChanged -= OnAlarm; GameEvents.WatchersChanged -= OnWatchers; GameEvents.TargetActivity -= OnActivity;
            GameEvents.ViewChanged -= OnView; GameEvents.PhaseChanged -= OnPhase;
        }

        void OnObjective(string text, string extra)
        {
            goal.text = text; goalT = 8;
            advice.text = extra ?? ""; advice.Show(extra != null);
            ShowCard();
        }

        void OnPhase(GameManager.Phase p) => ShowCard();

        /// Mordane's card is there for as long as he is on this floor and alive.
        void ShowCard()
        {
            var gm = GameManager.I;
            bool here = gm.floor == 2 && !gm.targetDown && gm.phase is not (GameManager.Phase.Title or GameManager.Phase.Dead or GameManager.Phase.Won);
            if (here == withMordane) return;
            withMordane = here;
            card.Show(here);
            activity.text = gm.ceo.Doing;
            if (here) face.style.backgroundImage = Background.FromRenderTexture(hud.Portrait.Picture);
        }

        void OnActivity(string doing) => activity.text = doing;
        void OnMessage(string t, bool bad) { banner.text = t; banner.EnableInClassList("bad", bad); bannerT = 2.4f; }
        void OnFloor(string t) { title.text = t; titleT = 4; }
        void OnView(bool on, bool hijacked) => vision = on;

        void OnWatchers(int n) { watchers = n; ShowAlarm(); }
        void OnAlarm(Alarm.Level l, int left) { level = l; seconds = left; ShowAlarm(); }

        void ShowAlarm()
        {
            state.text = level switch
            {
                Alarm.Level.Combat => watchers > 0 ? "Compromised" : "Break line of sight",
                Alarm.Level.Caution => "Searching " + seconds,
                _ => watchers > 0 ? "In view" : ""               // nothing to say means nobody knows you are here
            };
            state.style.color = level == Alarm.Level.Combat ? Ui.Red : Ui.Amber;
        }

        /// The goal shows when it changes, then gets out of the way. Network vision (Q) brings it back.
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            goalT = vision ? Mathf.Max(goalT, 1) : goalT - dt;
            goal.style.opacity = advice.style.opacity = hint.style.opacity = Mathf.Clamp01(goalT);
            bannerT -= dt; banner.style.opacity = Mathf.Clamp01(bannerT * 2.5f);
            titleT -= dt; title.style.opacity = Mathf.Clamp01(titleT);
        }
    }
}
