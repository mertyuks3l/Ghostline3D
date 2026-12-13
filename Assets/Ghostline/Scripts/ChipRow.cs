using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// A row of little memory chips: one per unit of RAM. Each is either there or spent, never a bar.
    public class ChipRow : VisualElement
    {
        const float Body = 20, Pin = 5, Gap = 8, Widest = 450;
        readonly float size;
        float scale;
        int count, full;
        Color colour = new(0.13f, 0.9f, 1);

        public ChipRow(int count, float scale = 1)
        {
            size = scale;
            pickingMode = PickingMode.Ignore;
            generateVisualContent += Draw;
            Resize(count);
        }

        void Resize(int n)
        {
            count = n;
            scale = size * Mathf.Min(1, Widest / Mathf.Max(1, n * (Body + Pin * 2) + (n - 1) * Gap));     // many chips get smaller instead of reaching the subtitles
            style.width = n * (Body + Pin * 2) * scale + (n - 1) * Gap * scale;
            style.height = (Body + Pin * 2) * scale;
            style.flexShrink = 0;
        }

        public void Set(int n, int lit, Color c)
        {
            if (n == count && lit == full && c == colour) return;
            if (n != count) Resize(n);
            full = lit; colour = c;
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            float b = Body * scale, pin = Pin * scale, step = (Body + Pin * 2 + Gap) * scale;
            for (int i = 0; i < count; i++)
            {
                bool on = i < full;
                float x = i * step + pin, y = pin;
                Color c = on ? colour : new Color(0.75f, 0.88f, 0.95f, 0.3f);
                p.strokeColor = c; p.lineWidth = 3 * scale;
                p.BeginPath();
                foreach (float t in new[] { 0.28f, 0.72f })
                {
                    p.MoveTo(new Vector2(x + b * t, y - pin)); p.LineTo(new Vector2(x + b * t, y)); p.MoveTo(new Vector2(x + b * t, y + b)); p.LineTo(new Vector2(x + b * t, y + b + pin));
                    p.MoveTo(new Vector2(x - pin, y + b * t)); p.LineTo(new Vector2(x, y + b * t)); p.MoveTo(new Vector2(x + b, y + b * t)); p.LineTo(new Vector2(x + b + pin, y + b * t));
                }
                p.Stroke();
                p.BeginPath(); p.MoveTo(new Vector2(x, y)); p.LineTo(new Vector2(x + b, y)); p.LineTo(new Vector2(x + b, y + b)); p.LineTo(new Vector2(x, y + b)); p.ClosePath();
                if (!on) { p.lineWidth = 2 * scale; p.Stroke(); continue; }
                p.fillColor = c; p.Fill();
                float a = b * 0.32f, z = b - a;         // the dark die in the middle makes it read as a chip
                p.fillColor = new Color(0.02f, 0.06f, 0.12f);
                p.BeginPath(); p.MoveTo(new Vector2(x + a, y + a)); p.LineTo(new Vector2(x + z, y + a)); p.LineTo(new Vector2(x + z, y + z)); p.LineTo(new Vector2(x + a, y + z)); p.ClosePath(); p.Fill();
            }
        }
    }
}
