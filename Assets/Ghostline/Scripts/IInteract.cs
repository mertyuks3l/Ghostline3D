using System.Collections.Generic;
using UnityEngine;

namespace Ghostline
{
    /// Something the player can use with E at arm's length.
    public interface IInteract
    {
        Vector3 Point { get; }
        float Range { get; }
        /// Prompt to show, or null when there is nothing to do here. ok = pressing E works.
        string Prompt(out bool ok);
        void Interact();
    }

    public static class Interactables { public static readonly List<IInteract> All = new(); }
}
