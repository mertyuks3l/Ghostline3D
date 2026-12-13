using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Crosshair, plus an arc around it for every pair of eyes that is starting to notice the player.
    public class Reticle : VisualElement
    {
        struct Arc { public float angle, amount; public bool hot; }
        readonly Arc[] arcs = new Arc[16];
        int n;
        bool target;

        public Reticle() => generateVisualContent += Draw;

        public void Refresh(GameManager gm, HackSystem hs)
        {
            n = 0;
            target = hs.Target;
            foreach (var h in Hackable.All)
            {
                float s = h is Enemy e ? e.suspicion : h is SecurityCam c ? c.suspicion : 0;
                if (s < 0.03f || n == arcs.Length) continue;
                Vector3 d = h.transform.position - gm.player.transform.position;
                float a = Mathf.DeltaAngle(gm.cam.Yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg);
                arcs[n++] = new Arc { angle = a, amount = s, hot = s >= 1 };
            }
            MarkDirtyRepaint();
        }

        void Draw(MeshGenerationContext ctx)
        {
            var p = ctx.painter2D;
            var c = contentRect.center;
            p.fillColor = target ? new Color(0.13f, 0.9f, 1) : new Color(1, 1, 1, 0.75f);
            p.BeginPath(); p.Arc(c, target ? 4 : 2.5f, 0, 360); p.Fill();
            for (int i = 0; i < n; i++)
            {
                var a = arcs[i];
                float mid = a.angle - 90;          // painter angles start at three o'clock
                p.lineCap = LineCap.Round;
                p.lineWidth = 9;
                p.strokeColor = new Color(1, 1, 1, 0.14f);
                p.BeginPath(); p.Arc(c, 170, mid - 17, mid + 17); p.Stroke();
                p.strokeColor = a.hot ? new Color(1, 0.2f, 0.28f) : Color.Lerp(new Color(0.9f, 0.95f, 1), new Color(1, 0.6f, 0.1f), a.amount);
                float half = 17 * a.amount;
                p.BeginPath(); p.Arc(c, 170, mid - half, mid + half); p.Stroke();
            }
        }
    }
}
