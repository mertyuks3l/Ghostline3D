using UnityEngine;

namespace Ghostline
{
    public class LaserGate : MonoBehaviour
    {
        public GameObject beams;
        float next;

        void Update()
        {
            bool on = !GameManager.I.lasersOff;
            if (beams.activeSelf != on) beams.SetActive(on);
        }

        public void Trip(Player p)
        {
            if (GameManager.I.lasersOff || Time.time < next) return;
            next = Time.time + 1.2f;
            p.Hurt(18, transform.position);
            if (Alarm.I.level != Alarm.Level.Combat) GameManager.I.timesSeen++;
            Alarm.I.Sighted(p.transform.position);
        }
    }
}
