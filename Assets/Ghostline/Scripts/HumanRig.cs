using UnityEngine;

namespace Ghostline
{
    /// Tells a character's Animator what its owner is doing. The poses themselves are animation clips:
    /// walking, sneaking, crawling and falling are blend trees, everything else is a state of its own.
    [RequireComponent(typeof(Animator)), DefaultExecutionOrder(50)]     // after the owner has decided what to do this frame
    public class HumanRig : MonoBehaviour
    {
        public enum Pose { Normal, Sit, Type, Admire, Stunned, Dead }
        /// The Animator's "Stance" parameter. Every stance is one state in the controller.
        public enum Stance { Walk, Crouch, Crawl, Air, Sit, Type, Admire, Stunned, Dead }

        public Transform hand;                                   // carried things hang here

        [HideInInspector] public float speed, rise;              // metres per second, along the floor and upwards
        [HideInInspector] public bool crouch, low, airborne, holding;
        [HideInInspector] public float aim;                      // 0..1 rifle raised
        [HideInInspector] public Pose pose;

        static readonly int Speed = Animator.StringToHash("Speed"), Rise = Animator.StringToHash("Rise"), StanceId = Animator.StringToHash("Stance"),
            Holding = Animator.StringToHash("Holding"), FireId = Animator.StringToHash("Fire"), ThrowId = Animator.StringToHash("Throw");
        const int AimLayer = 1;

        Animator animator;
        int handsLayer;
        float throwing, hands;                                   // seconds left of a throw; how much the Hands layer counts

        void Awake() { animator = GetComponent<Animator>(); handsLayer = animator.GetLayerIndex("Hands"); }
        void OnEnable() => animator.Play("Walk", 0, Random.value);       // so a group never walks in step

        public void Recoil() => animator.SetTrigger(FireId);
        public void Throw() { animator.SetTrigger(ThrowId); throwing = 0.45f; }

        Stance Now() => pose switch
        {
            Pose.Sit => Stance.Sit, Pose.Type => Stance.Type, Pose.Admire => Stance.Admire, Pose.Stunned => Stance.Stunned, Pose.Dead => Stance.Dead,
            _ => airborne ? Stance.Air : crouch ? low ? Stance.Crawl : Stance.Crouch : Stance.Walk
        };

        void Update()
        {
            animator.SetFloat(Speed, speed, 0.08f, Time.deltaTime);      // eased a little, so starts and stops do not snap
            animator.SetFloat(Rise, rise);
            animator.SetInteger(StanceId, (int)Now());
            animator.SetBool(Holding, holding);
            animator.SetLayerWeight(AimLayer, pose == Pose.Normal ? aim : 0);

            // The Hands layer poses the arms over everything else. Its empty state does not reset them, so left on after a throw
            // it would keep the arms where the throw ended. It only counts while carrying or throwing, then fades out.
            throwing -= Time.deltaTime;
            hands = Mathf.MoveTowards(hands, holding || throwing > 0 ? 1 : 0, Time.deltaTime * 5);
            if (handsLayer >= 0) animator.SetLayerWeight(handsLayer, hands);
        }
    }
}
