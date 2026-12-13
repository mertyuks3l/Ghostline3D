using UnityEngine;

namespace Ghostline
{
    /// Third-person movement, noise, health and arm's-length interaction. There is no weapon.
    [RequireComponent(typeof(CharacterController))]
    public class Player : MonoBehaviour
    {
        public float crouchSpeed = 1.9f, walkSpeed = 3.3f, sprintSpeed = 5.6f;
        public float health = 100;

        public HumanRig rig;
        public bool Crouched { get; private set; }
        public float Speed { get; private set; }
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

        void Awake() => cc = GetComponent<CharacterController>();

        /// How fast eyes pick the player up, 1 = standing in the light.
        public float Exposure
        {
            get
            {
#if UNITY_EDITOR || GHOSTLINE_BOT
                if (PlaytestBot.Unseen) return 0;
#endif
                float v = Crouched ? 0.55f : 1f;
                if (InDark) v *= 0.3f;
                if (Speed > 4) v *= 1.35f; else if (Speed < 0.2f) v *= 0.8f;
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

        public void Heal() => health = 100;

        public void Hurt(float dmg, Vector3 from)
        {
            if (!GameManager.I.Live) return;
            health -= dmg;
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
            if (Time.time - LastHurt > 5 && health < 100) health = Mathf.Min(100, health + Time.deltaTime * 20);
            FindFocus(control);
            if (control && Focus != null && FocusOk && GameInput.Down(GameInput.Key.Interact)) Focus.Interact();
        }

        bool CanStand() => !Physics.SphereCast(transform.position + Vector3.up * 0.4f, 0.24f, Vector3.up, out _, 1.2f, Layers.CameraBlock);

        void Footsteps()
        {
            if (Speed < 0.5f) { stepT = 0.2f; return; }
            stepT -= Time.deltaTime;
            if (stepT > 0) return;
            bool run = Speed > 4.2f;
            stepT = run ? 0.29f : Crouched ? 0.62f : 0.46f;
            Sfx.Play("step", run ? 0.5f : Crouched ? 0.07f : 0.2f, Random.Range(0.85f, 1.15f));
            float radius = run ? 10f : Crouched ? 0 : 3f;
            if (radius > 0 && Exposure > 0) Enemy.Noise(transform.position, radius, false);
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
