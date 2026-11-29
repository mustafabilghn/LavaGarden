using UnityEngine;

namespace LavaGarden.PlayerControl
{
    /// <summary>Feeds movement speed into the Idle/Walk animator.</summary>
    public sealed class PlayerAnimator : MonoBehaviour
    {
        public static readonly int SpeedId = Animator.StringToHash("Speed");
        public static readonly int WalkRateId = Animator.StringToHash("WalkRate");

        [SerializeField] private PlayerMovement movement;
        [SerializeField] private Animator animator;
        [Tooltip("Walk clip playback rate at full movement speed.")]
        [SerializeField, Min(0.1f)] private float fullSpeedWalkRate = 1.6f;

        public Animator Animator => animator;

        private void Update()
        {
            float speed = movement.NormalizedSpeed;
            animator.SetFloat(SpeedId, speed, 0.05f, Time.deltaTime);
            animator.SetFloat(WalkRateId, Mathf.Lerp(0.8f, fullSpeedWalkRate, speed));
        }
    }
}
