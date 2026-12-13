using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Ghostline
{
    /// Third-person movement, noise, health and arm's-length interaction. There is no weapon.
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        public float crouchSpeed = 1.9f, walkSpeed = 3.3f, sprintSpeed = 5.6f;
        public float maxHealth = 60;
        [NonSerialized] public float health;
        [Header("Recovery: never while they are hunting you")]
        public float healDelay = 8, healRate = 6;
        [Header("How easily noticed: 1 = standing in the light")]
        public float crouchExposure = 0.55f, darkExposure = 0.3f, runExposure = 2.2f;
        [Header("How far footsteps carry")]
        public float walkNoise = 3, runNoise = 13;
        [NonSerialized] public bool unseen, unhurt;      // debug menu switches

        public HumanRig rig;
        public bool Crouched { get; private set; }
        public float Speed { get; private set; }
        /// Fast enough to count as running, whatever the speeds are set to.
        public bool Running => !Crouched && Speed > Mathf.Lerp(walkSpeed, Mathf.Max(sprintSpeed, walkSpeed + 0.5f), 0.3f);
        /// How far footsteps carry right now, without walls. The minimap draws the same number.
        public float NoiseRadius => Speed < 0.5f || Crouched || Exposure <= 0 ? 0 : Running ? runNoise : walkNoise;
        public IInteract Focus { get; private set; }
        public string FocusPrompt { get; private set; }
        public bool FocusOk { get; private set; }
        public float LastHurt { get; private set; } = -99;
        public Vector3 HurtFrom { get; private set; }
        public Vector3 Chest => transform.position + Vector3.up * (Crouched ? 0.65f : 1.2f);
        public Vector3 HeadPos => transform.position + Vector3.up * (Crouched ? 0.95f : 1.62f);
        public Room Room { get; private set; }
        public bool InDark => Room && Room.Dark;

        CharacterController cc;
        Vector3 vel;
        float fallV, stepT, height = 1.75f;

        void Awake() { cc = GetComponent<CharacterController>(); Heal(); }

        /// How fast eyes pick the player up, 1 = standing in the light.
        public float Exposure
        {
            get
            {
#if UNITY_EDITOR || GHOSTLINE_BOT
                if (PlaytestBot.Unseen) return 0;
#endif
                if (unseen) return 0;
                float v = Crouched ? crouchExposure : 1f;
                if (InDark) v *= darkExposure;
                if (Running) v *= runExposure; else if (Speed < 0.2f) v *= 0.8f;
                return v;
            }
        }

        public void Teleport(Vector3 p, float yaw)
        {
            if (!cc) cc = GetComponent<CharacterController>();
            cc.enabled = false;
            transform.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0));
            vel = Vector3.zero; fallV = 0;
            cc.enabled = true;
        }

        public void Heal() => health = maxHealth;
        /// 0..1, whatever the maximum is set to.
        public float Health01 => Mathf.Clamp01(health / maxHealth);

        public void Hurt(float dmg, Vector3 from)
        {
            if (!GameManager.I.Live || unhurt) return;
            health -= dmg;
            GameManager.I.timesHurt++;
            LastHurt = Time.time;
            HurtFrom = from;
            GameManager.I.cam.Shake(0.12f);
            Sfx.Play("hurt", 0.7f);
            if (health > 0) return;
            health = 0;
            rig.pose = HumanRig.Pose.Dead;
            rig.speed = 0;
            GameManager.I.PlayerDied();
        }

        void Update()
        {
            var gm = GameManager.I;
            Room = gm.Map.RoomAt(transform.position);
            bool control = gm.Playing && !HackSystem.I.Hijacked;
            if (gm.phase == GameManager.Phase.Dead) return;

            if (control && GameInput.Down(GameInput.Key.Crouch) && (!Crouched || CanStand()))
            {
                Crouched = !Crouched;
                Sfx.Play("cloth", 0.25f);
            }

            bool sprint = control && GameInput.Sprint && GameInput.Move.y > 0.1f;
            if (sprint && Crouched && CanStand()) Crouched = false;
            if (Crouched) sprint = false;

            Vector2 m = control ? GameInput.Move : Vector2.zero;
            Quaternion yaw = Quaternion.Euler(0, gm.cam.Yaw, 0);
            Vector3 want = yaw * new Vector3(m.x, 0, m.y) * (Crouched ? crouchSpeed : sprint ? sprintSpeed : walkSpeed);
            vel = Vector3.Lerp(vel, want, 1 - Mathf.Exp(-Time.deltaTime * 12));
            fallV = cc.isGrounded ? -2 : fallV - 18 * Time.deltaTime;
            if (cc.enabled) cc.Move((vel + Vector3.up * fallV) * Time.deltaTime);
            Speed = new Vector3(vel.x, 0, vel.z).magnitude;

            if (want.sqrMagnitude > 0.05f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(want), 1 - Mathf.Exp(-Time.deltaTime * 11));

            height = Mathf.MoveTowards(height, Crouched ? 1.0f : 1.75f, Time.deltaTime * 5);
            cc.height = height; cc.center = new Vector3(0, height / 2 + 0.02f, 0);

            rig.speed = Speed;
            rig.crouch = Crouched;
            rig.low = Crouched && !CanStand();

            Footsteps();
            if (!Alarm.I.Lockdown && Time.time - LastHurt > healDelay && health < maxHealth) health = Mathf.Min(maxHealth, health + Time.deltaTime * healRate);
            FindFocus(control);
            if (control && Focus != null && FocusOk && GameInput.Down(GameInput.Key.Interact)) Focus.Interact();
        }

        bool CanStand() => !Physics.SphereCast(transform.position + Vector3.up * 0.4f, 0.24f, Vector3.up, out _, 1.2f, Layers.CameraBlock);

        void Footsteps()
        {
            if (Speed < 0.5f) { stepT = 0.2f; return; }
            stepT -= Time.deltaTime;
            if (stepT > 0) return;
            bool run = Running;
            stepT = run ? 0.29f : Crouched ? 0.62f : 0.46f;
            Sfx.Step(run ? 0.4f : Crouched ? 0.07f : 0.2f);
            if (NoiseRadius > 0) Enemy.Noise(transform.position, NoiseRadius, false);
        }

        void FindFocus(bool control)
        {
            Focus = null; FocusPrompt = null; FocusOk = false;
            if (!control) return;
            float best = 99;
            foreach (var it in Interactables.All)
            {
                Vector3 to = it.Point - transform.position;
                if (Mathf.Abs(to.y) > 3) continue;
                to.y = 0;
                float d = to.magnitude;
                if (d > it.Range || d > best) continue;
                string p = it.Prompt(out bool ok);
                if (p == null) continue;
                best = d; Focus = it; FocusPrompt = p; FocusOk = ok;
            }
        }

        void OnTriggerStay(Collider other)
        {
            if (other.TryGetComponent(out LaserGate g)) g.Trip(this);
        }
    }
}
