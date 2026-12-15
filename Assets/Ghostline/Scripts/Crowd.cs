using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// The audience. Hundreds of people would be slow as objects of their own, so this one script works out where everybody is
    /// and the graphics card draws all the people who look alike in one go (GPU instancing).
    /// They are only for the eye: hiding behind them works because of the plain boxes TowerBuilder puts in the same places.
    public class Crowd : MonoBehaviour
    {
        [Serializable] public struct Look { public Mesh mesh; public Material[] materials; public Matrix4x4 fix; }
        [Serializable] public struct Person { public Vector3 pos; public float yaw, size, phase; public int look; }

        public Look[] looks;
        public Person[] people;
        [Tooltip("How high they jump while it is loud, in metres")] public float jump = 0.16f;
        [Tooltip("How far they lean from side to side, in degrees")] public float lean = 5;

        Matrix4x4[][] places;       // one list per look
        int[] count;
        float energy, glow = 1;
        readonly List<(Material copy, Color colour)> lit = new();
        static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        void Awake()
        {
            places = new Matrix4x4[looks.Length][]; count = new int[looks.Length];
            foreach (var p in people) count[p.look]++;
            for (int i = 0; i < looks.Length; i++) places[i] = new Matrix4x4[count[i]];

            // glow sticks, phones and implants share their glowing materials with the neon of the building, so the crowd gets copies it can dim
            var copies = new Dictionary<Material, Material>();
            foreach (var l in looks)
                for (int s = 0; s < l.materials.Length; s++)
                {
                    var m = l.materials[s];
                    if (!m || !m.IsKeywordEnabled("_EMISSION")) continue;
                    if (!copies.TryGetValue(m, out var c)) { copies[m] = c = new Material(m); lit.Add((c, m.GetColor(Emission))); }
                    l.materials[s] = c;
                }
        }

        void Update()
        {
            var gm = GameManager.I;
            bool over = gm.targetDown;                                          // she is dead: nobody dances any more
            energy = Mathf.MoveTowards(energy, over ? 0 : Concert.I.Loud ? 1 : 0.12f, Time.deltaTime * 0.7f);
            float beat = Concert.I.Beat, sway = over ? 0 : lean;
            if (glow > 0.15f && over)                                           // and the lights in their hands go out, one second at a time
            {
                glow = Mathf.MoveTowards(glow, 0.15f, Time.deltaTime * 0.6f);
                foreach (var (m, c) in lit) m.SetColor(Emission, c * glow);
            }

            Array.Clear(count, 0, count.Length);
            Vector3 root = transform.position;
            foreach (var p in people)
            {
                float up = Mathf.Abs(Mathf.Sin((beat + p.phase * 0.18f) * Mathf.PI)) * jump * energy * (0.4f + p.phase);      // everyone a little early or late
                float side = Mathf.Sin((beat * 0.25f + p.phase * 0.25f) * Mathf.PI * 2) * sway;
                var turn = Quaternion.Euler(0, p.yaw, side);
                places[p.look][count[p.look]++] = Matrix4x4.TRS(root + p.pos + Vector3.up * up, turn, Vector3.one * p.size) * looks[p.look].fix;
            }

            for (int i = 0; i < looks.Length; i++)
                for (int s = 0; s < looks[i].materials.Length && count[i] > 0; s++)
                    Graphics.RenderMeshInstanced(new RenderParams(looks[i].materials[s]) { receiveShadows = true, worldBounds = new Bounds(root + new Vector3(26, 4, 8), new Vector3(60, 14, 24)) },
                        looks[i].mesh, s, places[i], count[i]);
        }
    }
}
