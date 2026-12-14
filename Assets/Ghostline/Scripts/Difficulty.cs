using UnityEngine;

namespace Ghostline
{
    /// Easy, Normal and Hard. Each one is an asset that multiplies the normal numbers, so tuning the normal game
    /// tunes all three. Normal multiplies everything by 1.
    [CreateAssetMenu(menuName = "Ghostline/Difficulty")]
    public class Difficulty : ScriptableObject
    {
        public string label = "Normal";
        [TextArea] public string summary;

        [Tooltip("How much health the player has")] public float health = 1;
        [Tooltip("How fast guards, cameras and the target notice the player")] public float notice = 1;
        [Tooltip("How long they keep searching after an alarm")] public float search = 1;
    }
}
