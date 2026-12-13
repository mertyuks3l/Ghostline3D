using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// Walk up and breach it by hand. Success changes what the building lets the player do.
    public class Terminal : MonoBehaviour, IInteract
    {
        public enum Effect { Clearance1, Lasers, Clearance2, Interlocks }
        static readonly List<Terminal> all = new();

        public Effect effect;
        public string label;
        public int difficulty = 3;
        public Renderer screen;
        public Material doneMat, liveMat;
        public bool done;

        public Vector3 Point => transform.position;
        public float Range => 1.7f;

        void OnEnable() { all.Add(this); Interactables.All.Add(this); }
        void OnDisable() { all.Remove(this); Interactables.All.Remove(this); }

        public static Vector3? Find(Effect e)
        {
            foreach (var t in all) if (t.effect == e) return t.transform.position + Vector3.up * 1.5f;
            return null;
        }

        public string Prompt(out bool ok)
        {
            ok = !done && !Alarm.I.Lockdown;
            return done ? null : ok ? "Breach " + label : "Terminal locked down: lose them first";
        }

        int closedFrame = -1;

        public void Interact()
        {
            if (Time.frameCount == closedFrame) return;     // the same key press that just ended a breach
            GameManager.I.phase = GameManager.Phase.Breach;
            Hud.I.OpenBreach(this);
        }

        public void Finish(bool success)
        {
            closedFrame = Time.frameCount;
            if (GameManager.I.phase == GameManager.Phase.Breach) GameManager.I.phase = GameManager.Phase.Playing;
            if (!success) return;
            done = true;
            var m = screen.sharedMaterials;
            for (int i = 0; i < m.Length; i++) if (m[i] == liveMat) m[i] = doneMat;
            screen.sharedMaterials = m;
            GameManager.I.Grant(effect);
        }

        /// The trace completed before the breach did.
        public void Traced()
        {
            Finish(false);
            Alarm.I.Caution(transform.position);
            Enemy.Noise(transform.position, 22, true);
            Hud.I.Banner("BREACH TRACED", true);
            Sfx.Play("deny", 0.8f);
            Wren.React("traced", 8);
        }
    }
}
