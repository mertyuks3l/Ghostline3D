using UnityEngine;

namespace Ghostline
{
    /// A staged accident. Either something hangs overhead and falls (the monument, the lighting rig), or something
    /// electric is stood or sat in (the immersion chair, the hologram machine). The builder fills in which.
    public class KillDevice : Hackable
    {
        public string label, action, death;     // "Monument winch", "Release magnet", "Crushed by his own monument"
        public float reach = 1.5f;              // metres from the middle that still count as under it or in it
        public Transform drop;                  // what falls. Nothing here = electric
        public float anchorHeight = 1.3f;
        public ParticleSystem sparks;
        [Tooltip("Group of Wren's lines for when the moment is right")] public string cue;

        const float CueRange = 16;              // only whisper "now" to someone who is close enough to act on it
        bool used;
        float fall;
        Vector3 rest;

        public bool Falls => drop;
        public override Vector3 Anchor => (drop ? drop.position : transform.position) + Vector3.up * anchorHeight;
        public override bool Targetable => !used;
        public override string Status => !GameManager.I.interlocksOff ? "Safety interlock active" : InPlace ? "Target in position" : "Waiting for target";

        public bool InPlace => !GameManager.I.targetDown && Within(GameManager.I.Target.transform.position, reach);

        bool Within(Vector3 who, float metres)
        {
            Vector3 d = who - transform.position; d.y = 0;
            return d.magnitude < metres;
        }

        void Awake()
        {
            title = label;
            if (drop) rest = drop.localPosition;
            Add(action, 3, Fire, () => GameManager.I.interlocksOff ? null : "Safety interlock active");
        }

        void Fire()
        {
            if (drop) { used = true; fall = 0.01f; Sfx.At("unlock", transform.position, 1); return; }
            if (sparks) sparks.Play();
            Sfx.At("overload", transform.position, 1);
            if (InPlace) { used = true; GameManager.I.Target.Die(death); }
            else { Enemy.Noise(transform.position + transform.forward * 1.4f, 12, true); Wren.React("miss", 0, true); }
        }

        void Update()
        {
            var gm = GameManager.I;
            if (!used && gm.interlocksOff && gm.Playing && InPlace && gm.Target.Settled && Alarm.I.level == Alarm.Level.Calm
                && Vector3.Distance(Anchor, gm.player.HeadPos) < CueRange) Wren.React(cue, 50);

            if (fall <= 0 || fall >= 1) return;
            fall = Mathf.Min(1, fall + Time.deltaTime * 3.4f);
            drop.localPosition = Vector3.Lerp(rest, new Vector3(rest.x, 0, rest.z), fall * fall);
            if (fall < 1) return;
            Sfx.At("crash", transform.position, 1);
            gm.cam.Shake(0.25f);
            if (sparks) sparks.Play();
            if (InPlace) gm.Target.Die(death); else Wren.React("miss", 0, true);
            Enemy.Noise(transform.position, 20, true);
            if (Within(gm.player.transform.position, reach - 0.1f)) gm.player.Health.Hurt(200, transform.position);
        }
    }
}
