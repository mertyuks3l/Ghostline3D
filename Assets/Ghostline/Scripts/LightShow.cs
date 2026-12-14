using System;
using UnityEngine;

namespace Ghostline
{
    /// Moves the lamps above the stage and the crowd in time with the music. Loud: they sweep and change colour every eight beats.
    /// Quiet: they all turn slowly towards the singer. It is decoration: how well the guards see does not depend on it.
    public class LightShow : MonoBehaviour
    {
        [Serializable] public struct Lamp { public Transform head; public Renderer beam; public Light spot; }

        public Lamp[] lamps;
        public Transform star;                  // where the singer stands
        public Color[] colours = { Color.magenta, Color.blue };
        public float beamStrength = 0.5f, spotStrength = 60;

        static readonly int ShowBeat = Shader.PropertyToID("_ShowBeat"), ShowLoud = Shader.PropertyToID("_ShowLoud"), BeamColour = Shader.PropertyToID("_Color");
        MaterialPropertyBlock block;
        float loud;

        void Awake() => block = new MaterialPropertyBlock();

        void Update()
        {
            var gm = GameManager.I;
            float beat = Concert.I.Beat;
            loud = Mathf.MoveTowards(loud, Concert.I.Loud && !gm.targetDown ? 1 : 0, Time.deltaTime * 0.8f);
            Shader.SetGlobalFloat(ShowBeat, beat);
            Shader.SetGlobalFloat(ShowLoud, loud);

            int part = Mathf.FloorToInt(beat / 8);
            float pulse = Mathf.Lerp(0.75f, 1.15f, Mathf.Pow(1 - Mathf.Repeat(beat, 1), 2));        // soft: a glow on the beat, not a flash
            for (int i = 0; i < lamps.Length; i++)
            {
                var l = lamps[i];
                Vector3 aim = Vector3.Slerp((star.position + Vector3.up * 1.5f - l.head.position).normalized, Sweep(i, part, beat), Mathf.SmoothStep(0, 1, loud));
                l.head.rotation = Quaternion.Slerp(l.head.rotation, Quaternion.FromToRotation(Vector3.down, aim), 1 - Mathf.Exp(-5 * Time.deltaTime));

                Color c = gm.targetDown ? Color.white * 0.5f : Color.Lerp(colours[0], colours[(i + part) % colours.Length], loud) * Mathf.Lerp(0.55f, pulse, loud);
                block.SetColor(BeamColour, c * beamStrength);
                l.beam.SetPropertyBlock(block);
                if (l.spot) { l.spot.color = c; l.spot.intensity = spotStrength * Mathf.Lerp(0.5f, 1, loud); }
            }
        }

        /// Three figures that take turns: crossing waves, a fan that opens and closes, and slow circles.
        static Vector3 Sweep(int i, int part, float beat)
        {
            float side = i % 2 == 0 ? 1 : -1, t = beat * Mathf.PI / 8;
            return (part % 3) switch
            {
                0 => new Vector3(Mathf.Sin(t * 2 + i * 0.5f) * 0.8f, -1, -0.5f + 0.4f * Mathf.Cos(t + i)),
                1 => new Vector3((i % 8 - 3.5f) * 0.28f * Mathf.Sin(t), -1, -0.7f),
                _ => new Vector3(Mathf.Sin(t + i) * 0.7f * side, -1, Mathf.Cos(t + i) * 0.7f)
            };
        }
    }
}
