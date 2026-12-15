using UnityEngine;

namespace Ghostline
{
    /// The player's real weapon: aim at a device, spend RAM, run an exploit. Hijacked cameras
    /// become the new point of view, so hacks can be chained through walls the player never passes.
    public class HackSystem : MonoBehaviour
    {
        public static HackSystem I;
        public const string NoRam = "Not enough RAM", TooFast = "Too fast: walk to upload", Cut = "Upload lost: you ran", SeenHacking = "Seen hacking: they know it was you";

        public int maxRam = 10;
        public float ram = 10, regen = 0.65f, range = 26, upload = 0.55f;
        [System.NonSerialized] public bool freeHacks;     // debug menu switch
        [Tooltip("A hack only uploads while you walk, crouch or stand: running stops it")] public bool walkToHack = true;

        public Hackable Target { get; private set; }
        public SecurityCam Hijack { get; private set; }
        public bool Hijacked => Hijack;
        public bool Vision { get; private set; }
        public float Uploading { get; private set; }     // 0..1 while an exploit is in flight
        public int UploadIndex { get; private set; } = -1;

        Hackable uploadTarget;
        float deniedT;
        Camera cam;

        void Awake() { I = this; ram = maxRam; }

        // What the HUD was last told, so it only hears about changes.
        Hackable toldTarget; int toldRam = -1, toldMax;
        bool toldVision, toldHijack;

        void LateUpdate()
        {
            int chips = Mathf.FloorToInt(ram + 0.001f);
            if (chips != toldRam || maxRam != toldMax) GameEvents.RaiseRam(toldRam = chips, toldMax = maxRam);
            if (Target != toldTarget) GameEvents.RaiseAim(toldTarget = Target);
            if (Vision != toldVision || Hijacked != toldHijack) GameEvents.RaiseView(toldVision = Vision, toldHijack = Hijacked);
        }

        public Vector3 Eye => Hijack ? Hijack.Lens.position + Hijack.Lens.forward * 0.2f : GameManager.I.player.HeadPos;

        void Update()
        {
            var gm = GameManager.I;
            if (!cam) cam = gm.cam.Cam;
            if (!gm.Live) { Target = null; return; }
            ram = freeHacks ? maxRam : Mathf.Min(maxRam, ram + regen * Time.deltaTime);
            if (deniedT > 0 && (deniedT -= Time.deltaTime) <= 0) GameEvents.RaiseDenied(null);
            if (!gm.Playing) { Target = null; return; }

            if (GameInput.Down(GameInput.Key.Vision)) { Vision = !Vision; Sfx.Play(Vision ? "visionOn" : "visionOff", 0.4f); if (Vision) Wren.Tip("vision_1"); }
            if (Hijack && GameInput.Down(GameInput.Key.Interact)) { ExitCamera(); return; }

            if (uploadTarget) RunUpload();
            else
            {
                Target = Pick();
                if (Target)
                    for (int i = 0; i < Target.options.Count && i < 3; i++)
                        if (GameInput.Down(GameInput.Key.Hack1 + i)) { Begin(Target, i); break; }
            }

            // Anything seen in network vision stays tagged on the map.
            if (Vision || Hijack)
                foreach (var h in Hackable.All)
                    if (h is Enemy e && !e.tagged && OnScreen(e.Anchor, out _) && Clear(e)) e.tagged = true;
        }

        public bool CanPay(HackOption o) => freeHacks || ram >= o.cost;

        public void Begin(Hackable t, int i)
        {
            var o = t.options[i];
            string why = o.blocked();
            if (why == null && Rushing) why = TooFast;
            if (why == null && !CanPay(o)) why = NoRam;
            if (why != null) { Deny(why); return; }
            if (!freeHacks) ram -= o.cost;
            uploadTarget = t; UploadIndex = i; Uploading = 0;
            Sfx.Play("hack", 0.5f);
        }

        void RunUpload()
        {
            // Left the floor before it finished: a switched-off enemy can not be hacked.
            if (!uploadTarget.isActiveAndEnabled) { uploadTarget = null; Target = null; UploadIndex = -1; Uploading = 0; return; }
            Target = uploadTarget;
            if (Rushing)                                                   // ran off before it finished: the chips come back, the time does not
            {
                if (!freeHacks) ram = Mathf.Min(maxRam, ram + uploadTarget.options[UploadIndex].cost);
                uploadTarget = null; UploadIndex = -1; Uploading = 0;
                Deny(Cut);
                return;
            }
            Uploading += Time.deltaTime / upload;
            if (Uploading < 1) return;
            var o = uploadTarget.options[UploadIndex];
            uploadTarget = null; UploadIndex = -1; Uploading = 0;
            Sfx.Play("hackDone", 0.6f);
            o.run();
            Blame();
        }

        /// A hack needs a steady hand: none while running. From a hijacked camera Ghost is not moving at all.
        bool Rushing => walkToHack && !Hijack && GameManager.I.player.Running;

        /// Anyone who watched Ghost do it knows the lights or the door did not fail by themselves.
        public void Blame()
        {
            bool seen = false;
            foreach (var e in Enemy.Active) seen |= e.SawHack();
            if (seen) { GameEvents.RaiseDenied(SeenHacking); deniedT = 2.4f; }
        }

        void Deny(string why) { GameEvents.RaiseDenied(why); deniedT = 1.6f; Sfx.Play("deny", 0.5f); }

        bool OnScreen(Vector3 p, out Vector2 offset)
        {
            Vector3 v = cam.WorldToViewportPoint(p);
            offset = new Vector2((v.x - 0.5f) * cam.aspect, v.y - 0.5f);
            return v.z > 0 && v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1;
        }

        Hackable Pick()
        {
            Hackable best = null;
            float score = 0.2f;      // radius around the crosshair, in screen heights
            foreach (var h in Hackable.All)
            {
                if (!h.Targetable || h == Hijack) continue;
                if ((h.Anchor - Eye).sqrMagnitude > range * range) continue;
                if (!OnScreen(h.Anchor, out var off) || off.magnitude >= score || !Clear(h)) continue;
                score = off.magnitude; best = h;
            }
            return best;
        }

        /// Line of sight from the player's head or from the live camera, whichever sees it.
        bool Clear(Hackable h) => Ray(Eye, h) || (!Hijack && Ray(cam.transform.position, h));

        static bool Ray(Vector3 from, Hackable h)
        {
            if (!Physics.Linecast(from, h.Anchor, out var hit, Layers.Sight)) return true;
            return hit.transform.IsChildOf(h.transform) || (hit.point - h.Anchor).sqrMagnitude < 0.2f;
        }

        public void EnterCamera(SecurityCam c)
        {
            Hijack = c;
            Sfx.Play("visionOn", 0.6f);
            Wren.Tip("camera_1", "camera_2");
        }

        public void ExitCamera()
        {
            if (!Hijack) return;
            Hijack = null;
            Sfx.Play("visionOff", 0.6f);
        }
    }
}
