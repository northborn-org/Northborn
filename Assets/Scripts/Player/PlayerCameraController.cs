using NaughtyAttributes;
using UnityEngine;

namespace TheNorth
{
    public class PlayerCameraController : MonoBehaviour
    {
        [field: Header("Camera Settings")]

        [field: SerializeField]
        public bool CanLook { get; private set; } = true;

        [field: SerializeField, ShowIf(nameof(CanLook))]
        public CinemachineCameraTarget CameraPivot { get; private set; }

        [field: SerializeField, ShowIf(nameof(CanLook))]
        public Transform PlayerTransform { get; private set; }

        [field: SerializeField, ShowIf(nameof(CanLook)), Range(0.1f, 10f)]
        public float MouseSensitivity { get; private set; } = 1f;

        [field: SerializeField, ShowIf(nameof(CanLook)), MinMaxSlider(-90, 90)]
        public Vector2Int VerticalFov { get; private set; }
            = new Vector2Int(-90, 90);

        [field: SerializeField, ShowIf(nameof(CanLook)), MinMaxSlider(-90, 90)]
        public Vector2Int HorizontalFov { get; private set; }
            = new Vector2Int(-90, 90);

        [field: Header("Dynamic Parameters")]

        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly]
        public float CameraPitch { get; private set; }

        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly]
        public float CameraYaw { get; private set; }

        [Header("Боевая система")]

        [SerializeField, Range(0f, 360f)]
        [Tooltip("Общий угол горизонтального обзора во время атаки")]
        private float _attackLookAngle = 150f;

        [SerializeField, ReadOnly]
        private bool _rotationLocked;

        private Quaternion _lockedRotation;
        private float _lockedYaw;

        private InputHandler _inputHandler;

        public bool IsRotationLocked => _rotationLocked;

        void Start()
        {
            if (CameraPivot == null)
                CameraPivot =
                    GetComponentInChildren<CinemachineCameraTarget>();

            if (PlayerTransform == null)
                PlayerTransform = transform;
        }

        public void Initialize(
            Transform playerTransform,
            InputHandler inputHandler)
        {
            PlayerTransform = playerTransform;
            _inputHandler = inputHandler;

            if (CameraPivot == null)
            {
                CameraPivot =
                    GetComponentInChildren<CinemachineCameraTarget>();
            }

            if (CameraPivot != null)
            {
                Vector3 initialEuler =
                    CameraPivot.transform.localEulerAngles;

                CameraPitch = Mathf.DeltaAngle(
                    0f,
                    initialEuler.x);

                CameraYaw = playerTransform.eulerAngles.y;
            }
        }

        void Update()
        {
            if (!CanLook ||
                _inputHandler == null ||
                _inputHandler.Player == null)
                return;

            UpdateCameraRotation(
                _inputHandler.Player.CachedLookValue);
        }

        public void UpdateCameraRotation(Vector2 lookInput)
        {
            if (!CanLook || CameraPivot == null)
                return;

            Vector2 scaledInput =
                lookInput * MouseSensitivity * Time.deltaTime;

            CameraPitch -= scaledInput.y;

            CameraPitch = Mathf.Clamp(
                CameraPitch,
                VerticalFov.x,
                VerticalFov.y);

            CameraYaw += scaledInput.x;

            // Ограничиваем горизонтальный обзор при атаке.
            if (_rotationLocked && _attackLookAngle < 360f)
            {
                float halfAngle = _attackLookAngle * 0.5f;

                float difference = Mathf.DeltaAngle(
                    _lockedYaw,
                    CameraYaw);

                difference = Mathf.Clamp(
                    difference,
                    -halfAngle,
                    halfAngle);

                CameraYaw = _lockedYaw + difference;
            }

            ApplyCameraRotation();
        }

        private void ApplyCameraRotation()
        {
            if (CameraPivot == null || PlayerTransform == null)
                return;

            if (_rotationLocked)
            {
                // Тело сохраняет направление удара.
                PlayerTransform.rotation = _lockedRotation;

                // Камера вращается независимо от тела.
                CameraPivot.transform.rotation =
                    Quaternion.Euler(CameraPitch, CameraYaw, 0f);
            }
            else
            {
                PlayerTransform.rotation =
                    Quaternion.Euler(0f, CameraYaw, 0f);

                CameraPivot.transform.localRotation =
                    Quaternion.Euler(CameraPitch, 0f, 0f);
            }
        }

        public void LockPlayerRotation()
        {
            if (_rotationLocked || PlayerTransform == null)
                return;

            _lockedRotation = PlayerTransform.rotation;

            _lockedYaw = PlayerTransform.eulerAngles.y;

            CameraYaw = _lockedYaw;

            _rotationLocked = true;

            ApplyCameraRotation();
        }

        public void UnlockPlayerRotation()
        {
            if (!_rotationLocked)
                return;

            _rotationLocked = false;

            ApplyCameraRotation();
        }

        public void SetCameraPivotLocalPosition(
            Vector3 localPosition)
        {
            if (CameraPivot != null)
            {
                CameraPivot.transform.localPosition =
                    localPosition;
            }
        }

        public Vector3 GetCameraPivotLocalPosition()
        {
            return CameraPivot != null
                ? CameraPivot.transform.localPosition
                : Vector3.zero;
        }

        public void SetCanLook(bool canLook)
        {
            CanLook = canLook;
        }

        public void SetVerticalFovLimits(int min, int max)
        {
            VerticalFov = new Vector2Int(min, max);

            CameraPitch = Mathf.Clamp(
                CameraPitch,
                min,
                max);
        }

        public void ResetCameraRotation()
        {
            CameraPitch = 0f;

            CameraYaw = PlayerTransform != null
                ? PlayerTransform.eulerAngles.y
                : 0f;

            ApplyCameraRotation();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (CameraPivot != null && PlayerTransform != null)
            {
                Gizmos.color = Color.blue;

                Gizmos.DrawLine(
                    PlayerTransform.position,
                    CameraPivot.transform.position);

                Gizmos.DrawWireSphere(
                    CameraPivot.transform.position,
                    0.1f);
            }
        }
#endif
    }
}