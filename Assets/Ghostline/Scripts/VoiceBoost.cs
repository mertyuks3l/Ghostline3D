using UnityEngine;

namespace Ghostline
{
    /// Turns a voice up past its recording. Loud peaks are rounded off instead of cracking.
    public class VoiceBoost : MonoBehaviour
    {
        /// How much louder than recorded. Distance and walls take a lot away, so the voices need a head start.
        public float loudness = 2;
        const float Knee = 0.6f;

        void OnAudioFilterRead(float[] data, int channels)
        {
            float gain = loudness;
            for (int i = 0; i < data.Length; i++)
            {
                float x = data[i] * gain, a = Mathf.Abs(x);
                data[i] = a <= Knee ? x : Mathf.Sign(x) * (Knee + (1 - Knee) * (float)System.Math.Tanh((a - Knee) / (1 - Knee)));
            }
        }
    }
}
