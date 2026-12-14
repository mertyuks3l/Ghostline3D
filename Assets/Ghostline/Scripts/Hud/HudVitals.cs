using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Health, the RAM chips, and what is in the player's hand.
    [RequireComponent(typeof(Hud))]
    public class HudVitals : MonoBehaviour
    {
        VisualElement health, fill;
        ChipRow ram;
        Label held;
        int chips, total = 1;
        bool poor, hurt;

        void Awake()
        {
            var play = GetComponent<Hud>().Play;
            var box = Ui.Box(play, "vitals");
            health = Ui.Box(box, "health");
            fill = Ui.Box(health, "health-fill");
            health.style.opacity = 0;
            ram = Ui.Add(box, new ChipRow(1), "ram");
            held = Ui.Text(play, "held");
            held.Show(false);
        }

        void OnEnable()
        {
            GameEvents.HealthChanged += OnHealth; GameEvents.RamChanged += OnRam;
            GameEvents.HackDenied += OnDenied; GameEvents.HeldChanged += OnHeld;
        }

        void OnDisable()
        {
            GameEvents.HealthChanged -= OnHealth; GameEvents.RamChanged -= OnRam;
            GameEvents.HackDenied -= OnDenied; GameEvents.HeldChanged -= OnHeld;
        }

        void OnHealth(float part)
        {
            hurt = part < 0.995f;
            fill.style.width = Length.Percent(part * 100);
            fill.style.backgroundColor = part > 0.45f ? Ui.White : Ui.Red;
        }

        void OnRam(int left, int max) { chips = left; total = max; DrawRam(); }
        void OnDenied(string why) { poor = why == HackSystem.NoRam; DrawRam(); }
        void DrawRam() => ram.Set(total, chips, poor ? Ui.Red : Ui.Cyan);

        void OnHeld(string item) { held.Show(item != null); held.text = "Left click: throw the " + item; }

        /// The health line is only there while it is not full.
        void Update() => health.style.opacity = Mathf.MoveTowards(health.resolvedStyle.opacity, hurt ? 1 : 0, Time.unscaledDeltaTime * 2);
    }
}
