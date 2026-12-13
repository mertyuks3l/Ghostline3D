using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// Tracers and sparks, pooled.
    public class Fx : MonoBehaviour
    {
        static Fx I;
        public Material glow;
        public ParticleSystem sparks;

        class Shot { public LineRenderer line; public float life; }
        readonly List<Shot> shots = new();

        void Awake() => I = this;
        public static Material Glow => I.glow;

        public static void Sparks(Vector3 at, int n)
        {
            I.sparks.transform.position = at;
            I.sparks.Emit(n);
        }

        public static void Tracer(Vector3 a, Vector3 b, bool electric)
        {
            Shot s = I.shots.Find(x => x.life <= 0);
            if (s == null)
            {
                var go = new GameObject("Tracer");
                go.transform.SetParent(I.transform);
                s = new Shot { line = go.AddComponent<LineRenderer>() };
                s.line.sharedMaterial = I.glow;
                s.line.numCapVertices = 1;
                I.shots.Add(s);
            }
            s.life = 0.09f;
            s.line.enabled = true;
            s.line.widthMultiplier = electric ? 0.05f : 0.035f;
            s.line.startColor = s.line.endColor = electric ? new Color(0.4f, 0.9f, 1f) : new Color(1f, 0.45f, 0.25f);
            int n = electric ? 7 : 2;
            s.line.positionCount = n;
            for (int i = 0; i < n; i++)
                s.line.SetPosition(i, Vector3.Lerp(a, b, i / (n - 1f)) + (electric && i > 0 && i < n - 1 ? Random.insideUnitSphere * 0.2f : Vector3.zero));
        }

        void Update()
        {
            foreach (var s in shots)
                if (s.life > 0 && (s.life -= Time.deltaTime) <= 0) s.line.enabled = false;
        }
    }
}
