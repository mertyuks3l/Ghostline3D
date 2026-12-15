using UnityEngine;

namespace Ghostline
{
    /// The numbers behind one kind of enemy. Every guard, robot or drone in the tower reads the same asset,
    /// so one change in the Inspector changes all of them.
    [CreateAssetMenu(menuName = "Ghostline/Enemy stats")]
    public class EnemyStats : ScriptableObject
    {
        [Header("Senses")]
        public float viewDistance = 11;
        public float viewAngle = 82;
        [Tooltip("1 = normal. Higher fills the warning arc faster")] public float noticeSpeed = 1;
        [Tooltip("Multiplies how far away a sound can be heard")] public float hearing = 1;

        [Header("Movement (metres per second)")]
        public float patrolSpeed = 1.5f;
        public float alertSpeed = 2.6f, chaseSpeed = 4.6f;
        [Tooltip("Stops this far from the player to shoot")] public float holdRange = 8;

        [Header("Weapon")]
        public float damage = 6;
        public int burst = 3;
        public float shotGap = 0.18f, burstPause = 1.1f;
        [Tooltip("Seconds of warning before the first shot")] public float windup = 0.7f;
        public float accuracy = 1;

        [Header("Hacked")]
        [Tooltip("Seconds out of action")] public float downTime = 10;
        [Tooltip("How sure he becomes that you are trouble when he sees you hack (0-1). Up close it counts fully, at the edge of his sight half")]
        public float hackBlame = 0.8f;
    }
}
