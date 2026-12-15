using UnityEngine;

namespace Ghostline
{
    /// A can to pick up and throw. Physics does the flying and bouncing; the first hard knock makes a noise
    /// that guards go and look at.
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public class Throwable : MonoBehaviour, IInteract
    {
        public string title = "can";
        [Tooltip("How far away the first knock is heard, in metres")] public float noise = 13;
        [Tooltip("Softer knocks than this make no noise (metres per second)")] public float hardKnock = 2;

        Rigidbody body;
        Collider shape;
        bool thrown;                    // in the air and not yet heard
        float quiet;

        public Vector3 Point => transform.position;
        public float Range => 1.5f;

        void Awake() { body = GetComponent<Rigidbody>(); shape = GetComponent<Collider>(); }
        void OnEnable() => Interactables.All.Add(this);
        void OnDisable() => Interactables.All.Remove(this);

        public string Prompt(out bool ok)
        {
            ok = true;
            return GameManager.I.player.Hands.Held || body.linearVelocity.sqrMagnitude > 1 ? null : "Pick up the " + title;
        }

        public void Interact() => GameManager.I.player.Hands.Take(this);

        public void PickUp(Transform hand)
        {
            body.isKinematic = true;                                       // the hand moves it now, not physics
            body.interpolation = RigidbodyInterpolation.None;              // smoothing would keep putting it back where it was
            shape.enabled = false;
            transform.SetParent(hand, false);
            transform.SetLocalPositionAndRotation(new Vector3(0, -0.3f, 0.03f), Quaternion.identity);
            Sfx.Play("tick", 0.4f);
        }

        public void Launch(Vector3 from, Vector3 velocity, Transform floor)
        {
            transform.SetParent(floor, true);
            transform.position = from;
            shape.enabled = true;
            body.isKinematic = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.linearVelocity = velocity;
            body.angularVelocity = Random.onUnitSphere * 14;
            thrown = true;
        }

        void OnCollisionEnter(Collision c)
        {
            float speed = c.relativeVelocity.magnitude;
            if (speed < hardKnock || Time.time < quiet) return;
            quiet = Time.time + 0.08f;
            Sfx.At("clank", transform.position, Mathf.Clamp01(speed / 9) * 0.8f);
            if (!thrown) return;                                           // only the first knock draws guards, not every bounce
            thrown = false;
            Fx.Sparks(c.GetContact(0).point, 5);
            if (Enemy.Noise(transform.position, noise, true, "can")) Wren.React("throw", 45);
        }
    }
}
