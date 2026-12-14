using UnityEngine;

namespace Ghostline
{
    /// Cuts the lights in a group of rooms. Guards see badly in the dark.
    public class FuseBox : Hackable
    {
        public Room[] rooms;
        public float duration = 28;
        float until;

        public override Vector3 Anchor => transform.position + Vector3.up * 1.4f;
        public override string Status => Time.time < until ? "Power out " + Mathf.CeilToInt(until - Time.time) + "s" : "Powered";

        void Awake()
        {
            title = "Fuse box";
            Add("Cut the lights", 2, () =>
            {
                until = Time.time + duration;
                foreach (var r in rooms) r.CutPower(duration);
                Sfx.Play("powerdown", 0.8f);
                Wren.React("dark", 60);
            }, () => Time.time < until ? "Already dark" : null);
        }
    }
}
