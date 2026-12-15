using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Ghostline
{
    /// One brain for guards, sentry robots and drones. They differ in numbers, rig and which exploits work.
    [RequireComponent(typeof(NavMeshAgent))]
    public class Enemy : Hackable
    {
        public enum Kind { Guard, Sentry, Drone }
        public enum State { Patrol, Investigate, Combat, Search, Rerouted, Disabled }
        [Serializable] public struct Stop { public Vector3 pos; public float yaw, wait; }

        public static readonly List<Enemy> Active = new();

        public Kind kind;
        public string displayName;
        public Stop[] route;
        public Target escort;             // bodyguards shadow the target instead of walking a route
        public HumanRig rig;
        public MachineRig machine;
        public VisionCone cone;
        public Transform eye, muzzle;

        public EnemyStats data;
        EnemyStats own;
        /// A private copy of the numbers, so the debug menu can change them without changing the asset.
        public EnemyStats Stats => own ? own : own = Instantiate(data);

        [NonSerialized] public bool tagged;
        public State state { get; private set; }
        public float suspicion { get; private set; }
        public bool SeesPlayer { get; private set; }
        static int watchers;
        /// Count everyone who has eyes on the player, and tell the HUD when that number changes.
        void See(bool on)
        {
            if (on == SeesPlayer) return;
            SeesPlayer = on;
            GameEvents.RaiseWatchers(watchers += on ? 1 : -1);
        }

        NavMeshAgent agent;
        int stop;
        float waitT, disabledUntil, lookT, searchUntil, fireT, seenFor, baseYaw;
        int shots;
        bool arrived, spotted;
        float idleT, shoutT, voicePitch = 1;
        Vector3 goal;

        public bool OpensDoors => kind != Kind.Drone && state != State.Disabled;
        public override Vector3 Anchor => kind == Kind.Drone ? machine.Body.position : transform.position + Vector3.up * (1.35f);
        public override string Status => state switch
        {
            State.Disabled => "Down " + Mathf.CeilToInt(disabledUntil - Time.time) + "s",
            State.Combat => "Hostile", State.Search => "Searching", State.Investigate => "Suspicious", State.Rerouted => "Following orders", _ => "On patrol"
        };

        bool Android => displayName == "Combat android";

        /// Speak, if this one can. Walker mechs and drones stay silent.
        public bool Bark(string moment, float cooldown, bool urgent = false) =>
            kind == Kind.Guard && Barks.Say(transform, Android ? Barks.Cast.Android : Barks.Cast.Guard, moment, cooldown, urgent, voicePitch);

        void Awake()
        {
            agent = GetComponent<NavMeshAgent>();
            // a slightly different voice for each guard; the enforcer is far bigger, and androids are all alike
            voicePitch = Android ? 1 : escort ? 0.86f : Random.Range(0.93f, 1.05f);
            idleT = Random.Range(6f, 25f);
            string Down() => state == State.Disabled ? "Already down" : null;
            switch (kind)
            {
                case Kind.Guard:
                    title = string.IsNullOrEmpty(displayName) ? "Guard" : displayName;
                    Add("Scramble optics", 3, () => Disable(Stats.downTime), Down);
                    Add("Fake radio order", 3, Reroute, () => state == State.Combat ? "Not while hunting you" : Down());
                    break;
                case Kind.Sentry:
                    title = "Walker mech";
                    Add("Force reboot", 4, () => Disable(Stats.downTime), Down);
                    break;
                case Kind.Drone:
                    title = "Drone";
                    Add("Crash rotors", 3, () => Disable(Stats.downTime), Down);
                    break;
            }
        }

        /// Agents are saved switched off: in a built game they load before the NavMesh does and would stay stuck.
        void Start() => agent.enabled = true;

        protected override void OnEnable() { base.OnEnable(); Active.Add(this); arrived = false; GameEvents.AlarmRaised += OnAlarm; }
        protected override void OnDisable() { base.OnDisable(); Active.Remove(this); See(false); GameEvents.AlarmRaised -= OnAlarm; }

        // ---------------------------------------------------------------- inputs

        /// Make a sound. Walls muffle small noises; loud ones carry. True if anyone heard it.
        public static bool Noise(Vector3 pos, float radius, bool loud, string moment = "noise")
        {
            bool heard = false; float sharpest = 0;
            foreach (var e in Active) { heard |= e.Hear(pos, radius, loud, moment); sharpest = Mathf.Max(sharpest, e.Stats.hearing); }
            if (loud) Sounds.Add(new Sound { pos = pos, radius = radius * sharpest, time = Time.time, heard = heard });
            else if (heard)
            {
                StepHeardAt = Time.time;
                if (GameManager.I.player.Running) Wren.React("run", 60);
            }
            return heard;
        }

        /// What the minimap shows: recent loud sounds, and when a footstep was last heard.
        public struct Sound { public Vector3 pos; public float radius, time; public bool heard; }
        public static readonly List<Sound> Sounds = new();
        public static float StepHeardAt = -99;

        /// True if this one heard it.
        public bool Hear(Vector3 pos, float radius, bool loud, string moment = "noise")
        {
            if (state is State.Combat or State.Disabled || !GameManager.I.Live) return false;
            if (Mathf.Abs(pos.y - transform.position.y) > 4) return false;
            radius *= Stats.hearing;
            float d = Vector3.Distance(pos, transform.position);
            if (!loud && Physics.Linecast(pos + Vector3.up, transform.position + Vector3.up, Layers.Sight)) radius *= 0.5f;
            if (d > radius) return false;
            // a walking step makes them curious; running feet make them nearly sure
            suspicion = Mathf.Max(suspicion, loud ? 0.35f : GameManager.I.player.Running ? 0.6f : 0.3f);
            Investigate(pos, moment);
            return true;
        }

        void OnAlarm(Vector3 pos)
        {
            if (state == State.Disabled) return;
            if ((pos - transform.position).magnitude > Alarm.I.Reach) return;
            Enter(State.Combat);
        }

        /// He was looking at Ghost when a hack landed. True if he saw it.
        public bool SawHack()
        {
            if (!SeesPlayer || state is State.Disabled or State.Combat) return false;
            var p = GameManager.I.player.transform.position;
            float near = 1 - Mathf.Clamp01(Vector3.Distance(p, transform.position) / Stats.viewDistance);
            suspicion = Mathf.Max(suspicion, Stats.hackBlame * Mathf.Lerp(0.5f, 1, near));
            Investigate(p, "notice");
            return true;
        }

        public void Disable(float seconds)
        {
            disabledUntil = Time.time + seconds;
            Enter(State.Disabled);
            suspicion = 0;
            agent.isStopped = true;
            Fx.Sparks(Anchor, kind == Kind.Guard ? 14 : 30);
            Sfx.At(kind == Kind.Guard ? "stun" : "powerdown", transform.position, 0.8f);
            Bark("hacked", 0, true);
            if (kind == Kind.Guard) Wren.Tip("stun_1");
        }

        void Reroute()
        {
            // Send him to whichever patrol post on this floor is farthest away.
            Vector3 best = transform.position; float far = 0;
            foreach (var e in Active)
                foreach (var s in e.route)
                {
                    float d = (s.pos - transform.position).sqrMagnitude;
                    if (d > far) { far = d; best = s.pos; }
                }
            goal = best;
            Enter(State.Rerouted);
            Sfx.At("radio", transform.position, 0.7f);
            Bark("order", 0, true);
        }

        void Investigate(Vector3 pos, string moment)
        {
            if (NavMesh.SamplePosition(pos, out var hit, 3, NavMesh.AllAreas)) pos = hit.position;
            goal = pos;
            if (state != State.Investigate && !Bark(moment, 5)) Sfx.At("huh", transform.position, 0.5f);
            Enter(State.Investigate);
        }

        void Enter(State s)
        {
            if (s == State.Search && state == State.Combat) Bark("lost", 10);
            if (s == State.Patrol && state is State.Investigate or State.Search && !GameManager.I.targetDown) Bark("clear", 12);
            if (s == State.Combat) { spotted = false; shoutT = Random.Range(2.5f, 5f); }
            idleT = Random.Range(14f, 40f);
            state = s;
            arrived = false;
            lookT = 0;
            agent.isStopped = false;
            if (s == State.Combat) { fireT = Stats.windup; shots = Stats.burst; seenFor = 0; }
            if (s == State.Search) searchUntil = Time.time + Alarm.I.SearchTime + Random.Range(-2f, 4f);
        }

        // ---------------------------------------------------------------- brain

        void Update()
        {
            var gm = GameManager.I;
            float dt = Time.deltaTime;

            if (state == State.Disabled)
            {
                if (rig) rig.pose = HumanRig.Pose.Stunned;
                if (machine) machine.down = true;
                See(false);
                cone.Set(Stats.viewDistance, Stats.viewAngle, VisionCone.Off);
                Animate();
                if (Time.time < disabledUntil) return;
                if (rig) rig.pose = HumanRig.Pose.Normal;
                if (machine) machine.down = false;
                Enter(Alarm.I.level == Alarm.Level.Combat ? State.Combat : State.Search);
                return;
            }

            Sense(gm, dt);
            switch (state)
            {
                case State.Patrol: Patrol(dt); break;
                case State.Investigate: GoLook(Stats.alertSpeed, 3.4f, dt); break;
                case State.Rerouted: GoLook(Stats.alertSpeed, 8f, dt); break;
                case State.Combat: Combat(gm, dt); break;
                case State.Search: Search(dt); break;
            }
            Animate();
            cone.Set(Stats.viewDistance, Stats.viewAngle, state == State.Combat ? VisionCone.Hot : suspicion > 0.02f || state is State.Investigate or State.Search ? VisionCone.Warm : VisionCone.Calm);
        }

        void Sense(GameManager gm, float dt)
        {
            var p = gm.player;
            See(gm.Live && CanSee(p));
            float d = Vector3.Distance(p.transform.position, transform.position);
            if (SeesPlayer)
            {
                float near = 1 - Mathf.Clamp01(d / Stats.viewDistance);
                float rate = Mathf.Lerp(0.28f, 2f, near * near) * p.Exposure * Stats.noticeSpeed * Alarm.I.Wary;
                if (Alarm.I.level != Alarm.Level.Calm) rate *= 1.6f;
                suspicion += rate * dt;
                if (state is State.Patrol or State.Rerouted && suspicion > 0.45f) { Investigate(p.transform.position, "notice"); Wren.Tip("notice_1"); }
                else if (state == State.Investigate) goal = p.transform.position;
            }
            else if (gm.Live && d < 1.1f && Mathf.Abs(p.transform.position.y - transform.position.y) < 1) suspicion += dt * 1.6f * Mathf.Min(1, p.Exposure * 3);   // bumped into
            else suspicion -= dt * 0.22f;
            suspicion = Mathf.Clamp01(suspicion);

            if (suspicion >= 1 || (SeesPlayer && state == State.Combat))
            {
                if (Alarm.I.level != Alarm.Level.Combat) gm.timesSeen++;
                Alarm.I.Sighted(p.transform.position);
                if (state != State.Combat) Enter(State.Combat);
                suspicion = 1;
            }
        }

        bool CanSee(Player p)
        {
            if (p.unseen) return false;
            Vector3 to = p.Chest - eye.position;
            Vector3 flat = new(to.x, 0, to.z);
            float range = p.InDark ? Stats.viewDistance * 0.55f : Stats.viewDistance;
            if (flat.magnitude > range || Mathf.Abs(to.y) > 4) return false;
            if (Vector3.Angle(transform.forward, flat) > Stats.viewAngle / 2) return false;
            return !Physics.Linecast(eye.position, p.Chest, Layers.Sight) || !Physics.Linecast(eye.position, p.HeadPos, Layers.Sight);
        }

        void Patrol(float dt)
        {
            if (escort && escort.isActiveAndEnabled && !GameManager.I.targetDown)
            {
                escort.EscortPost(out var ep, out float ey);
                if (MoveTo(ep, Stats.patrolSpeed * 1.15f)) Face(ey, dt);
                return;
            }
            if (route.Length == 0) return;
            if ((idleT -= dt) <= 0) { idleT = Random.Range(18f, 45f); if (Alarm.I.level == Alarm.Level.Calm && !GameManager.I.targetDown) Bark("idle", 14); }
            var s = route[stop];
            if (!MoveTo(s.pos, Stats.patrolSpeed)) { waitT = s.wait; baseYaw = s.yaw; return; }
            // Idle guards slowly look left and right, so a post is never a fixed cone.
            Face(baseYaw + Mathf.Sin(Time.time * 0.8f) * (route.Length == 1 ? 32 : 18), dt);
            if (route.Length > 1 && (waitT -= dt) <= 0) { stop = (stop + 1) % route.Length; arrived = false; }
        }

        void GoLook(float speed, float linger, float dt)
        {
            if (!MoveTo(goal, speed)) { baseYaw = transform.eulerAngles.y; return; }
            lookT += dt;
            Face(baseYaw + Mathf.Sin(lookT * 2.1f) * 75, dt);
            if (lookT > linger) { Enter(State.Patrol); suspicion = Mathf.Min(suspicion, 0.2f); }
        }

        void Search(float dt)
        {
            if (Time.time > searchUntil || Alarm.I.level == Alarm.Level.Calm) { Enter(State.Patrol); suspicion = 0; return; }
            if (goal == Vector3.zero || lookT > 1.8f)
            {
                Vector2 r = Random.insideUnitCircle * 9;
                if (NavMesh.SamplePosition(Alarm.I.lastKnown + new Vector3(r.x, 0, r.y), out var hit, 4, NavMesh.AllAreas)) goal = hit.position;
                arrived = false; lookT = 0;
            }
            if (!MoveTo(goal, Stats.alertSpeed)) { baseYaw = transform.eulerAngles.y; return; }
            lookT += dt;
            Face(baseYaw + Mathf.Sin(lookT * 2.6f) * 80, dt);
        }

        void Combat(GameManager gm, float dt)
        {
            if (Alarm.I.level != Alarm.Level.Combat || !gm.Live) { goal = Alarm.I.lastKnown; Enter(State.Search); return; }
            var p = gm.player;
            if (SeesPlayer && !spotted) { spotted = true; Bark("sight", 6, true); }
            else if ((shoutT -= dt) <= 0) { shoutT = Random.Range(4f, 8f); Bark("chase", 5); }
            if (!SeesPlayer)
            {
                seenFor = 0;
                if (MoveTo(Alarm.I.lastKnown, Stats.chaseSpeed)) { lookT += dt; Face(transform.eulerAngles.y + 60, dt); }
                return;
            }
            seenFor += dt;
            Vector3 to = p.transform.position - transform.position;
            arrived = false;
            if (to.magnitude > Stats.holdRange) MoveTo(p.transform.position, Stats.chaseSpeed); else agent.ResetPath();
            Face(Quaternion.LookRotation(new Vector3(to.x, 0, to.z)).eulerAngles.y, dt * 2);
            if (seenFor < Stats.windup || (fireT -= dt) > 0) return;
            if (--shots <= 0) { shots = Stats.burst; fireT = Stats.burstPause; } else fireT = Stats.shotGap;
            Shoot(p, to.magnitude);
        }

        void Shoot(Player p, float d)
        {
            float chance = Mathf.Lerp(0.8f, 0.28f, d / 15) * (p.Crouched ? 0.85f : 1) * Stats.accuracy;
            bool hit = Random.value < chance && !Physics.Linecast(eye.position, p.Chest, Layers.Sight);
            Vector3 end = p.Chest + (hit ? Vector3.zero : Random.onUnitSphere * 0.9f);
            if (!hit && Physics.Raycast(muzzle.position, end - muzzle.position, out var wall, 30, Layers.Sight)) { end = wall.point; Fx.Sparks(end, 5); }
            Fx.Tracer(muzzle.position, end, kind == Kind.Drone);
            Sfx.At(kind == Kind.Drone ? "zap" : "shot", transform.position, 0.6f);
            if (rig) rig.Recoil();
            if (hit) p.Health.Hurt(Stats.damage, transform.position);
        }

        // ---------------------------------------------------------------- helpers

        /// Walk there. True once we have arrived.
        bool MoveTo(Vector3 pos, float speed)
        {
            if (!agent.isOnNavMesh) return true;
            agent.speed = speed;
            Vector3 flat = pos - transform.position; flat.y = 0;
            float close = kind == Kind.Sentry ? 0.9f : 0.45f;
            if (arrived && flat.magnitude < close + 0.8f) return true;
            arrived = flat.magnitude < close || (agent.hasPath && !agent.pathPending && agent.remainingDistance < close);
            if (arrived) { agent.ResetPath(); return true; }
            if (!agent.hasPath || (agent.destination - pos).sqrMagnitude > 0.5f) agent.SetDestination(pos);
            return false;
        }

        void Face(float yaw, float dt) =>
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.Euler(0, yaw, 0), dt * 190);

        void Animate()
        {
            float v = agent.velocity.magnitude;
            bool hostile = state == State.Combat;
            if (rig)
            {
                rig.speed = state == State.Disabled ? 0 : v;
                rig.aim = Mathf.MoveTowards(rig.aim, hostile ? 1 : state is State.Investigate or State.Search ? 0.55f : 0, Time.deltaTime * 4);
            }
            if (machine)
            {
                machine.velocity = agent.velocity;
                machine.lookAt = hostile && SeesPlayer ? GameManager.I.player.Chest : (Vector3?)null;
            }
        }
    }
}
