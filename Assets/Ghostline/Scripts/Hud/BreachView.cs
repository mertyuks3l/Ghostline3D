using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Terminal minigame. Rings spin; hit the key when the gap crosses the signal line to lock each one.
    /// A trace fills the whole time, and the world does not pause.
    public class BreachView : VisualElement
    {
        public enum Result { Running, Success, Failed }

        public float traceTime = 40, missPenalty = 0.14f, spin = 1, gapSize = 1;

        int rings, current;
        float openedAt;
        float[] angle, speed, gap;
        float trace, flash, good;
        readonly Label title, help, traceText;
        readonly VisualElement traceFill, dial;

        /// Signed degrees from the signal line to the middle of the active gap. Used by playtests.
        public float Offset => Mathf.DeltaAngle(0, angle[current]);
        public float Trace => trace;
        public float HalfGap => gap[current] * gapSize / 2;

        /// False for a moment after opening, so the key press that opened it is never read as a guess.
        public bool Armed => Time.unscaledTime - openedAt > 0.2f;

        public BreachView()
        {
            var box = new VisualElement(); box.AddToClassList("breach-box"); Add(box);
            title = new Label(); title.AddToClassList("breach-title"); box.Add(title);
            dial = new VisualElement(); dial.AddToClassList("dial"); box.Add(dial);
            dial.generateVisualContent += Draw;
            traceText = new Label("Trace"); traceText.AddToClassList("cap"); box.Add(traceText);
            var bar = new VisualElement(); bar.AddToClassList("bar"); box.Add(bar);
            traceFill = new VisualElement(); traceFill.AddToClassList("bar-fill"); traceFill.AddToClassList("trace"); bar.Add(traceFill);
            help = new Label("Space or E: lock the ring as its gap crosses the line\nEsc: back out"); help.AddToClassList("breach-help"); box.Add(help);
        }

        public void Open(string name, int difficulty)
        {
            title.text = "Breaching " + name;
            openedAt = Time.unscaledTime;
            rings = difficulty; current = 0; trace = 0; flash = good = 0;
            angle = new float[rings]; speed = new float[rings]; gap = new float[rings];
            for (int i = 0; i < rings; i++)
            {
                angle[i] = Random.Range(90f, 270f);
                speed[i] = (72 + i * 18 + difficulty * 5) * (i % 2 == 0 ? 1 : -1);
                gap[i] = 58 - i * 5;
            }
        }

        public Result Step(float dt, bool hit)
        {
            for (int i = current; i < rings; i++) angle[i] = Mathf.Repeat(angle[i] + speed[i] * spin * dt, 360);
            flash = Mathf.MoveTowards(flash, 0, dt * 3); good = Mathf.MoveTowards(good, 0, dt * 3);
            trace += dt / traceTime;
            if (hit)
            {
                if (Mathf.Abs(Offset) <= HalfGap)
                {
                    angle[current] = 0; current++; good = 1;
                    Sfx.Play("lock", 0.7f, 1 + current * 0.15f);
                    if (current == rings) return Result.Success;
                }
                else { flash = 1; trace += missPenalty; Sfx.Play("deny", 0.6f); }
            }
            traceFill.style.width = Length.Percent(Mathf.Clamp01(trace) * 100);
            dial.MarkDirtyRepaint();
            return trace >= 1 ? Result.Failed : Result.Running;
        }

        void Draw(MeshGenerationContext ctx)
        {
            if (angle == null) return;
            var p = ctx.painter2D; var c = dial.contentRect.center;
            float R = Mathf.Min(dial.contentRect.width, dial.contentRect.height) / 2 - 14;
            Color cyan = new(0.13f, 0.9f, 1), red = new(1, 0.23f, 0.3f), green = new(0.26f, 1, 0.6f);
            for (int i = 0; i < rings; i++)
            {
                float r = R - i * 36, mid = angle[i] - 90, h = gap[i] * gapSize / 2;
                bool active = i == current, done = i < current;
                p.lineWidth = active ? 16 : 11;
                p.strokeColor = done ? green : active ? Color.Lerp(cyan, red, flash) : new Color(0.4f, 0.55f, 0.7f, 0.4f);
                p.BeginPath(); p.Arc(c, r, mid + h, mid + 360 - h); p.Stroke();
            }
            p.lineWidth = 4; p.strokeColor = Color.Lerp(Color.white, green, good);
            p.BeginPath(); p.MoveTo(c + Vector2.down * (R + 13)); p.LineTo(c + Vector2.down * (R - rings * 36 + 14)); p.Stroke();
            p.fillColor = new Color(1, 0.16f, 0.6f);
            p.BeginPath(); p.Arc(c, 13, 0, 360); p.Fill();
        }
    }
}
