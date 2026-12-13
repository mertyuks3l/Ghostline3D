using UnityEngine;
using UnityEngine.AI;

namespace Ghostline
{
    /// Sliding door. Opens for staff and for a player with enough clearance; can be forced or jammed.
    public class Door : Hackable
    {
        public int clearance;           // 0 = public
        public bool hackable = true;    // false = needs real clearance, no shortcut
        public Transform leafL, leafR;
        public Renderer status;
        public Material matOpen, matLocked, matJammed;
        public NavMeshObstacle blocker;

        bool forced, wasOpen;
        public float jamTime = 18;
        float jamUntil, open;
        Vector3 l0, r0;

        public bool Jammed => Time.time < jamUntil;
        public bool Unlocked => forced || GameManager.I.clearance >= clearance;
        public override Vector3 Anchor => transform.position + Vector3.up * 1.5f;
        public override string Status => Jammed ? "Jammed " + Mathf.CeilToInt(jamUntil - Time.time) + "s"
            : Unlocked ? "Unlocked" : hackable ? "Locked" : "Encrypted: clearance " + clearance;

        void Awake()
        {
            title = "Door";
            l0 = leafL.localPosition; r0 = leafR.localPosition;
            Add("Force the lock", 2, () => { forced = true; Sfx.Play("unlock", 0.6f); },
                () => Unlocked ? "Already unlocked" : !hackable ? "Needs clearance " + clearance : null);
            Add("Jam shut", 2, () => jamUntil = Time.time + jamTime, () => Jammed ? "Already jammed" : null);
        }

        bool Near(Vector3 p, float r) => (p - transform.position).sqrMagnitude < r * r;

        void Update()
        {
            var gm = GameManager.I;
            bool want = false;
            if (!Jammed)
            {
                want = Unlocked && Near(gm.player.transform.position, 2.1f);
                if (!want) foreach (var e in Enemy.Active) if (e.OpensDoors && Near(e.transform.position, 2.2f)) { want = true; break; }
                if (!want && gm.ceo.isActiveAndEnabled && !gm.targetDown) want = Near(gm.ceo.transform.position, 2.2f);
            }
            if (want != wasOpen) { wasOpen = want; Sfx.At("door", transform.position, 0.45f); }
            open = Mathf.MoveTowards(open, want ? 1 : 0, Time.deltaTime * 3.2f);
            leafL.localPosition = l0 + l0.normalized * (open * 0.66f);
            leafR.localPosition = r0 + r0.normalized * (open * 0.66f);
            blocker.enabled = Jammed;
            status.sharedMaterial = Jammed ? matJammed : Unlocked ? matOpen : matLocked;
        }
    }
}
