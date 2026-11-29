using LavaGarden.Core;
using LavaGarden.World;
using UnityEngine;

namespace LavaGarden.PlayerControl
{
    /// <summary>Screen-relative walking on the tile grid. Lava, water, props and the sea are simply not walkable.</summary>
    [DefaultExecutionOrder(-50)]
    [RequireComponent(typeof(PlayerInputReader))]
    public sealed class PlayerMovement : MonoBehaviour
    {
        [SerializeField] private GameBalance balance;
        [SerializeField] private IslandGrid grid;
        [SerializeField] private IsometricCameraRig cameraRig;
        [SerializeField] private Transform model;

        private PlayerInputReader input;

        /// <summary>Actual speed divided by full speed; 0 when pushing against a wall.</summary>
        public float NormalizedSpeed { get; private set; }

        /// <summary>Flat direction the character is looking at.</summary>
        public Vector3 Facing => model != null ? model.forward : transform.forward;

        public IslandGrid Grid => grid;

        private void Awake()
        {
            input = GetComponent<PlayerInputReader>();
        }

        private void Update()
        {
            float deltaTime = Time.deltaTime;
            if (deltaTime <= 0f) return;

            Vector2 stick = input.Move;
            float yaw = cameraRig != null ? cameraRig.Yaw : 0f;
            Vector3 direction = Quaternion.Euler(0f, yaw, 0f) * new Vector3(stick.x, 0f, stick.y);

            Vector3 before = transform.position;
            Vector3 after = grid.Move(before, direction * (balance.moveSpeed * deltaTime), balance.playerHalfExtent);
            transform.position = after;

            float speed = (after - before).magnitude / deltaTime / balance.moveSpeed;
            NormalizedSpeed = Mathf.Clamp01(speed);

            // Turn toward the input even when blocked, so the player can aim water at a lava edge.
            if (model != null && direction.sqrMagnitude > 0.01f)
            {
                Quaternion look = Quaternion.LookRotation(direction, Vector3.up);
                model.rotation = Quaternion.RotateTowards(model.rotation, look, balance.turnSpeed * deltaTime);
            }
        }
    }
}
