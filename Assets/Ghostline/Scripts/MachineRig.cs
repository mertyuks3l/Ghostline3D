using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// Motion for the robots: sentry turrets track and slump, drones hover, bank and fall.
    public class MachineRig : MonoBehaviour
    {
        public bool drone;
        public float hover = 2.45f;
        public bool down;
        public Vector3 velocity;
        public Vector3? lookAt;

        public Transform Body { get; private set; }
        readonly List<Transform> rotors = new();
        Transform turret;
        float height, spin = 1, seed, phase, sink;
        Vector3 turretBase, baseAt;
        Transform hull;
        readonly Transform[] leg = new Transform[6];     // thigh, calf, foot; left then right

        static readonly string[] legNames = { "ThighL", "CalfL", "FootL", "ThighR", "CalfR", "FootR" };

        void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Turret") turret = t;
                if (t.name == "Body") Body = t;
                if (t.name.StartsWith("Rotor")) rotors.Add(t);
                if (t.name == "Base") { hull = t; baseAt = t.localPosition; }
                int n = System.Array.IndexOf(legNames, t.name);
                if (n >= 0) leg[n] = t;
            }
            if (!Body) Body = turret;
            if (turret) turretBase = turret.localPosition;
            height = hover; seed = Random.value * 10;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (drone)
            {
                spin = Mathf.MoveTowards(spin, down ? 0 : 1, dt * (down ? 1.5f : 0.6f));
                height = Mathf.MoveTowards(height, down ? 0.22f : hover, dt * (down ? 6 : 1.6f));
                foreach (var r in rotors) r.Rotate(0, spin * 1600 * dt, 0, Space.Self);
                Body.localPosition = new Vector3(0, height + (down ? 0 : Mathf.Sin(Time.time * 1.7f + seed) * 0.07f), 0);
                Vector3 local = transform.InverseTransformDirection(velocity);
                Quaternion tilt = down ? Quaternion.Euler(14, 0, 22) : Quaternion.Euler(local.z * 6 + 6, 0, -local.x * 6);
                if (lookAt is Vector3 p && !down) tilt = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(p - Body.position);
                Body.localRotation = Quaternion.Slerp(Body.localRotation, tilt, dt * 5);
                return;
            }
            Quaternion goal = down ? Quaternion.Euler(24, 8, 0) : Quaternion.Euler(0, Mathf.Sin(Time.time * 0.7f + seed) * 14, 0);
            if (lookAt is Vector3 q && !down)
            {
                Vector3 d = q - turret.position; d.y *= 0.5f;
                goal = Quaternion.Inverse(transform.rotation) * Quaternion.LookRotation(d);
            }
            turret.localRotation = Quaternion.Slerp(turret.localRotation, goal, dt * (down ? 3 : 6));
            turret.localPosition = Vector3.Lerp(turret.localPosition, turretBase + Vector3.down * (down ? 0.1f : 0), dt * 4);
            if (hull && leg[0]) Stride(dt);
        }
    
        /// Reverse-jointed walk. The feet counter-rotate so they stay flat, and a shut-down mech folds onto its knees.
        void Stride(float dt)
        {
            float v = velocity.magnitude, k = Mathf.Clamp01(v / 1.1f);
            phase += dt * (1.5f + v * 2.4f) * k;
            sink = Mathf.MoveTowards(sink, down ? 1 : 0, dt * (down ? 2.2f : 0.9f));
            float fold = sink * sink * (3 - 2 * sink);
            for (int i = 0; i < 2; i++)
            {
                float p = phase + i * Mathf.PI, swing = -Mathf.Sin(p) * 17 * k, lift = Mathf.Max(0, Mathf.Cos(p)) * 20 * k;
                float thigh = swing - lift * 0.7f - 32 * fold, calf = lift * 1.3f + 60 * fold;
                Quaternion Q(float x) => Quaternion.Euler(x, 0, 0);
                leg[i * 3].localRotation = Q(thigh);
                leg[i * 3 + 1].localRotation = Q(calf);
                leg[i * 3 + 2].localRotation = Q(-thigh - calf);
            }
            hull.localPosition = baseAt + Vector3.down * (0.37f * fold + (1 - Mathf.Abs(Mathf.Sin(phase))) * 0.03f * k);
        }
    }
}
