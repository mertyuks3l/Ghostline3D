using UnityEngine;

namespace Ghostline
{
    /// What the player can reach: finds the nearest thing to use, and carries and throws cans.
    public class PlayerHands : MonoBehaviour
    {
        public IInteract Focus { get; private set; }
        public string Prompt { get; private set; }
        public bool PromptOk { get; private set; }
        public Throwable Held { get; private set; }

        Player player;

        void Awake() => player = GetComponent<Player>();

        void Update()
        {
            var gm = GameManager.I;
            bool control = gm.Playing && !HackSystem.I.Hijacked;
            string before = Prompt; bool wasOk = PromptOk;
            Find(control);
            if (Prompt != before || PromptOk != wasOk) GameEvents.RaisePrompt(Prompt, PromptOk);

            if (!control) return;
            if (Held && GameInput.Down(GameInput.Key.Throw)) Throw(gm.cam.transform);
            else if (Focus != null && PromptOk && GameInput.Down(GameInput.Key.Interact)) Focus.Interact();
        }

        void Find(bool control)
        {
            Focus = null; Prompt = null; PromptOk = false;
            if (!control) return;
            float best = 99;
            foreach (var it in Interactables.All)
            {
                Vector3 to = it.Point - transform.position;
                if (Mathf.Abs(to.y) > 3) continue;
                to.y = 0;
                float d = to.magnitude;
                if (d > it.Range || d > best) continue;
                string p = it.Prompt(out bool ok);
                if (p == null) continue;
                best = d; Focus = it; Prompt = p; PromptOk = ok;
            }
        }

        public void Take(Throwable t)
        {
            if (Held) return;
            Held = t;
            t.PickUp(player.rig.hand);
            player.rig.holding = true;
            GameEvents.RaiseHeld(t.title);
            Wren.Tip("can_1");
        }

        /// Throw so that it lands where the crosshair points.
        void Throw(Transform view)
        {
            var s = player.Stats;
            Vector3 goal = Physics.Raycast(view.position, view.forward, out var hit, s.throwRange, Layers.CameraBlock) ? hit.point : view.position + view.forward * s.throwRange;
            Vector3 start = player.HeadPos + transform.forward * 0.35f;              // clear of the player's own body
            if (Physics.Linecast(player.HeadPos, start, Layers.CameraBlock)) start = player.HeadPos;
            Held.Launch(start, Arc(start, goal, s.throwSpeed), GameManager.I.Map.transform);
            Held = null;
            player.rig.holding = false; player.rig.Throw();
            transform.rotation = Quaternion.Euler(0, view.eulerAngles.y, 0);
            Sfx.Play("cloth", 0.5f);
            GameEvents.RaiseHeld(null);
        }

        /// Starting velocity for something to fly from a to b: position = v*t + g*t*t/2, solved for v.
        public static Vector3 Arc(Vector3 a, Vector3 b, float speed)
        {
            Vector3 d = b - a;
            float t = Mathf.Max(d.magnitude / speed, 0.05f);
            return d / t - Physics.gravity * t / 2;
        }
    }
}
