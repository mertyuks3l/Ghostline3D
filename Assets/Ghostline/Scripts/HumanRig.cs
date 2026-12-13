using UnityEngine;

namespace Ghostline
{
    /// Procedural animation for the jointed low-poly people. No clips: every pose is a set of
    /// joint angles that the limbs ease towards.
    public class HumanRig : MonoBehaviour
    {
        public enum Pose { Normal, Sit, Type, Admire, Stunned, Dead }

        public float speed;           // metres per second, set by the owner
        public bool crouch, low;      // low = crawling through a vent
        public float aim;             // 0..1 rifle raised
        public float lookPitch;
        public Pose pose;
        public float seatDrop = 0.36f;

        Transform hips, torso, head, armL, armR, foreL, foreR, legL, legR, shinL, shinR;
        Vector3 hipsBase;
        float phase, drop, fall, kick;
        readonly Vector3[] cur = new Vector3[10];
        Transform[] joints;

        void Awake()
        {
            Transform F(string n) { foreach (var t in GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            hips = F("Hips"); torso = F("Torso"); head = F("Head");
            armL = F("ArmL"); armR = F("ArmR"); foreL = F("ForeL"); foreR = F("ForeR");
            legL = F("LegL"); legR = F("LegR"); shinL = F("ShinL"); shinR = F("ShinR");
            joints = new[] { torso, head, armL, armR, foreL, foreR, legL, legR, shinL, shinR };
            hipsBase = hips.localPosition;
            phase = Random.value * 6;
        }

        public void Recoil() => kick = 1;

        void LateUpdate()
        {
            float dt = Time.deltaTime;
            float run = Mathf.InverseLerp(2.5f, 5.5f, speed);
            phase += dt * (speed < 0.1f ? 1.4f : 3.2f + speed * 1.55f);
            float s = Mathf.Sin(phase), c = Mathf.Cos(phase);
            float stride = speed < 0.1f ? 0 : Mathf.Lerp(26, 48, run) * Mathf.Clamp01(speed / 1.5f);
            kick = Mathf.MoveTowards(kick, 0, dt * 9);

            // x = pitch (negative swings a limb forward), y = yaw, z = roll
            Vector3 T = new(Mathf.Lerp(1.5f, 14, run), s * stride * 0.12f, 0), H = new(lookPitch, 0, 0);
            Vector3 AL = new(s * stride * 0.85f, 0, -5), AR = new(-s * stride * 0.85f, 0, 5);
            Vector3 FL = new(Mathf.Lerp(-12, -75, run), 0, 0), FR = FL;
            Vector3 LL = new(-s * stride, 0, 0), LR = new(s * stride, 0, 0);
            Vector3 SL = new(stride > 0 ? Mathf.Max(0, c) * stride * 1.5f + 4 : 2, 0, 0), SR = new(stride > 0 ? Mathf.Max(0, -c) * stride * 1.5f + 4 : 2, 0, 0);
            float d = stride > 0 ? Mathf.Abs(s) * 0.035f * (1 + run) : Mathf.Sin(phase) * 0.004f;

            if (crouch && pose == Pose.Normal)
            {
                float k = low ? 1.35f : 1f;
                T = new Vector3(low ? 66 : 34, s * stride * 0.1f, 0);
                H = new Vector3((low ? -50 : -24) + lookPitch, 0, 0);
                LL.x = -62 * k - s * stride * 0.65f; LR.x = -62 * k + s * stride * 0.65f;
                SL.x = 112 * k + s * stride * 0.25f; SR.x = 112 * k - s * stride * 0.25f;
                AL = new Vector3(-38 + s * stride * 0.5f, 0, -8); AR = new Vector3(-38 - s * stride * 0.5f, 0, 8);
                FL = FR = new Vector3(-58, 0, 0);
                d = (low ? 0.56f : 0.38f) + Mathf.Abs(s) * stride * 0.0006f;
            }

            switch (pose)
            {
                case Pose.Sit:
                    LL = new Vector3(-84, 0, -5); LR = new Vector3(-84, 0, 5); SL = SR = new Vector3(72, 0, 0);
                    T = new Vector3(-16, 0, 0); H = new Vector3(8, Mathf.Sin(Time.time * 0.6f) * 8, 0);
                    AL = new Vector3(-22, 0, -14); AR = new Vector3(-22, 0, 14); FL = FR = new Vector3(-62, 0, 0); d = seatDrop; break;
                case Pose.Type:
                    AL = new Vector3(-42 + Mathf.Sin(Time.time * 9) * 3, 0, -2); AR = new Vector3(-42 + Mathf.Cos(Time.time * 11) * 3, 0, 2);
                    FL = FR = new Vector3(-48, 0, 0); T = new Vector3(10, 0, 0); H = new Vector3(14, 0, 0); break;
                case Pose.Admire:
                    AL = new Vector3(26, 0, 12); AR = new Vector3(26, 0, -12); FL = new Vector3(-28, 0, 30); FR = new Vector3(-28, 0, -30);
                    H = new Vector3(-22, Mathf.Sin(Time.time * 0.7f) * 10, 0); break;
                case Pose.Stunned:
                    float j = Mathf.PerlinNoise(Time.time * 14, 0) * 16 - 8;
                    T = new Vector3(24 + j, j, 0); H = new Vector3(26, j * 2, j); d = 0.08f;
                    AL = new Vector3(-115 + j, 0, 24); AR = new Vector3(-115 - j, 0, -24); FL = FR = new Vector3(-100, 0, 0); break;
                case Pose.Dead:
                    AL = new Vector3(-30, 0, -70); AR = new Vector3(10, 0, 55); FL = new Vector3(-30, 0, 0); FR = new Vector3(-12, 0, 0);
                    LL = new Vector3(-22, 0, -10); LR = new Vector3(4, 0, 9); SL = new Vector3(34, 0, 0); SR = new Vector3(8, 0, 0);
                    T = new Vector3(-4, 10, 0); H = new Vector3(-12, 34, 0); d = 0; break;
            }

            if (aim > 0 && pose == Pose.Normal)
            {
                AR = Vector3.Lerp(AR, new Vector3(-84 + lookPitch - kick * 9, -6, 0), aim); FR = Vector3.Lerp(FR, new Vector3(-6, 0, 0), aim);
                AL = Vector3.Lerp(AL, new Vector3(-74 + lookPitch - kick * 6, 34, 0), aim); FL = Vector3.Lerp(FL, new Vector3(-22, 0, 0), aim);
            }

            float ease = 1 - Mathf.Exp(-dt * (pose == Pose.Dead ? 7 : speed > 0.1f ? 18 : 10));
            Vector3[] goal = { T, H, AL, AR, FL, FR, LL, LR, SL, SR };
            for (int i = 0; i < joints.Length; i++)
            {
                cur[i] = Vector3.Lerp(cur[i], goal[i], ease);
                joints[i].localRotation = Quaternion.Euler(cur[i]);
            }
            drop = Mathf.Lerp(drop, d, ease);
            fall = Mathf.MoveTowards(fall, pose == Pose.Dead ? 1 : 0, dt * 2.2f);
            float f = fall * fall;
            hips.localPosition = hipsBase - new Vector3(0, drop + f * (hipsBase.y - 0.16f), 0);
            hips.localRotation = Quaternion.Euler(-88 * f, 0, 0);
        }
    }
}
