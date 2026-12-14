using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

namespace Ghostline
{
    /// Steers the Cinemachine cameras: over the shoulder while playing, the lens of a hijacked security camera,
    /// and the slow drift behind the title. Cinemachine keeps the shoulder camera out of walls.
    [RequireComponent(typeof(Camera), typeof(CinemachineBrain)), DefaultExecutionOrder(-10)]     // before the brain places the real camera
    public class PlayerCamera : MonoBehaviour
    {
        public float distance = 3.1f, shoulder = 0.5f, fov = 60;
        public Transform pivot;                                  // the shoulder camera follows and looks along this
        public CinemachineCamera shoulderCam, lensCam, titleCam;
        public CinemachineThirdPersonFollow follow;
        public CinemachineImpulseSource impulse;

        public Camera Cam { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = 12;

        float height = 1.55f;
        CinemachineCamera live;
        Renderer[] body;
        bool hidden;

        void Awake() => Cam = GetComponent<Camera>();

        /// Look this way at once, without gliding over from where the camera was.
        public void Snap(float yaw)
        {
            Yaw = yaw; Pitch = 12;
            shoulderCam.PreviousStateIsValid = false;
        }

        /// Point the view at a world position. Used by playtests.
        public void Aim(Vector3 at)
        {
            var e = Quaternion.LookRotation(at - transform.position).eulerAngles;
            Yaw = e.y; Pitch = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -50, 68);
        }

        public void Shake(float metres) => impulse.GenerateImpulseWithVelocity(Random.onUnitSphere * metres);

        /// Cinemachine shows the camera with the highest priority.
        void Show(CinemachineCamera c)
        {
            if (live == c) return;
            live = c;
            foreach (var x in new[] { shoulderCam, lensCam, titleCam }) x.Priority = x == c ? 10 : 0;
        }

        void LateUpdate()
        {
            var gm = GameManager.I;
            if (gm.phase == GameManager.Phase.Title) { Title(gm.titleView); return; }

            Vector2 look = gm.Playing ? GameInput.Look : Vector2.zero;
            var hijacked = HackSystem.I.Hijack;
            if (hijacked) Lens(hijacked, look); else Shoulder(gm.player, look);
        }

        void Title(Transform view)
        {
            Show(titleCam);
            float t = Time.unscaledTime;
            titleCam.transform.SetPositionAndRotation(
                view.position + new Vector3(Mathf.Sin(t * 0.11f) * 1.2f, Mathf.Sin(t * 0.17f) * 0.3f, 0),
                view.rotation * Quaternion.Euler(Mathf.Sin(t * 0.13f), Mathf.Sin(t * 0.09f) * 2.5f, 0));
        }

        void Lens(SecurityCam c, Vector2 look)
        {
            Show(lensCam);
            c.Steer(look);
            lensCam.transform.SetPositionAndRotation(c.Lens.position, c.Lens.rotation);
            SetHidden(false);
        }

        void Shoulder(Player p, Vector2 look)
        {
            Show(shoulderCam);
            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, -50, 68);
            float dt = Time.deltaTime;

            height = Mathf.Lerp(height, p.Crouched ? (p.rig.low ? 0.75f : 1.05f) : 1.55f, 1 - Mathf.Exp(-dt * 9));
            pivot.SetPositionAndRotation(p.transform.position + Vector3.up * height, Quaternion.Euler(Pitch, Yaw, 0));

            bool tight = p.rig.low;                              // crawling through a vent: close in, straight behind
            float ease = 1 - Mathf.Exp(-dt * 8);
            follow.CameraDistance = Mathf.Lerp(follow.CameraDistance, tight ? 1.1f : distance, ease);
            follow.ShoulderOffset = new Vector3(Mathf.Lerp(follow.ShoulderOffset.x, tight ? 0.05f : shoulder, ease), 0, 0);
            shoulderCam.Lens.FieldOfView = Mathf.Lerp(shoulderCam.Lens.FieldOfView, fov + (p.Running ? 7 : 0), dt * 6);

            SetHidden((transform.position - pivot.position).sqrMagnitude < 0.7f * 0.7f);
        }

        /// With its back to a wall the camera ends up inside the player: keep only the shadow.
        void SetHidden(bool on)
        {
            if (on == hidden) return;
            hidden = on;
            body ??= GameManager.I.player.rig.GetComponentsInChildren<Renderer>();
            foreach (var r in body) r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
