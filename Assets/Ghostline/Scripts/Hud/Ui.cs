using UnityEngine;
using UnityEngine.UIElements;

namespace Ghostline
{
    /// Short ways to build the interface: every part of the HUD and every menu uses these.
    public static class Ui
    {
        public static readonly Color Cyan = new(0.13f, 0.9f, 1), Red = new(1, 0.23f, 0.3f), Amber = new(1, 0.69f, 0.18f), White = new(0.87f, 0.96f, 1), Gold = new(1, 0.8f, 0.35f);

        public static T Add<T>(VisualElement parent, T e, string cls) where T : VisualElement
        {
            foreach (var c in cls.Split(' ')) e.AddToClassList(c);
            parent.Add(e);
            return e;
        }

        public static VisualElement Box(VisualElement p, string cls) => Add(p, new VisualElement { pickingMode = PickingMode.Ignore }, cls);
        public static Label Text(VisualElement p, string cls, string t = "") => Add(p, new Label(t) { pickingMode = PickingMode.Ignore }, cls);
        public static void Show(this VisualElement e, bool on) => e.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        public static Button Button(VisualElement p, string t, System.Action a, bool main = false)
        {
            var b = new Button(() => { Sfx.Play("tick", 0.6f); a(); }) { text = t };
            b.AddToClassList("btn"); if (main) b.AddToClassList("btn-main");
            p.Add(b);
            return b;
        }

        public static void Slide(VisualElement p, string name, float a, float b, float v, System.Action<float> set)
        {
            var s = new Slider(name, a, b) { value = v };
            s.AddToClassList("slide");
            s.RegisterValueChangedCallback(e => set(e.newValue));
            p.Add(s);
        }
    }
}
