using UnityEngine;
using UnityEngine.TextCore.Text;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Sets up the one UI Toolkit document, then lets the parts fill it: each part is its own component that
    /// listens to GameEvents. This one only looks after what covers the whole screen.
    [RequireComponent(typeof(UIDocument))]
    public class Hud : MonoBehaviour
    {
        public static Hud I;
        public StyleSheet sheet;

        /// Everything on screen while playing, and the layer above it for terminals and menus.
        public VisualElement Play { get; private set; }
        public VisualElement Front { get; private set; }

        TargetFeed[] portraits;
        /// The live picture of a mission's target. Made when somebody first asks for it.
        public TargetFeed Portrait(int mission)
        {
            portraits ??= new TargetFeed[Missions.All.Length];
            return portraits[mission] ? portraits[mission] : portraits[mission] = TargetFeed.Make(GameManager.I.targets[mission], mission);
        }

        public void StopPortrait(int mission) { if (portraits != null && portraits[mission]) portraits[mission].Show(TargetFeed.Shot.Off); }

        VisualElement tint, hurt, feed, fade;
        float fadeGoal, tintGoal, hurtT = 99, lowHealth;
        bool dead;

        void Awake()
        {
            I = this;
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.styleSheets.Add(sheet);
            root.AddToClassList("root");
            var font = FontAsset.CreateFontAsset("Bahnschrift", "Regular") ?? FontAsset.CreateFontAsset("Segoe UI", "Regular") ?? FontAsset.CreateFontAsset("Arial", "Regular");
            if (font) root.style.unityFontDefinition = FontDefinition.FromSDFFont(font);

            tint = Ui.Box(root, "full tint");
            hurt = Ui.Box(root, "full hurt");
            feed = Ui.Box(root, "full feed");
            Ui.Text(feed, "feed-tag", "Hijacked camera");
            Ui.Text(feed, "feed-help", "E: leave");
            feed.Show(false);
            Play = Ui.Box(root, "full"); Play.Show(false);
            Front = Ui.Box(root, "full");
            fade = Ui.Box(root, "full fade");
            fade.style.opacity = 1;

            gameObject.AddComponent<HudMarkers>();
            gameObject.AddComponent<HudStatus>();
            gameObject.AddComponent<HudVitals>();
            gameObject.AddComponent<HudBeat>();
            gameObject.AddComponent<HudHacking>();
            gameObject.AddComponent<HudCall>();
            gameObject.AddComponent<BreachPanel>();
            gameObject.AddComponent<MenuPages>();
            gameObject.AddComponent<DebugMenu>();
        }

        void OnEnable()
        {
            GameEvents.PhaseChanged += OnPhase; GameEvents.ScreenFade += OnFade; GameEvents.ViewChanged += OnView;
            GameEvents.PlayerHurt += OnHurt; GameEvents.HealthChanged += OnHealth;
        }

        void OnDisable()
        {
            GameEvents.PhaseChanged -= OnPhase; GameEvents.ScreenFade -= OnFade; GameEvents.ViewChanged -= OnView;
            GameEvents.PlayerHurt -= OnHurt; GameEvents.HealthChanged -= OnHealth;
        }

        void OnPhase(GameManager.Phase p)
        {
            Play.Show(p is GameManager.Phase.Playing or GameManager.Phase.Breach or GameManager.Phase.Travel);
            dead = p == GameManager.Phase.Dead;
        }

        void OnFade(float to) => fadeGoal = to;
        void OnView(bool vision, bool hijacked) { tintGoal = vision || hijacked ? 1 : 0; feed.Show(hijacked); }
        void OnHurt() => hurtT = 0;
        void OnHealth(float part) => lowHealth = Mathf.Clamp01(0.45f - part) * 0.7f;

        /// Only the fading happens every frame.
        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            hurtT += Time.deltaTime;
            fade.style.opacity = Mathf.MoveTowards(fade.resolvedStyle.opacity, fadeGoal, dt * 1.6f);
            tint.style.opacity = Mathf.MoveTowards(tint.resolvedStyle.opacity, tintGoal, dt * 5);
            hurt.style.opacity = dead ? 0.8f : Mathf.Clamp01(1 - hurtT * 1.8f) * 0.4f + lowHealth;
        }
    }
}
