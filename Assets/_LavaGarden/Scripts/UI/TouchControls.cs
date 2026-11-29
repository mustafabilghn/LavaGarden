using UnityEngine;
using UnityEngine.InputSystem;

namespace LavaGarden.UI
{
    /// <summary>
    /// Shows the on-screen stick on mobile, or as soon as a touch screen is actually touched.
    /// Laptops with a touch screen therefore only see it if they use it.
    /// </summary>
    public sealed class TouchControls : MonoBehaviour
    {
        [SerializeField] private GameObject stickRoot;
        [SerializeField] private GameObject keyboardHint;
        [Tooltip("Editor aid: always show the stick.")]
        [SerializeField] private bool forceVisible;

        private bool shown;

        public bool IsShown => shown;

        private void Start()
        {
            SetShown(forceVisible || Application.isMobilePlatform);
        }

        private void Update()
        {
            if (shown) return;
            Touchscreen touch = Touchscreen.current;
            if (touch != null && touch.primaryTouch.press.isPressed) SetShown(true);
        }

        public void SetShown(bool value)
        {
            shown = value;
            if (stickRoot != null) stickRoot.SetActive(value);
            if (keyboardHint != null) keyboardHint.SetActive(!value);
        }
    }
}
