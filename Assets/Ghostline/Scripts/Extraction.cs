using UnityEngine;

namespace Ghostline
{
    public class Extraction : MonoBehaviour, IInteract
    {
        static Extraction current;
        public Vector3 Point => transform.position;
        public float Range => 4.2f;

        void OnEnable() { current = this; Interactables.All.Add(this); }
        void OnDisable() { if (current == this) current = null; Interactables.All.Remove(this); }
        public static Vector3? Find() => current ? current.transform.position + Vector3.up * 2.4f : null;

        public string Prompt(out bool ok)
        {
            ok = GameManager.I.targetDown && !Alarm.I.Lockdown;
            if (GameManager.I.targetDown && !ok) return "They won't open up under fire: lose them first";
            return ok ? "Get out of here" : "Extraction craft: target still alive";
        }

        public void Interact() => GameManager.I.Win();
    }
}
