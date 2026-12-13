using UnityEngine;

namespace Ghostline
{
    /// Sweeping camera. Seen too long and it raises the alarm. Loop it, or climb inside and look through it.
    public class SecurityCam : Hackable
    {
        public Transform head, lens;
        public VisionCone cone;
        public float sweep = 48, period = 9, viewDistance = 11, viewAngle = 46, pitch = 26, noticeSpeed = 0.55f, loopTime = 25;
        public float suspicion;

        float loopUntil, steerYaw, steerPitch, t;
        Quaternion rest;

        public Transform Lens => lens;
        public bool Looped => Time.time < loopUntil;
        public override Vector3 Anchor => head.position;
        public override string Status => Looped ? "Feed looped " + Mathf.CeilToInt(loopUntil - Time.time) + "s" : "Live";

        void Awake()
        {
            title = "Security camera";
            rest = head.localRotation;
            t = Random.value * period;
            Add("Loop the feed", 2, () => { loopUntil = Time.time + loopTime; suspicion = 0; }, () => Looped ? "Already looped" : null);
            Add("Hijack view", 1, () => { steerYaw = 0; steerPitch = pitch; HackSystem.I.EnterCamera(this); });
        }

        public void Steer(Vector2 look)
        {
            steerYaw = Mathf.Clamp(steerYaw + look.x, -80, 80);
            steerPitch = Mathf.Clamp(steerPitch - look.y, -12, 72);
            head.localRotation = rest * Quaternion.Euler(steerPitch, steerYaw, 0);
        }

        /// Point a hijacked camera at a world position. Used by playtests.
        public void AimAt(Vector3 p)
        {
            var local = (Quaternion.Inverse(head.parent.rotation * rest) * Quaternion.LookRotation(p - head.position)).eulerAngles;
            steerYaw = Mathf.Clamp(Mathf.DeltaAngle(0, local.y), -80, 80);
            steerPitch = Mathf.Clamp(Mathf.DeltaAngle(0, local.x), -12, 72);
        }

        void Update()
        {
            bool mine = HackSystem.I.Hijack == this;
            bool blind = mine || Looped;
            cone.gameObject.SetActive(!mine);
            if (!mine)
            {
                if (!Looped) t += Time.deltaTime;
                float w = Mathf.Clamp(Mathf.Sin(t / period * Mathf.PI * 2) * 1.5f, -1, 1);   // dwell at both ends
                Quaternion goal = rest * Quaternion.Euler(Looped ? 55 : pitch, w * sweep, 0);
                head.localRotation = Quaternion.Slerp(head.localRotation, goal, Time.deltaTime * 4);
            }

            var gm = GameManager.I;
            bool seen = !blind && gm.Live && Sees(gm.player);
            suspicion = Mathf.Clamp01(suspicion + Time.deltaTime * (seen ? noticeSpeed * gm.player.Exposure * Alarm.I.Wary : -0.5f));
            cone.Set(viewDistance, viewAngle, blind ? VisionCone.Off : seen ? VisionCone.Hot : VisionCone.Calm);
            if (suspicion < 1) return;
            if (Alarm.I.level != Alarm.Level.Combat) gm.timesSeen++;
            Alarm.I.Sighted(gm.player.transform.position);
        }

        bool Sees(Player p)
        {
            if (p.unseen) return false;
            Vector3 to = p.Chest - head.position;
            Vector3 flat = new(to.x, 0, to.z), f = head.forward; f.y = 0;
            if (flat.magnitude > viewDistance || Vector3.Angle(f, flat) > viewAngle / 2) return false;
            return !Physics.Linecast(head.position, p.Chest, Layers.Sight);
        }
    }
}
