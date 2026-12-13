using UnityEngine;

namespace Ghostline
{
    /// Streams of flying cars between the city blocks. Pure scenery.
    public class SkyTraffic : MonoBehaviour
    {
        public Transform[] cars;
        public Vector3[] from, to;
        public float[] speed;
        float[] t;

        void Start() { t = new float[cars.Length]; for (int i = 0; i < t.Length; i++) t[i] = Random.value; }

        void Update()
        {
            for (int i = 0; i < cars.Length; i++)
            {
                t[i] = Mathf.Repeat(t[i] + speed[i] * Time.deltaTime / Vector3.Distance(from[i], to[i]), 1);
                cars[i].SetPositionAndRotation(Vector3.Lerp(from[i], to[i], t[i]), Quaternion.LookRotation(to[i] - from[i]));
            }
        }
    }
}
