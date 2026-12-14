using UnityEngine;

namespace Ghostline
{
    /// Wren on the other end of the line: a small set far below the tower with its own camera.
    /// The HUD shows what that camera sees. It only renders while she is on the call.
    public class WrenFeed : MonoBehaviour
    {
        public static WrenFeed I;

        /// How loud her recorded voice is right now, 0..1. Below zero means there is no recording,
        /// and her mouth follows the subtitle text instead.
        public static float Voice = -1;

        public Camera cam;
        public Transform model;
        public RenderTexture Picture { get; private set; }

        Transform torso, head, mouth, lip, lids;
        Quaternion torso0, head0;
        Vector3 mouth0, lip0, lids0;
        int mouthUp, lidsUp;
        float open, blink, nextBlink, nod, seed;
        Vector2 look, lookGoal; float nextLook;
        string line = ""; float said;
        bool live; float due;

        void Awake()
        {
            I = this; Voice = -1;
            Picture = new RenderTexture(384, 384, 24) { name = "Wren feed", antiAliasing = 2 };
            cam.targetTexture = Picture; cam.enabled = false;
            Transform F(string n) { foreach (var t in model.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t; return null; }
            torso = F("Torso"); head = F("Head"); mouth = F("Mouth"); lip = F("Lip"); lids = F("Lids");
            torso0 = torso.rotation; head0 = Quaternion.Inverse(torso.rotation) * head.rotation;
            mouth0 = mouth.localScale; lids0 = lids.localScale; lip0 = lip.localPosition;
            mouthUp = UpAxis(mouth); lidsUp = UpAxis(lids);
            seed = Random.value * 50; nextBlink = 1.5f;
        }

        void OnDestroy() { if (Picture) Picture.Release(); if (I == this) I = null; }

        /// Which local axis points up; imported parts do not all agree.
        static int UpAxis(Transform t)
        {
            Vector3 u = t.InverseTransformDirection(Vector3.up);
            return Mathf.Abs(u.x) > 0.7f ? 0 : Mathf.Abs(u.y) > 0.7f ? 1 : 2;
        }

        static void Squash(Transform t, Vector3 rest, int axis, float k) { rest[axis] *= k; t.localScale = rest; }

        public void Say(string text) { line = text; said = 0; nod = 1; }

        public void OnAir(bool on) { if (on && !live) due = 0; live = on; if (!on) cam.enabled = false; }

        void LateUpdate()
        {
            if (!live) return;
            // filmed at 24 frames a second: cheaper, and it looks like a video call
            due -= Time.unscaledDeltaTime;
            cam.enabled = due <= 0;
            if (due <= 0) due = Mathf.Max(due + 1 / 24f, 0);
            float dt = Time.deltaTime, t = Time.time + seed;

            // mouth: the recording if there is one, otherwise open on vowels and shut on spaces
            said += dt * 17;
            float want = 0;
            if (Voice >= 0) want = Mathf.Clamp01(Voice);
            else if (said < line.Length)
            {
                char c = char.ToLowerInvariant(line[(int)said]);
                want = "ao".IndexOf(c) >= 0 ? 1 : "eiu".IndexOf(c) >= 0 ? 0.7f : "mbp ,.".IndexOf(c) >= 0 ? 0 : 0.3f;
            }
            open = Mathf.Lerp(open, want, 1 - Mathf.Exp(-dt * 22));
            Squash(mouth, mouth0, mouthUp, 0.12f + open * 1.15f);
            lip.localPosition = lip0 + lip.parent.InverseTransformVector(Vector3.down * (open * 0.0125f));

            nextBlink -= dt;
            if (nextBlink < 0) { nextBlink = Random.Range(1.6f, 4.8f); blink = 1; }
            blink = Mathf.MoveTowards(blink, 0, dt * 6.5f);
            Squash(lids, lids0, lidsUp, Mathf.Max(0.02f, Mathf.Sin(blink * Mathf.PI)));

            // she glances at other screens between phrases and leans in when a line starts
            nextLook -= dt;
            if (nextLook < 0) { nextLook = Random.Range(0.9f, 2.6f); lookGoal = Random.value < 0.6f ? Vector2.zero : new Vector2(Random.Range(-9f, 12f), Random.Range(-3f, 5f)); }
            look = Vector2.Lerp(look, lookGoal, 1 - Mathf.Exp(-dt * 6));
            nod = Mathf.MoveTowards(nod, 0, dt * 1.6f);
            float yaw = look.x + (Mathf.PerlinNoise(t * 0.5f, 3) - 0.5f) * 7, pitch = look.y + open * 2.2f + Mathf.Sin(nod * Mathf.PI) * 5 + (Mathf.PerlinNoise(7, t * 0.6f) - 0.5f) * 4;
            torso.rotation = Quaternion.Euler(Mathf.Sin(t * 1.3f) * 0.5f, 17 + (Mathf.PerlinNoise(t * 0.25f, 9) - 0.5f) * 5, 0) * torso0;
            head.rotation = Quaternion.Euler(pitch, yaw - 13, (Mathf.PerlinNoise(t * 0.4f, 20) - 0.5f) * 7) * torso.rotation * head0;
        }
    }

    /// The call window: picture, scan lines, and a burst of interference whenever the line opens or closes.
    public class CallWindow : UnityEngine.UIElements.VisualElement
    {
        readonly UnityEngine.UIElements.VisualElement picture, ghost, over;
        float open, glitch, clock;
        bool wasOn;

        public CallWindow()
        {
            UnityEngine.UIElements.VisualElement Layer(string cls) { var e = new UnityEngine.UIElements.VisualElement { pickingMode = UnityEngine.UIElements.PickingMode.Ignore }; e.AddToClassList(cls); Add(e); return e; }
            pickingMode = UnityEngine.UIElements.PickingMode.Ignore;
            picture = Layer("call-picture"); ghost = Layer("call-ghost"); over = Layer("call-over");
            over.generateVisualContent += Draw;
            style.display = UnityEngine.UIElements.DisplayStyle.None;
        }

        /// Returns how far the window is open, 0..1.
        public float Step(bool on, float dt)
        {
            var feed = WrenFeed.I;
            if (!feed) return 0;
            if (on != wasOn) { wasOn = on; glitch = 1; if (on) Sfx.Play("visionOn", 0.25f); }
            open = Mathf.MoveTowards(open, on ? 1 : 0, dt * 4.5f);
            glitch = Mathf.MoveTowards(glitch, 0, dt * 2.2f);
            if (open >= 1 && glitch <= 0 && Random.value < dt * (0.12f + Wren.I.Trouble * 2.4f)) glitch = 0.35f + Wren.I.Trouble * 0.5f;      // the line is never quite clean
            feed.OnAir(open > 0);
            style.display = open > 0 ? UnityEngine.UIElements.DisplayStyle.Flex : UnityEngine.UIElements.DisplayStyle.None;
            if (open <= 0) return 0;
            if (picture.style.backgroundImage.keyword != UnityEngine.UIElements.StyleKeyword.Undefined || picture.style.backgroundImage.value.renderTexture != feed.Picture)
                picture.style.backgroundImage = ghost.style.backgroundImage = UnityEngine.UIElements.Background.FromRenderTexture(feed.Picture);

            // a line first, then the picture unfolds from it
            style.scale = new Vector2(Mathf.SmoothStep(0, 1, open * 2.2f), Mathf.Lerp(0.02f, 1, Mathf.SmoothStep(0, 1, open * 1.8f - 0.8f)));
            clock += dt;
            float j = glitch > 0 ? (Mathf.PerlinNoise(clock * 31, 0) - 0.5f) * 34 * glitch : 0;
            picture.style.translate = new UnityEngine.UIElements.Translate(j * 0.3f, 0);
            ghost.style.translate = new UnityEngine.UIElements.Translate(-j, 0);
            ghost.style.opacity = glitch * 0.6f;
            over.MarkDirtyRepaint();
            return open;
        }

        void Draw(UnityEngine.UIElements.MeshGenerationContext ctx)
        {
            var p = ctx.painter2D; var r = over.contentRect;
            void Bar(float y, float h, Color c) { p.fillColor = c; p.BeginPath(); p.MoveTo(new Vector2(0, y)); p.LineTo(new Vector2(r.width, y)); p.LineTo(new Vector2(r.width, y + h)); p.LineTo(new Vector2(0, y + h)); p.ClosePath(); p.Fill(); }
            for (float y = 1; y < r.height; y += 4) Bar(y, 1.1f, new Color(0, 0.02f, 0.05f, 0.26f));
            Bar(Mathf.Repeat(clock * 46, r.height + 60) - 40, 22, new Color(1, 0.75f, 0.4f, 0.045f));
            if (glitch <= 0) return;
            for (int i = 0; i < 5; i++)
            {
                float n = Mathf.PerlinNoise(i * 7.3f, Mathf.Floor(clock * 24) * 0.77f);
                Bar(Mathf.Repeat(n * 3.1f, 1) * r.height, 2 + n * 12 * glitch, i % 2 == 0 ? new Color(1, 0.69f, 0.18f, 0.5f * glitch) : new Color(0.9f, 0.1f, 0.2f, 0.45f * glitch));
            }
        }
    }
}
