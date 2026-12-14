using UnityEngine;

namespace Ghostline
{
    /// How the building reacts once somebody has seen the player.
    [CreateAssetMenu(menuName = "Ghostline/Alarm rules")]
    public class AlarmRules : ScriptableObject
    {
        [Tooltip("Seconds the alarm lasts after they lose sight of the player")] public float combatHold = 6;
        [Tooltip("Seconds they keep searching after that")] public float cautionHold = 15;
        [Tooltip("Enemies within this many metres come running")] public float reach = 22;

        [Header("Every further alarm on the same floor")]
        public float extraSearch = 8;
        public float extraReach = 10;
        [Tooltip("How much faster everyone notices the player")] public float extraNotice = 0.15f;
    }
}
