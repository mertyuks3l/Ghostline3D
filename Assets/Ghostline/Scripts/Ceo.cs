using System;
using UnityEngine;
using UnityEngine.AI;

namespace Ghostline
{
    /// Silas Mordane. Walks a fixed evening loop, which is the player's opening.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Ceo : MonoBehaviour, IInteract
    {
        [Serializable]
        public struct Stop
        {
            public string label;
            public Vector3 pos; public float yaw, time;
            public HumanRig.Pose pose;
            public bool seated; public Vector3 seat;
            public Vector3 escort; public float escortYaw;
        }

        public Stop[] stops;
        public Vector3 panicRoom;
        public HumanRig rig;
        public Transform eye;
        public float walkSpeed = 1.45f, panicSpeed = 4.2f, stopTime = 1, noticeSpeed = 0.9f;

        public bool Dead { get; private set; }
        public bool Panicking { get; private set; }
        public bool Seated { get; private set; }
        public string Doing => Dead ? "Dead" : Panicking ? "Hiding in the panic room" : Seated ? "In the immersion chair" : atStop ? stops[i].label : "Walking";
        public Vector3 Head => transform.position + Vector3.up * 2.1f;

        NavMeshAgent agent;
        int i;
        float t, fear, shoutT;
        bool atStop;

        public Vector3 Point => transform.position;
        public float Range => 1.6f;

        void Awake() => agent = GetComponent<NavMeshAgent>();
        void Start() { agent.enabled = true; Highlight(); }      // saved switched off, see Enemy.Start

        GameObject mark;
        /// A gold ring at his feet and a light of his own, so nobody has to guess which one he is.
        void Highlight()
        {
            mark = new GameObject("Target mark"); mark.transform.SetParent(transform, false);
            var l = mark.AddComponent<Light>();
            l.type = LightType.Point; l.color = new Color(1, 0.93f, 0.8f); l.intensity = 2.2f; l.range = 3.2f; l.shadows = LightShadows.None;
            var r = mark.AddComponent<LineRenderer>();
            r.sharedMaterial = Fx.Glow; r.loop = true; r.positionCount = 40; r.useWorldSpace = true; r.widthMultiplier = 0.05f;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.alignment = LineAlignment.TransformZ;
            r.startColor = r.endColor = new Color(1, 0.72f, 0.2f);
        }

        void LateUpdate()
        {
            if (!mark) return;
            if (Dead) { Destroy(mark); return; }
            float floor = GameManager.I.Map.transform.position.y + 0.06f, size = 0.62f + 0.05f * Mathf.Sin(Time.time * 2.4f);
            mark.transform.SetPositionAndRotation(transform.position + transform.forward * 0.9f + Vector3.up * 1.9f, Quaternion.Euler(90, 0, 0));
            var r = mark.GetComponent<LineRenderer>();
            for (int k = 0; k < r.positionCount; k++)
            {
                float a = k * Mathf.PI * 2 / r.positionCount;
                r.SetPosition(k, new Vector3(transform.position.x + Mathf.Cos(a) * size, floor, transform.position.z + Mathf.Sin(a) * size));
            }
        }
        void OnEnable() => Interactables.All.Add(this);
        void OnDisable() => Interactables.All.Remove(this);

        public string Prompt(out bool ok)
        {
            ok = !Dead && !Alarm.I.Lockdown;
            return Dead ? null : ok ? "Upload the kill signal" : "His implants are locked down: lose them first";
        }
        public void Interact() { Fx.Sparks(transform.position + Vector3.up * 1.6f, 24); Sfx.At("stun", transform.position, 1); Die(GameManager.Spike); }

        public void EscortPost(out Vector3 pos, out float yaw)
        {
            if (Panicking) { pos = panicRoom + Vector3.back * 1.5f; yaw = 180; return; }
            pos = stops[i].escort; yaw = stops[i].escortYaw;
        }

        void Bark(string moment, float cooldown, bool urgent = false) => Barks.Say(transform, Barks.Cast.Mordane, moment, cooldown, urgent, 1, Seated ? 1.2f : 1.7f);

        public void Die(string how)
        {
            if (Dead) return;
            Dead = true;
            Bark("die", 0, true);
            if (Seated) { Seated = false; transform.position = stops[i].pos; }
            agent.enabled = false;
            rig.speed = 0; rig.pose = HumanRig.Pose.Dead;
            GameManager.I.TargetDown(how);
        }

        void Update()
        {
            if (Dead) return;
            var gm = GameManager.I;
            Watch(gm);

            bool alarm = Alarm.I.level == Alarm.Level.Combat;
            if (alarm && !Panicking) { Panicking = true; StandUp(); atStop = false; shoutT = 1.5f; }
            if (Panicking && Alarm.I.level == Alarm.Level.Calm) { Panicking = false; Bark("after", 5, true); }
            if (Panicking && alarm && (shoutT -= Time.deltaTime) <= 0) { shoutT = 6; Bark("panic", 5); }

            if (Panicking)
            {
                agent.speed = panicSpeed;
                Go(panicRoom);
                rig.pose = HumanRig.Pose.Normal;
                rig.speed = agent.velocity.magnitude;
                return;
            }

            var s = stops[i];
            if (!atStop)
            {
                agent.speed = walkSpeed;
                rig.pose = HumanRig.Pose.Normal;
                rig.speed = agent.velocity.magnitude;
                if (!Go(s.pos)) return;
                atStop = true; t = s.time * stopTime;
                Bark(s.seated ? "chair" : s.pose == HumanRig.Pose.Type ? "desk" : s.pose == HumanRig.Pose.Admire ? "monument" : "bar", 8);
                if (s.seated) { agent.enabled = false; Seated = true; transform.SetPositionAndRotation(s.seat, Quaternion.Euler(0, s.yaw, 0)); }
            }
            rig.speed = 0;
            rig.pose = s.pose;
            if (!s.seated) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, s.yaw, 0), Time.deltaTime * 160);
            if ((t -= Time.deltaTime) > 0) return;
            StandUp();
            atStop = false;
            i = (i + 1) % stops.Length;
        }

        void StandUp()
        {
            if (!Seated) return;
            Seated = false;
            transform.position = stops[i].pos;
            agent.enabled = true;
        }

        bool Go(Vector3 p)
        {
            Vector3 d = p - transform.position; d.y = 0;
            if (d.magnitude < 0.35f) { if (agent.hasPath) agent.ResetPath(); return true; }
            if (!agent.hasPath || (agent.destination - p).sqrMagnitude > 0.4f) agent.SetDestination(p);
            return false;
        }

        /// He is no fighter, but he will scream if he notices someone.
        void Watch(GameManager gm)
        {
            if (Seated || Panicking) { fear = 0; return; }     // goggles on
            var p = gm.player;
            Vector3 to = p.Chest - eye.position; to.y = 0;
            bool sees = gm.Live && to.magnitude < (p.InDark ? 4 : 9) && Vector3.Angle(transform.forward, to) < 55 && !Physics.Linecast(eye.position, p.Chest, Layers.Sight);
            fear = Mathf.Clamp01(fear + Time.deltaTime * (sees ? noticeSpeed * p.Exposure : -0.4f));
            if (fear < 1) return;
            fear = 0;
            Bark("seen", 8, true);
            if (Alarm.I.level != Alarm.Level.Combat) gm.timesSeen++;
            Alarm.I.Sighted(p.transform.position);
        }
    }
}
