using System;
using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    public class HackOption
    {
        public string label;
        public int cost;
        public Action run;
        /// Returns why it is unavailable, or null when it can run.
        public Func<string> blocked = () => null;
    }

    /// Anything with a network address: the player can aim at it and run an exploit.
    public abstract class Hackable : MonoBehaviour
    {
        public static readonly List<Hackable> All = new();

        public string title = "Device";
        public Transform anchor;
        public readonly List<HackOption> options = new();

        public virtual Vector3 Anchor => anchor ? anchor.position : transform.position;
        public virtual string Status => null;
        public virtual bool Targetable => true;

        protected virtual void OnEnable() => All.Add(this);
        protected virtual void OnDisable() => All.Remove(this);

        protected HackOption Add(string label, int cost, Action run, Func<string> blocked = null)
        {
            var o = new HackOption { label = label, cost = cost, run = run };
            if (blocked != null) o.blocked = blocked;
            options.Add(o);
            return o;
        }
    }
}
