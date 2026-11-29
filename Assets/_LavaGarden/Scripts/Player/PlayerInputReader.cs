using UnityEngine;
using UnityEngine.InputSystem;

namespace LavaGarden.PlayerControl
{
    /// <summary>
    /// The only place that reads input. Keyboard, gamepad and the on-screen stick all feed the same Move action,
    /// so new control methods need no gameplay changes.
    /// </summary>
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [SerializeField] private InputActionReference moveAction;

        public Vector2 Move
        {
            get
            {
                if (moveAction == null) return Vector2.zero;
                return Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f);
            }
        }

        private void OnEnable()
        {
            if (moveAction != null) moveAction.action.Enable();
        }
    }
}
