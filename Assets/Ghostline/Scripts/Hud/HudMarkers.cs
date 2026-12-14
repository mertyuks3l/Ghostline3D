using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Labels that stick to things in the world (the goal, guards, devices), the crosshair and the minimap.
    /// These follow a moving camera, so they are the one part of the HUD that has to be placed every frame.
    [RequireComponent(typeof(Hud)), DefaultExecutionOrder(100)]
    public class HudMarkers : MonoBehaviour
    {
        VisualElement markers;
        Reticle reticle;
        MiniMap map;
        readonly List<Label> pool = new();
        int used;

        void Awake()
        {
            var play = GetComponent<Hud>().Play;
            markers = Ui.Box(play, "full");
            reticle = Ui.Add(play, new Reticle { pickingMode = PickingMode.Ignore }, "full");
            map = Ui.Add(play, new MiniMap { pickingMode = PickingMode.Ignore }, "map");
        }

        /// After the camera has moved, so nothing trails behind.
        void LateUpdate()
        {
            var gm = GameManager.I;
            if (gm.phase is not (GameManager.Phase.Playing or GameManager.Phase.Breach or GameManager.Phase.Travel)) return;
            var goal = gm.ObjectivePoint;
            Markers(gm, HackSystem.I, goal);
            reticle.Refresh(gm, HackSystem.I);
            map.Refresh(gm, goal);
        }

        Label Mark(Vector3 world, string cls, string text, Color c, bool clampToEdge = false)
        {
            var cam = GameManager.I.cam.Cam;
            Vector3 v = cam.WorldToViewportPoint(world);
            if (v.z < 0) { if (!clampToEdge) return null; v.x = 1 - v.x; v.y = 0.04f; }
            if (clampToEdge) { v.x = Mathf.Clamp(v.x, 0.05f, 0.95f); v.y = Mathf.Clamp(v.y, 0.1f, 0.88f); }
            else if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) return null;
            if (used == pool.Count) pool.Add(new Label { pickingMode = PickingMode.Ignore });
            var l = pool[used++];
            if (l.parent == null) markers.Add(l);
            l.ClearClassList();
            l.AddToClassList("mark"); foreach (var c1 in cls.Split(' ')) l.AddToClassList(c1);
            l.text = text; l.style.color = c; l.style.borderTopColor = l.style.borderBottomColor = l.style.borderLeftColor = l.style.borderRightColor = c;
            l.style.left = Length.Percent(v.x * 100); l.style.top = Length.Percent((1 - v.y) * 100);
            l.style.display = DisplayStyle.Flex;
            return l;
        }

        /// Close enough to the crosshair to be worth naming, so labels never pile up.
        static bool Near(Vector3 world)
        {
            Vector3 v = GameManager.I.cam.Cam.WorldToViewportPoint(world);
            return v.z > 0 && new Vector2((v.x - 0.5f) * 1.78f, v.y - 0.5f).magnitude < 0.13f;
        }

        void Markers(GameManager gm, HackSystem hs, Vector3? goal)
        {
            used = 0;
            Vector3 eye = gm.cam.transform.position;
            if (goal is Vector3 g)
            {
                float d = Vector3.Distance(gm.player.transform.position, g);
                bool them = gm.Step.goal == Mission.Goal.Target;        // say who it is, not just how far
                Mark(g, them ? "goal goal-him" : "goal", (them ? gm.Job.shortName + "  " : "") + Mathf.RoundToInt(d) + "m", Ui.Gold, true);
            }
            foreach (var h in Hackable.All)
            {
                if (h == hs.Hijack) continue;
                if (h is Enemy e)
                {
                    Vector3 top = e.Anchor + Vector3.up * (e.kind == Enemy.Kind.Guard ? 0.75f : 0.8f);
                    if (e.state == Enemy.State.Combat) Mark(top, "alert", "!", Ui.Red);
                    else if (e.state is Enemy.State.Investigate or Enemy.State.Search) Mark(top, "alert", "?", Ui.Amber);
                    else if (e.state == Enemy.State.Disabled) Mark(top, "node", e.Status, Ui.Cyan);
                    if (hs.Vision || e.tagged) Mark(e.Anchor, "foe", "", e.state == Enemy.State.Combat ? Ui.Red : Ui.Amber);
                }
                else if (hs.Vision && h.Targetable && Vector3.Distance(eye, h.Anchor) < 40) Mark(h.Anchor, "device", h is Door || !Near(h.Anchor) ? "" : h.title, Ui.Cyan);
            }
            if (hs.Target) Mark(hs.Target.Anchor, "target", "", Ui.White);
            for (int i = used; i < pool.Count; i++) pool[i].style.display = DisplayStyle.None;
        }
    }
}
