using UnityEngine;

namespace Ghostline
{
    /// The two staged accidents: the immersion chair and the hanging monument.
    public class KillDevice : Hackable
    {
        public enum Kind { Chair, Monument }
        public Kind kind;
        public Transform drop;              // monument body
        public ParticleSystem sparks;

        bool used;
        float fall;
        Vector3 rest;

        public override Vector3 Anchor => kind == Kind.Chair ? transform.position + Vector3.up * 1.3f : drop.position + Vector3.up * 1.2f;
        public override bool Targetable => !used;
        public override string Status => !GameManager.I.interlocksOff ? "Safety interlock active" : InPlace ? "Target in position" : "Waiting for target";

        public bool InPlace
        {
            get
            {
                var c = GameManager.I.ceo;
                if (GameManager.I.targetDown) return false;
                if (kind == Kind.Chair) return c.Seated;
                Vector3 d = c.transform.position - transform.position; d.y = 0;
                return d.magnitude < 1.5f;
            }
        }

        void Awake()
        {
            title = kind == Kind.Chair ? "Immersion chair" : "Monument winch";
            if (drop) rest = drop.localPosition;
            Add(kind == Kind.Chair ? "Overvolt" : "Release magnet", 3, Fire, () => GameManager.I.interlocksOff ? null : "Safety interlock active");
        }

        void Fire()
        {
            if (kind == Kind.Monument) { used = true; fall = 0.01f; Sfx.At("unlock", transform.position, 1); return; }
            if (sparks) sparks.Play();
            Sfx.At("overload", transform.position, 1);
            if (InPlace) { used = true; GameManager.I.ceo.Die("Faulty immersion chair"); }
            else Enemy.Noise(transform.position + transform.forward * 1.4f, 12, true);
        }

        void Update()
        {
            if (kind != Kind.Monument || fall <= 0 || fall >= 1) return;
            fall = Mathf.Min(1, fall + Time.deltaTime * 3.4f);
            drop.localPosition = Vector3.Lerp(rest, new Vector3(rest.x, 0, rest.z), fall * fall);
            if (fall < 1) return;
            Sfx.At("crash", transform.position, 1);
            GameManager.I.cam.Shake(0.25f);
            if (sparks) sparks.Play();
            if (InPlace) GameManager.I.ceo.Die("Crushed by his own monument");
            Enemy.Noise(transform.position, 20, true);
            Vector3 pd = GameManager.I.player.transform.position - transform.position; pd.y = 0;
            if (pd.magnitude < 1.4f) GameManager.I.player.Health.Hurt(200, transform.position);
        }
    }
}
