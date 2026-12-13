using UnityEngine;

namespace Ghostline
{
    public class Elevator : MonoBehaviour, IInteract
    {
        static Elevator current;
        public int clearance, toFloor;

        public Vector3 Point => transform.position + transform.forward * 0.6f;
        public float Range => 2.1f;

        void OnEnable() { current = this; Interactables.All.Add(this); }
        void OnDisable() { if (current == this) current = null; Interactables.All.Remove(this); }

        public static Vector3? Find() => current ? current.transform.position + Vector3.up * 1.7f : null;

        public string Prompt(out bool ok)
        {
            ok = false;
            if (GameManager.I.clearance < clearance) return "Lift locked: needs clearance " + clearance;
            if (Alarm.I.level == Alarm.Level.Combat) return "Lift locked down: lose them first";
            ok = true;
            return "Ride up";
        }

        public void Interact() => GameManager.I.Travel(toFloor);
    }
}
