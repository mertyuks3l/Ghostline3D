using System;
using UnityEngine;

namespace Ghostline
{
    /// Third-person movement: walk, run, crouch, jump, slopes, and how easily all of that is seen and heard.
    /// Health and hands are separate components on the same object. There is no weapon.
    [RequireComponent(typeof(CharacterController), typeof(PlayerHealth), typeof(PlayerHands))]
    public class Player : MonoBehaviour
    {
        public PlayerStats data;
        PlayerStats own;
        /// A private copy of the numbers, so the debug menu can change them without changing the asset.
        public PlayerStats Stats => own ? own : own = Instantiate(data);

        public HumanRig rig;
        [NonSerialized] public bool unseen;              // debug menu switch

        public PlayerHealth Health { get; private set; }
        public PlayerHands Hands { get; private set; }
        public bool Crouched { get; private set; }
        public bool Airborne { get; private set; }
        public float Speed { get; private set; }
        /// Fast enough to count as running, whatever the speeds are set to.
        public bool Running => !Crouched && Speed > Mathf.Lerp(Stats.walkSpeed, Mathf.Max(Stats.sprintSpeed, Stats.walkSpeed + 0.5f), 0.3f);
        /// How far footsteps carry right now, without walls. Loud music hides them. The minimap draws the same number.
        public float NoiseRadius => Speed < 0.5f || Crouched || Airborne || Exposure <= 0 ? 0 : (Running ? Stats.runNoise : Stats.walkNoise) * Concert.Cover;
        public Vector3 Chest => transform.position + Vector3.up * (Crouched ? 0.65f : 1.2f);
        public Vector3 HeadPos => transform.position + Vector3.up * (Crouched ? 0.95f : 1.62f);
        public Room Room { get; private set; }
        public bool InDark => Room && Room.Dark;

        const float StandHeight = 1.75f, CrouchHeight = 1;
        CharacterController cc;
        Vector3 vel;
        float fallV, stepT, height = StandHeight;
        float sinceGround, wantJump;                     // seconds since the ground was left; seconds a jump press still counts

        void Awake()
        {
            cc = GetComponent<CharacterController>();
            Health = GetComponent<PlayerHealth>();
            Hands = GetComponent<PlayerHands>();
        }

        /// How fast eyes pick the player up, 1 = standing in the light.
        public float Exposure
        {
            get
            {
#if UNITY_EDITOR || GHOSTLINE_BOT
                if (PlaytestBot.Unseen) return 0;
#endif
                if (unseen) return 0;
                float v = Crouched ? Stats.crouchExposure : 1f;
                if (InDark) v *= Stats.darkExposure;
                if (Running) v *= Stats.runExposure; else if (Speed < 0.2f) v *= 0.8f;
                return v;
            }
        }

        public void Teleport(Vector3 p, float yaw)
        {
            if (!cc) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            vel = Vector3.zero; fallV = 0; sinceGround = 0;
            cc.enabled = true;
        }

        void Update()
        {
            var gm = GameManager.I;
            Room = gm.Map.RoomAt(transform.position);
            if (gm.phase == GameManager.Phase.Dead) return;
            bool control = gm.Playing && !HackSystem.I.Hijacked;

            Stance(control, out bool sprint);
            Move(control, sprint, gm.cam.Yaw);
            Footsteps();

            rig.speed = Speed;
            rig.crouch = Crouched;
            rig.low = Crouched && !CanStand();
            rig.airborne = Airborne;
            rig.rise = fallV;
        }

        void Stance(bool control, out bool sprint)
        {
            if (control && GameInput.Down(GameInput.Key.Crouch) && (!Crouched || CanStand()))
            {
                Crouched = !Crouched;
                Sfx.Play("cloth", 0.25f);
            }
            sprint = control && GameInput.Sprint && GameInput.Move.y > 0.1f;
            if (sprint && Crouched && CanStand()) Crouched = false;
            if (Crouched) sprint = false;

            height = Mathf.MoveTowards(height, Crouched ? CrouchHeight : StandHeight, Time.deltaTime * 5);
            cc.height = height; cc.center = new Vector3(0, height / 2 + 0.02f, 0);
        }

        void Move(bool control, bool sprint, float viewYaw)
        {
            float dt = Time.deltaTime;
            if (!cc.enabled || dt <= 0) return;

            // where the keys point, seen from the camera; in the air there is little grip to turn with
            Vector2 m = control ? GameInput.Move : Vector2.zero;
            Vector3 want = Quaternion.Euler(0, viewYaw, 0) * new Vector3(m.x, 0, m.y) * (Crouched ? Stats.crouchSpeed : sprint ? Stats.sprintSpeed : Stats.walkSpeed);
            bool grounded = cc.isGrounded;
            vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-dt * (grounded ? 12 : 3)));
            Speed = new Vector3(vel.x, 0, vel.z).magnitude;

            if (grounded && sinceGround > 0.3f) Land();
            sinceGround = grounded ? 0 : sinceGround + dt;
            Airborne = sinceGround > 0.12f;

            // a small push down keeps the controller glued to ramps; in the air gravity takes over
            fallV = grounded && fallV <= 0 ? -2 : fallV - Stats.gravity * dt;
            Jump(control);

            Vector3 along = grounded && fallV <= 0 ? OnSlope(vel) : vel;
            var touched = cc.Move((along + Vector3.up * fallV) * dt);
            if ((touched & CollisionFlags.Above) != 0 && fallV > 0) fallV = 0;      // bumped the ceiling

            if (want.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(want), 1 - Mathf.Exp(-dt * 11));
        }

        /// Forgiving jump: it still works just after leaving an edge, and a press just before landing is remembered.
        void Jump(bool control)
        {
            wantJump = control && GameManager.I.PhaseAge > 0.1f && GameInput.Down(GameInput.Key.Jump) ? Stats.jumpBuffer : wantJump - Time.deltaTime;
            if (wantJump <= 0 || sinceGround > Stats.coyoteTime || fallV > 0) return;
            wantJump = 0;
            if (Crouched) { if (CanStand()) Crouched = false; return; }             // first press stands up
            fallV = Mathf.Sqrt(2 * Stats.gravity * Stats.jumpHeight);               // v = sqrt(2gh) reaches exactly h
            sinceGround = Stats.coyoteTime + 0.01f;                                  // no second jump from the same ground
            Sfx.Play("cloth", 0.4f);
        }

        void Land()
        {
            Sfx.Step(0.5f);
            if (Exposure > 0) Enemy.Noise(transform.position, Stats.landNoise * Concert.Cover, false);
        }

        /// Walk along the ramp instead of into it or off it, at the same speed as on the flat.
        Vector3 OnSlope(Vector3 v)
        {
            if (!Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var hit, 0.8f, Layers.CameraBlock)) return v;
            float angle = Vector3.Angle(hit.normal, Vector3.up);
            if (angle < 1 || angle > cc.slopeLimit) return v;
            return Vector3.ProjectOnPlane(v, hit.normal).normalized * v.magnitude;
        }

        bool CanStand() => !Physics.SphereCast(transform.position + Vector3.up * 0.4f, 0.24f, Vector3.up, out _, 1.2f, Layers.CameraBlock);

        void Footsteps()
        {
            if (Airborne) return;
            if (Speed < 0.5f) { stepT = 0.2f; return; }
            stepT -= Time.deltaTime;
            if (stepT > 0) return;
            bool run = Running;
            stepT = run ? 0.29f : Crouched ? 0.62f : 0.46f;
            Sfx.Step(run ? 0.4f : Crouched ? 0.07f : 0.2f);
            if (NoiseRadius > 0) Enemy.Noise(transform.position, NoiseRadius, false);
        }

        void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out LaserGate g)) g.Trip(this);
        }
    }
}
