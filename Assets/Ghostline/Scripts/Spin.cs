using UnityEngine;

namespace Ghostline
{
    public class Spin : MonoBehaviour
    {
        public Vector3 degreesPerSecond = new(0, 30, 0);
        public float bob;
        Vector3 rest;
        void Awake() => rest = transform.localPosition;
        void Update()
        {
            transform.Rotate(degreesPerSecond * Time.deltaTime, Space.Self);
            if (bob > 0) transform.localPosition = rest + Vector3.up * (Mathf.Sin(Time.time * 1.6f) * bob);
        }
    }
}
