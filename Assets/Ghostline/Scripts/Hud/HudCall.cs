using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Wren on the line: her picture, her name and the words she is saying.
    [RequireComponent(typeof(Hud))]
    public class HudCall : MonoBehaviour
    {
        Label words, caller;
        CallWindow window;
        float lineT;

        void Awake()
        {
            var play = GetComponent<Hud>().Play;
            words = Ui.Text(Ui.Box(play, "subtitle"), "line");
            window = Ui.Add(play, new CallWindow(), "call");
            caller = Ui.Text(play, "caller", "Wren");
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            lineT = Wren.I.Speaking ? 0.6f : lineT - dt;        // the words stay up for as long as she is saying them
            words.text = Wren.I.Subtitle;
            words.parent.style.opacity = Mathf.Clamp01(lineT * 3);
            caller.style.opacity = window.Step(lineT > 0, dt);
        }
    }
}
