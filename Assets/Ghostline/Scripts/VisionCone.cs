using UnityEngine;

namespace Ghostline
{
    /// Floor-projected view fan, clipped by walls, so the player can always read who sees what.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public class VisionCone : MonoBehaviour
    {
        public static readonly Color Off = new(0, 0, 0, 0), Calm = new(0.25f, 0.8f, 1f, 0.2f), Warm = new(1f, 0.62f, 0.1f, 0.34f), Hot = new(1f, 0.12f, 0.2f, 0.45f);
        const int Rays = 30;

        public Transform source;        // whose forward and position to use
        public float rayHeight = 1.0f;

        Mesh mesh;
        readonly Vector3[] v = new Vector3[Rays * 2 + 2];
        readonly Color[] col = new Color[Rays * 2 + 2];
        float dist = 10, angle = 80;
        Color goal, now;
        int tick;

        void Awake()
        {
            mesh = new Mesh { name = "Cone" };
            mesh.MarkDynamic();
            var tri = new int[Rays * 6];
            for (int i = 0; i < Rays; i++)
            {
                int a = i * 2, b = a + 1, c = a + 2, d = a + 3, k = i * 6;
                tri[k] = a; tri[k + 1] = b; tri[k + 2] = d; tri[k + 3] = a; tri[k + 4] = d; tri[k + 5] = c;
            }
            mesh.vertices = v; mesh.colors = col; mesh.triangles = tri;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 60);
            GetComponent<MeshFilter>().sharedMesh = mesh;
            tick = Random.Range(0, 3);
        }

        public void Set(float distance, float degrees, Color c) { dist = distance; angle = degrees; goal = c; }

        void LateUpdate()
        {
            now = Color.Lerp(now, goal, Time.deltaTime * 8);
            float floor = GameManager.I.Map.transform.position.y;
            Vector3 f = source.forward; f.y = 0;
            if (f.sqrMagnitude < 0.001f) return;
            transform.SetPositionAndRotation(new Vector3(source.position.x, floor + 0.05f, source.position.z), Quaternion.LookRotation(f));
            if (++tick % 3 != 0) return;
            Vector3 eye = new(source.position.x, floor + rayHeight, source.position.z);
            for (int i = 0; i <= Rays; i++)
            {
                float a = (i / (float)Rays - 0.5f) * angle * Mathf.Deg2Rad;
                Vector3 dir = new(Mathf.Sin(a), 0, Mathf.Cos(a));
                float d = Physics.Raycast(eye, transform.rotation * dir, out var hit, dist, Layers.Sight) ? hit.distance : dist;
                v[i * 2] = dir * Mathf.Min(0.35f, d); v[i * 2 + 1] = dir * d;
                col[i * 2] = now;
                col[i * 2 + 1] = new Color(now.r, now.g, now.b, now.a * Mathf.Lerp(1, 0.12f, d / dist));
            }
            mesh.vertices = v; mesh.colors = col;
        }
    }
}
