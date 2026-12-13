using UnityEngine;

namespace Ghostline
{
    /// Vending machines and speakers: make a racket over there.
    public class Distraction : Hackable
    {
        public float radius = 15;
        public ParticleSystem sparks;
        float readyAt;

        public override Vector3 Anchor => transform.position + Vector3.up * 1.2f;
        public override string Status => Time.time < readyAt ? "Rebooting" : "Idle";

        void Awake() => Add("Overload", 1, Go, () => Time.time < readyAt ? "Rebooting" : null);

        void Go()
        {
            readyAt = Time.time + 12;
            if (sparks) sparks.Play();
            Sfx.At("overload", transform.position, 1f);
            // Send them to the front of the machine, not into it.
            Enemy.Noise(transform.position + transform.forward * 1.1f, radius, true);
        }
    }
}
