using UnityEngine;

namespace Ghostline
{
    public static class Layers
    {
        public const int Player = 8, Enemy = 9, Glass = 10, Door = 11, Device = 12, Prop = 13;
        /// What blocks sight and bullets. Glass and devices deliberately do not.
        public const int Sight = (1 << 0) | (1 << Door);
        /// What the follow camera must not clip through.
        public const int CameraBlock = (1 << 0) | (1 << Door) | (1 << Glass);
    }
}
