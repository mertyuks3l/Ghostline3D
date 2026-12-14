using UnityEngine;

namespace Ghostline
{
    public class LaserGate : MonoBehaviour
    {
        public GameObject beams;
        public float damage = 18;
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
            p.Health.Hurt(damage, transform.position);
            Wren.Warn("laser_1");                 // this explains the alarm better than "they have seen you"
            if (Alarm.I.level != Alarm.Level.Combat) GameManager.I.timesSeen++;
            Alarm.I.Sighted(p.transform.position);
        }
    }
}
