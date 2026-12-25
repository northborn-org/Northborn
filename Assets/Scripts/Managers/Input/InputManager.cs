using UnityEngine;
using Zenject;

namespace TheNorth
{
    public class InputManager : MonoBehaviour
    {
        [Header("Mouse Cursor Settings")]
        public bool IsCursorLockedAndHidden = true;

        [Inject] readonly InputActions _input;
        private static bool _cursorLockRequested;

        private void Awake()
        {
            _cursorLockRequested = IsCursorLockedAndHidden;
        }

        void OnEnable()
        {
            _input.Enable();
        }
        void OnDisable()
        {
            _input.Disable();
        }
        void OnApplicationFocus(bool hasFocus)
        {
            ApplyCursorState(_cursorLockRequested && hasFocus);
        }

        public static void ToggleCursorState(bool isCursorLockedAndHidden)
        {
            _cursorLockRequested = isCursorLockedAndHidden;
            ApplyCursorState(isCursorLockedAndHidden && Application.isFocused);
        }

        private static void ApplyCursorState(bool isCursorLockedAndHidden)
        {
            Cursor.lockState = isCursorLockedAndHidden ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isCursorLockedAndHidden;
        }
    }
}
