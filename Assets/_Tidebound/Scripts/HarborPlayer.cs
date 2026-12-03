using UnityEngine;
using UnityEngine.InputSystem;

namespace Tidebound
{
    /// <summary>WASD / yön tuşlarıyla kameraya göre yürüme ve Idle/Walk animasyonu.</summary>
    [DefaultExecutionOrder(-50)]
    public sealed class HarborPlayer : MonoBehaviour
    {
        private static readonly int SpeedId = Animator.StringToHash("Speed");

        [SerializeField] private Harbor harbor;
        [SerializeField] private WalkArea walkArea;
        [SerializeField] private HarborCamera cameraRig;
        [SerializeField] private Transform model;
        [SerializeField] private Animator animator;

        private Vector3? lookTarget;

        public bool IsMoving { get; private set; }
        public Transform Model => model;

        /// <summary>Oyuncu dururken bu noktaya döner.</summary>
        public void FaceToward(Vector3 point) => lookTarget = point;

        private void Update()
        {
            float deltaTime = Mathf.Min(Time.deltaTime, 0.05f);
            if (deltaTime <= 0f) return;

            Vector2 input = ReadInput();
            Vector3 direction = Quaternion.Euler(0f, cameraRig.Yaw, 0f) * new Vector3(input.x, 0f, input.y);

            float walkSpeed = harbor.MoveSpeed;
            Vector3 before = transform.position;
            Vector3 after = walkArea.Move(before, direction * (walkSpeed * deltaTime), harbor.Config.playerRadius);
            transform.position = after;

            float speed = (after - before).magnitude / deltaTime / walkSpeed;
            IsMoving = input.sqrMagnitude > 0.01f;
            animator.SetFloat(SpeedId, Mathf.Clamp01(speed), 0.05f, deltaTime);
            // Adımlar hıza uysun: yavaşken ayaklar kaymaz.
            animator.speed = IsMoving ? walkSpeed / harbor.Config.moveSpeed : 1f;

            Vector3 facing = direction;
            if (!IsMoving && lookTarget.HasValue)
            {
                facing = lookTarget.Value - after;
                facing.y = 0f;
            }

            lookTarget = null;
            if (facing.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(facing, Vector3.up);
                model.rotation = Quaternion.RotateTowards(model.rotation, look, harbor.Config.turnSpeed * deltaTime);
            }
        }

        private static Vector2 ReadInput()
        {
            Keyboard keys = Keyboard.current;
            if (keys == null) return Vector2.zero;

            Vector2 move = Vector2.zero;
            if (keys.wKey.isPressed || keys.upArrowKey.isPressed) move.y += 1f;
            if (keys.sKey.isPressed || keys.downArrowKey.isPressed) move.y -= 1f;
            if (keys.dKey.isPressed || keys.rightArrowKey.isPressed) move.x += 1f;
            if (keys.aKey.isPressed || keys.leftArrowKey.isPressed) move.x -= 1f;
            return Vector2.ClampMagnitude(move, 1f);
        }
    }
}
