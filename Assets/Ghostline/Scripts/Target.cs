using System;
using UnityEngine;
using UnityEngine.AI;

namespace Ghostline
{
    /// The person the job is about. Walks a fixed loop all night, which is the player's opening, and runs for a
    /// panic room as soon as there is an alarm.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Target : MonoBehaviour, IInteract
    {
        public enum State { Walking, Busy, Fleeing, Hiding, Dead }

        [Serializable]
        public struct Stop
        {
            public string label, bark;       // what the HUD says they are doing, and which lines suit it
            public Vector3 pos; public float yaw, time;
            public float chatter;            // seconds between lines while standing there, 0 = only one on arrival
            public HumanRig.Pose pose;
            public bool seated; public Vector3 seat;
            public Vector3 escort; public float escortYaw;
        }

        public Barks.Cast cast;
        public Stop[] stops;
        public Vector3 panicRoom;
        public HumanRig rig;
        public Transform eye;
        public float walkSpeed = 1.45f, panicSpeed = 4.2f, stopTime = 1, noticeSpeed = 0.9f;

        public State state { get; private set; }
        public bool Dead => state == State.Dead;
        public bool Panicking => state is State.Fleeing or State.Hiding;
        /// Standing still at a stop: the moment for an accident.
        public bool Settled => state == State.Busy;
        public bool Seated { get; private set; }
        public string Doing => state switch
        {
            State.Dead => "Dead", State.Fleeing => "Running to the panic room", State.Hiding => "Hiding in the panic room",
            State.Busy => stops[i].label, _ => "Walking"
        };
        public Vector3 Head => transform.position + Vector3.up * 2.1f;

        NavMeshAgent agent;
        int i;
        float t, fear, shoutT, talkT, held;
        bool squeezing;

        public Vector3 Point => transform.position;
        public float Range => 1.6f;

        void Awake() => agent = GetComponent<NavMeshAgent>();
        void Start() { agent.enabled = true; Highlight(); }      // saved switched off, see Enemy.Start

        GameObject mark;
        /// A gold ring and a light of their own, so nobody has to guess which one it is.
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
            return Dead ? null : ok ? "Upload the kill signal" : "The implants are locked down: lose the guards first";
        }
        public void Interact() { Fx.Sparks(transform.position + Vector3.up * 1.6f, 24); Sfx.At("stun", transform.position, 1); Die(GameManager.Spike); }

        public void EscortPost(out Vector3 pos, out float yaw)
        {
            if (Panicking) { pos = panicRoom + Vector3.back * 1.5f; yaw = 180; return; }
            pos = stops[i].escort; yaw = stops[i].escortYaw;
        }

        void Bark(string moment, float cooldown, bool urgent = false) => Barks.Say(transform, cast, moment, cooldown, urgent, 1, Seated ? 1.2f : 1.7f);

        public void Die(string how)
        {
            if (Dead) return;
            Bark("die", 0, true);
            StandUp();
            agent.enabled = false;
            Enter(State.Dead);
            GameManager.I.TargetDown(how);
        }

        // ---------------------------------------------------------------- brain

        void Enter(State s)
        {
            state = s;
            var stop = stops[i];
            switch (s)
            {
                case State.Walking: rig.pose = HumanRig.Pose.Normal; break;
                case State.Busy:
                    t = stop.time * stopTime;
                    rig.pose = stop.pose;
                    if (stop.seated) SitDown(stop);
                    Bark(stop.bark, 8); talkT = stop.chatter;
                    break;
                case State.Fleeing: StandUp(); rig.pose = HumanRig.Pose.Normal; shoutT = 1.5f; break;
                case State.Dead: rig.pose = HumanRig.Pose.Dead; rig.speed = 0; break;
            }
            GameEvents.RaiseActivity(Doing);
        }

        void Update()
        {
            if (Dead) return;
            Watch(GameManager.I);

            var level = Alarm.I.level;
            if (level == Alarm.Level.Combat && !Panicking) Enter(State.Fleeing);
            else if (level == Alarm.Level.Calm && Panicking) { Enter(State.Walking); Bark("after", 5, true); }

            switch (state)
            {
                case State.Walking: agent.speed = walkSpeed; if (Go(stops[i].pos)) Enter(State.Busy); break;
                case State.Busy: Busy(); break;
                case State.Fleeing: agent.speed = panicSpeed; Shout(); if (Go(panicRoom)) Enter(State.Hiding); break;
                case State.Hiding: Shout(); break;
            }
            rig.speed = agent.enabled ? agent.velocity.magnitude : 0;
        }

        void Busy()
        {
            var s = stops[i];
            if (!s.seated) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, s.yaw, 0), Time.deltaTime * 160);
            if ((t -= Time.deltaTime) > 0)
            {
                if (s.chatter > 0 && (talkT -= Time.deltaTime) <= 0) { talkT = s.chatter; Bark(s.bark, 0); }
                return;
            }
            StandUp();
            i = (i + 1) % stops.Length;
            Enter(State.Walking);
        }

        void Shout()
        {
            if (Alarm.I.level != Alarm.Level.Combat || (shoutT -= Time.deltaTime) > 0) return;
            shoutT = 6;
            Bark("panic", 5);
        }

        void SitDown(Stop s)
        {
            Seated = true;
            agent.enabled = false;
            transform.SetPositionAndRotation(s.seat, Quaternion.Euler(0, s.yaw, 0));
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
            // Face to face with someone in a doorway neither would ever give way, so after a moment the target squeezes past.
            held = Mathf.Max(0, held + (agent.velocity.magnitude < 0.2f ? Time.deltaTime : -Time.deltaTime));
            if (held > 1) squeezing = true; else if (held == 0) squeezing = false;
            agent.obstacleAvoidanceType = squeezing ? ObstacleAvoidanceType.NoObstacleAvoidance : ObstacleAvoidanceType.HighQualityObstacleAvoidance;
            return false;
        }

        /// No fighter, but quick to scream when someone gets noticed.
        void Watch(GameManager gm)
        {
            if (Seated || Panicking) { fear = 0; return; }     // goggles on
            var p = gm.player;
            Vector3 to = p.Chest - eye.position; to.y = 0;
            bool sees = gm.Live && to.magnitude < (p.InDark ? 4 : 9) && Vector3.Angle(transform.forward, to) < 55 && !Physics.Linecast(eye.position, p.Chest, Layers.Sight);
            fear = Mathf.Clamp01(fear + Time.deltaTime * (sees ? noticeSpeed * p.Exposure * gm.Difficulty.notice : -0.4f));
            if (fear < 1) return;
            fear = 0;
            Bark("seen", 8, true);
            if (Alarm.I.level != Alarm.Level.Combat) gm.timesSeen++;
            Alarm.I.Sighted(p.transform.position);
        }
    }
}
