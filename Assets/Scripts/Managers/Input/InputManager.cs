using UnityEngine;
using Zenject;

namespace TheNorth
{
    public class InputManager : MonoBehaviour
    {
        [Header("Mouse Cursor Settings")]
        public bool IsCursorLockedAndHidden = true;

        [Inject] readonly InputActions _input;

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
            ToggleCursorState(IsCursorLockedAndHidden && hasFocus);
        }

        public static void ToggleCursorState(bool isCursorLockedAndHidden)
        {
            Cursor.lockState = isCursorLockedAndHidden ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !isCursorLockedAndHidden;
        }
    }
}
