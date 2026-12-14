using System;
using UnityEngine;

namespace Ghostline
{
    /// Taking hits, dying, and slowly recovering once nobody is hunting the player.
    public class PlayerHealth : MonoBehaviour
    {
        [NonSerialized] public bool unhurt;              // debug menu switch

        Player player;
        float now;

        public float Max => Mathf.Round(player.Stats.maxHealth * GameManager.I.Difficulty.health);
        /// 0..1, whatever the maximum is set to.
        public float Part => Mathf.Clamp01(now / Max);
        public float LastHurt { get; private set; } = -99;

        /// Every change goes through here, so the HUD always hears about it.
        public float Now
        {
            get => now;
            set { now = Mathf.Clamp(value, 0, Max); GameEvents.RaiseHealth(Part); }
        }

        void Awake() => player = GetComponent<Player>();
        void Start() => Heal();

        public void Heal() => Now = Max;

        public void Hurt(float damage, Vector3 from)
        {
            var gm = GameManager.I;
            if (!gm.Live || unhurt) return;
            Now -= damage;
            gm.timesHurt++;
            LastHurt = Time.time;
            gm.cam.Shake(0.12f);
            Sfx.Play("hurt", 0.7f);
            GameEvents.RaiseHurt();
            if (Now > 0) return;
            player.rig.pose = HumanRig.Pose.Dead;
            player.rig.speed = 0;
            gm.PlayerDied();
        }

        void Update()
        {
            if (Now <= 0 || Now >= Max || Alarm.I.Lockdown || Time.time - LastHurt < player.Stats.healDelay) return;
            Now += player.Stats.healRate * Time.deltaTime;
        }
    }
}
