using UnityEngine;

namespace Ghostline
{
    /// Everything about the player that is a number: movement, health, how easily noticed, how loud.
    [CreateAssetMenu(menuName = "Ghostline/Player stats")]
    public class PlayerStats : ScriptableObject
    {
        [Header("Movement (metres per second)")]
        public float crouchSpeed = 1.9f;
        public float walkSpeed = 3.3f, sprintSpeed = 5.6f;

        [Header("Jumping")]
        [Tooltip("Metres")] public float jumpHeight = 1;
        public float gravity = 18;
        [Tooltip("A jump still works this long after walking off an edge")] public float coyoteTime = 0.1f;
        [Tooltip("A jump pressed this long before landing still counts")] public float jumpBuffer = 0.12f;

        [Header("Health")]
        public float maxHealth = 60;
        [Tooltip("Seconds without being hurt. Never heals while they are hunting you")] public float healDelay = 8;
        [Tooltip("Per second")] public float healRate = 6;

        [Header("How easily noticed: 1 = standing in the light")]
        public float crouchExposure = 0.55f;
        public float darkExposure = 0.3f, runExposure = 2.2f;

        [Header("How far sounds carry (metres)")]
        public float walkNoise = 3;
        public float runNoise = 13, landNoise = 7;

        [Header("Throwing")]
        [Tooltip("Metres per second")] public float throwSpeed = 13;
        public float throwRange = 18;
    }
}
