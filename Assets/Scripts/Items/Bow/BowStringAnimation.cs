using UnityEngine;

namespace TheNorth
{
    public class BowStringAnimation : MonoBehaviour
    {
        [Header("References")]
        [Tooltip("Контроллер механики натягивания лука.")]
        [SerializeField] private BowController bowController;

        [Tooltip("Центральная кость тетивы.")]
        [SerializeField] private Transform stringBone;

        [Header("String Settings")]
        [Tooltip("Смещение центральной кости при полном натяжении в локальных координатах её родителя.")]
        [SerializeField] private Vector3 fullDrawOffset;

        [Tooltip("Скорость возвращения тетивы в исходное положение.")]
        [SerializeField, Min(0f)] private float returnSpeed = 15f;

        [Header("Bow Position Settings")]
        [Tooltip("Объект, положение которого меняется при прицеливании. Например, BowSocket.")]
        [SerializeField] private Transform bowTransform;

        [Tooltip("Дополнительное локальное смещение лука при прицеливании.")]
        [SerializeField] private Vector3 aimPositionOffset;

        [Tooltip("Дополнительный локальный поворот лука при прицеливании.")]
        [SerializeField] private Vector3 aimRotationOffset;

        [Tooltip("Скорость перехода между обычным положением и прицеливанием.")]
        [SerializeField, Min(0f)] private float aimTransitionSpeed = 8f;

        private Vector3 initialBowPosition;
        private Quaternion initialBowRotation;
        private float aimBlend;

        private Vector3 initialLocalPosition;
        private float visualDrawProgress;

        private void Awake()
        {
            if (stringBone != null)
                initialLocalPosition = stringBone.localPosition;

            if (bowTransform != null)
            {
                initialBowPosition = bowTransform.localPosition;
                initialBowRotation = bowTransform.localRotation;
            }
        }

        private void LateUpdate()
        {
            if (bowController == null)
                return;

            if (stringBone != null)
            {
                float targetProgress = bowController.IsBowEquipped && bowController.IsDrawing
                    ? bowController.DrawProgress
                    : 0f;

                if (targetProgress > visualDrawProgress)
                {
                    visualDrawProgress = targetProgress;
                }
                else
                {
                    visualDrawProgress = Mathf.MoveTowards(
                        visualDrawProgress,
                        targetProgress,
                        returnSpeed * Time.deltaTime
                    );
                }

                stringBone.localPosition =
                    initialLocalPosition + fullDrawOffset * visualDrawProgress;
            }

            UpdateBowPosition();
        }

        private void UpdateBowPosition()
        {
            if (bowTransform == null || bowController == null)
                return;

            bool isAiming = bowController.IsBowEquipped &&
                            (bowController.IsDrawing || bowController.IsRecovering);

            float targetBlend = isAiming ? 1f : 0f;

            aimBlend = Mathf.MoveTowards(
                aimBlend,
                targetBlend,
                aimTransitionSpeed * Time.deltaTime
            );

            bowTransform.localPosition = Vector3.Lerp(
                initialBowPosition,
                initialBowPosition + aimPositionOffset,
                aimBlend
            );

            bowTransform.localRotation = Quaternion.Slerp(
                initialBowRotation,
                initialBowRotation * Quaternion.Euler(aimRotationOffset),
                aimBlend
            );
        }
    }
}
