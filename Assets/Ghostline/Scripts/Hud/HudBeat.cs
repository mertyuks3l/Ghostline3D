using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// One thin line above the minimap during a concert: how long the music stays loud, or quiet.
    [RequireComponent(typeof(Hud))]
    public class HudBeat : MonoBehaviour
    {
        const float Warning = 4;         // seconds before the music drops
        static readonly Color Magenta = new(1, 0.25f, 0.62f), Grey = new(0.6f, 0.72f, 0.8f);

        VisualElement box, fill;
        Label text;

        void Awake()
        {
            box = Ui.Box(GetComponent<Hud>().Play, "beat");
            text = Ui.Text(box, "beat-text");
            fill = Ui.Box(Ui.Box(box, "beat-line"), "beat-fill");
        }

        void Update()
        {
            var show = Concert.I;
            box.Show(show && show.On);
            if (!show || !show.On) return;
            bool ending = show.Loud && show.Left < Warning;
            bool panic = GameManager.I.targetDown;          // the song has stopped, but the screaming hides footsteps just as well
            text.text = ending ? (panic ? "Calming down" : "Going quiet") : show.Loud ? (panic ? "Panic: they can't hear you run" : "Loud: they can't hear you run") : "Quiet: they hear every step";
            Color c = ending ? Ui.Amber : show.Loud ? Magenta : Grey;
            text.style.color = fill.style.backgroundColor = c;
            fill.style.width = Length.Percent(show.LeftPart * 100);
        }
    }
}
