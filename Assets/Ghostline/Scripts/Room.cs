using UnityEngine;

namespace Ghostline
{
    /// A lit area of a floor. Cutting its power makes everyone inside see badly.
    public class Room : MonoBehaviour
    {
        public char id;
        public string label;
        public Light[] lights;
        public Renderer[] lamps;
        public Material lampOff;
        public bool dim;                 // always dark, like the crowd at a concert
        public bool openAir;             // no ceiling

        float darkUntil;
        Material lampOn;
        bool wasDark;

        public bool Dark => dim || PowerCut;
        bool PowerCut => Time.time < darkUntil;

        public void CutPower(float seconds) => darkUntil = Time.time + seconds;

        void Update()
        {
            if (PowerCut == wasDark) return;
            wasDark = PowerCut;
            foreach (var l in lights) if (l) l.enabled = !wasDark;
            foreach (var r in lamps)
            {
                if (!r) continue;
                var m = r.sharedMaterials;
                int i = m.Length - 1;                 // the tube is the last material slot
                if (wasDark) { lampOn = lampOn ? lampOn : m[i]; m[i] = lampOff; } else if (lampOn) m[i] = lampOn;
                r.sharedMaterials = m;
            }
        }
    }
}
