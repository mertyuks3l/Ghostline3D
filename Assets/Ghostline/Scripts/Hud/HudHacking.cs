using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// The exploits for the device under the crosshair, and the prompt for what is within reach.
    [RequireComponent(typeof(Hud))]
    public class HudHacking : MonoBehaviour
    {
        VisualElement panel, rows, promptBox;
        Label title, status, prompt;
        Hackable target;
        string denied;

        void Awake()
        {
            var play = GetComponent<Hud>().Play;
            panel = Ui.Box(play, "hack");
            title = Ui.Text(panel, "hack-title");
            status = Ui.Text(panel, "hack-status");
            rows = Ui.Box(panel, "hack-rows");
            promptBox = Ui.Box(play, "prompt");
            Ui.Text(promptBox, "key", "E");
            prompt = Ui.Text(promptBox, "prompt-text");
            panel.Show(false); promptBox.Show(false);
        }

        void OnEnable() { GameEvents.AimChanged += OnAim; GameEvents.HackDenied += OnDenied; GameEvents.PromptChanged += OnPrompt; }
        void OnDisable() { GameEvents.AimChanged -= OnAim; GameEvents.HackDenied -= OnDenied; GameEvents.PromptChanged -= OnPrompt; }

        void OnPrompt(string text, bool ok)
        {
            promptBox.Show(text != null);
            prompt.text = text ?? "";
            promptBox.EnableInClassList("locked", !ok);
        }

        void OnDenied(string why) { denied = why; status.EnableInClassList("bad", why != null); }

        void OnAim(Hackable h)
        {
            target = h;
            panel.Show(h);
            if (!h) return;
            title.text = h.title;
            while (rows.childCount < h.options.Count)
            {
                var r = Ui.Box(rows, "row");
                Ui.Text(r, "key"); Ui.Text(r, "row-label"); Ui.Add(r, new ChipRow(1, 0.62f), "row-cost"); Ui.Box(r, "row-progress");
            }
            for (int i = 0; i < rows.childCount; i++)
            {
                bool on = i < h.options.Count;
                rows[i].Show(on);
                if (!on) continue;
                ((Label)rows[i][0]).text = (i + 1).ToString();
                ((Label)rows[i][1]).text = h.options[i].label;
            }
            Refresh();
        }

        /// Countdowns, prices and the upload bar move all the time, but only while the panel is open.
        void Update() { if (target) Refresh(); }

        void Refresh()
        {
            var hs = HackSystem.I;
            status.text = denied ?? target.Status ?? "";
            for (int i = 0; i < target.options.Count; i++)
            {
                var o = target.options[i]; var r = rows[i];
                bool sending = hs.UploadIndex == i, poor = !hs.CanPay(o) && !sending;
                ((ChipRow)r[2]).Set(o.cost, o.cost, poor ? Ui.Red : Ui.Cyan);
                r.EnableInClassList("off", o.blocked() != null || poor);
                r[3].style.width = Length.Percent(sending ? hs.Uploading * 100 : 0);
            }
        }
    }
}
