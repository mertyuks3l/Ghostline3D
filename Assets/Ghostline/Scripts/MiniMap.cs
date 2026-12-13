using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Floor plan drawn from the same letter grid the level was built from.
    public class MiniMap : VisualElement
    {
        GameManager gm;
        Vector3? goal;

        public MiniMap() => generateVisualContent += Draw;
        public void Refresh(GameManager g, Vector3? at) { gm = g; goal = at; MarkDirtyRepaint(); }

        void Draw(MeshGenerationContext ctx)
        {
            if (!gm) return;
            var m = gm.Map; var p = ctx.painter2D;
            float s = Mathf.Min(contentRect.width / m.Width, contentRect.height / m.Depth);
            float ox = (contentRect.width - s * m.Width) / 2, oy = (contentRect.height + s * m.Depth) / 2;
            Vector2 At(float c, float z) => new(ox + c * s, oy - z * s);
            Vector2 World(Vector3 w) { var l = w - m.transform.position; return At(l.x / FloorMap.Cell, l.z / FloorMap.Cell); }

            // rooms: merge runs along a row so this stays cheap
            for (int z = 0; z < m.Depth; z++)
                for (int c = 0; c < m.Width;)
                {
                    char id = m.At(c, z); int e = c;
                    while (e < m.Width && m.At(e, z) == id) e++;
                    if (id != '.')
                    {
                        Room room = null;
                        foreach (var r in m.rooms) if (r.id == id) room = r;
                        bool here = room && gm.player.Room == room;
                        p.fillColor = room && room.Dark ? new Color(0, 0, 0, 0.75f) : here ? new Color(0.13f, 0.75f, 0.9f, 0.3f) : new Color(0.02f, 0.03f, 0.07f, 0.35f);
                        p.BeginPath(); p.MoveTo(At(c, z)); p.LineTo(At(e, z)); p.LineTo(At(e, z + 1)); p.LineTo(At(c, z + 1)); p.ClosePath(); p.Fill();
                    }
                    c = e;
                }

            p.lineWidth = 1.4f; p.strokeColor = new Color(0.75f, 0.9f, 1, 0.5f);
            p.BeginPath();
            for (int z = 0; z < m.Depth; z++)
                for (int c = 0; c < m.Width; c++)
                {
                    char id = m.At(c, z);
                    if (id != m.At(c + 1, z) && !m.IsOpening(c, z, false)) { p.MoveTo(At(c + 1, z)); p.LineTo(At(c + 1, z + 1)); }
                    if (id != m.At(c, z + 1) && !m.IsOpening(c, z, true)) { p.MoveTo(At(c, z + 1)); p.LineTo(At(c + 1, z + 1)); }
                }
            p.Stroke();

            foreach (var h in Hackable.All)
            {
                bool foe = h is Enemy;
                if (foe ? !(((Enemy)h).tagged || ((Enemy)h).state == Enemy.State.Combat) : h is not SecurityCam) continue;
                if (foe) Arrow(p, World(h.transform.position), h.transform.eulerAngles.y, 5, new Color(1, 0.25f, 0.32f));
                else Dot(p, World(h.transform.position), 2.4f, new Color(1, 0.65f, 0.2f));
            }
            if (goal is Vector3 g) { Dot(p, World(g), 5, new Color(1, 0.8f, 0.35f)); Dot(p, World(g), 2.4f, new Color(0.05f, 0.07f, 0.12f)); }
            Arrow(p, World(gm.player.transform.position), gm.cam.Yaw, 7, Color.white);
        }

        static void Dot(Painter2D p, Vector2 c, float r, Color col) { p.fillColor = col; p.BeginPath(); p.Arc(c, r, 0, 360); p.Fill(); }

        static void Arrow(Painter2D p, Vector2 c, float yaw, float r, Color col)
        {
            float a = yaw * Mathf.Deg2Rad;
            Vector2 f = new(Mathf.Sin(a), -Mathf.Cos(a)), s = new(f.y, -f.x);
            p.fillColor = col;
            p.BeginPath(); p.MoveTo(c + f * r); p.LineTo(c - f * r * 0.6f + s * r * 0.65f); p.LineTo(c - f * r * 0.2f); p.LineTo(c - f * r * 0.6f - s * r * 0.65f); p.ClosePath(); p.Fill();
        }
    }
}
