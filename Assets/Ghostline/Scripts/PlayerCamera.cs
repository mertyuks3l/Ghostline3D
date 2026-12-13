using UnityEngine;
using UnityEngine.Rendering;

namespace Ghostline
{
    /// Over-the-shoulder camera that keeps out of walls, and rides along in hijacked security cameras.
    [RequireComponent(typeof(Camera))]
    public class PlayerCamera : MonoBehaviour
    {
        public float distance = 3.1f, shoulder = 0.5f;
        public Camera Cam { get; private set; }
        public float Yaw { get; private set; }
        public float Pitch { get; private set; } = 12;

        float dist, height = 1.55f, shake;
        Renderer[] body;
        bool hidden;

        void Awake() { Cam = GetComponent<Camera>(); dist = distance; }

        public void Snap(float yaw) { Yaw = yaw; Pitch = 12; dist = distance; }
        /// Point the view at a world position. Used by playtests.
        public void Aim(Vector3 at)
        {
            var e = Quaternion.LookRotation(at - transform.position).eulerAngles;
            Yaw = e.y; Pitch = Mathf.Clamp(Mathf.DeltaAngle(0, e.x), -50, 68);
        }
        public void Shake(float a) => shake = Mathf.Max(shake, a);

        void LateUpdate()
        {
            var gm = GameManager.I;
            if (gm.phase == GameManager.Phase.Title)
            {
                float t = Time.unscaledTime;
                transform.SetPositionAndRotation(
                    gm.titleView.position + new Vector3(Mathf.Sin(t * 0.11f) * 1.2f, Mathf.Sin(t * 0.17f) * 0.3f, 0),
                    gm.titleView.rotation * Quaternion.Euler(Mathf.Sin(t * 0.13f), Mathf.Sin(t * 0.09f) * 2.5f, 0));
                Cam.fieldOfView = 58;
                return;
            }

            Vector2 look = gm.Playing ? GameInput.Look : Vector2.zero;
            var hj = HackSystem.I.Hijack;
            if (hj)
            {
                hj.Steer(look);
                transform.SetPositionAndRotation(hj.Lens.position, hj.Lens.rotation);
                Cam.fieldOfView = 72;
                SetHidden(false);
                return;
            }

            Yaw += look.x;
            Pitch = Mathf.Clamp(Pitch - look.y, -50, 68);
            var p = gm.player;
            float sprint = Mathf.InverseLerp(4, 5.6f, p.Speed);
            Cam.fieldOfView = Mathf.Lerp(Cam.fieldOfView, 60 + sprint * 7, Time.deltaTime * 6);
            height = Mathf.Lerp(height, p.Crouched ? (p.rig.low ? 0.75f : 1.05f) : 1.55f, 1 - Mathf.Exp(-Time.deltaTime * 9));

            var rot = Quaternion.Euler(Pitch, Yaw, 0);
            Vector3 pivot = p.transform.position + Vector3.up * height;
            Vector3 side = rot * Vector3.right * (p.rig.low ? 0.05f : shoulder);
            if (Physics.SphereCast(pivot, 0.18f, side.normalized, out var sh, side.magnitude, Layers.CameraBlock))
                side = side.normalized * Mathf.Max(0, sh.distance - 0.02f);
            pivot += side;
            float want = p.rig.low ? 1.1f : distance;
            if (Physics.SphereCast(pivot, 0.2f, rot * Vector3.back, out var hit, want, Layers.CameraBlock)) want = hit.distance;
            dist = want < dist ? want : Mathf.Lerp(dist, want, Time.deltaTime * 5);
            shake = Mathf.MoveTowards(shake, 0, Time.deltaTime * 0.5f);
            transform.SetPositionAndRotation(pivot + rot * Vector3.back * dist + Random.insideUnitSphere * shake, rot);
            SetHidden(dist < 0.7f);
        }

        void SetHidden(bool on)
        {
            if (on == hidden) return;
            hidden = on;
            body ??= GameManager.I.player.rig.GetComponentsInChildren<Renderer>();
            foreach (var r in body) r.shadowCastingMode = on ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
        }
    }
}
