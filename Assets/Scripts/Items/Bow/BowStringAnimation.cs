using TheNorth.GameEntities;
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

        [Header("Drawn Arrow")]
        [SerializeField] private GameObject drawnArrowPrefab;
        [SerializeField] private float drawnArrowForwardOffset = 0.32f;
        [Tooltip("Local offset in metres. Negative X moves left; negative Y moves down.")]
        [SerializeField] private Vector2 drawnArrowSideAndHeightOffset;

        private Transform drawnArrow;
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
            UpdateDrawnArrow();
        }

        private void OnDisable()
        {
            if (drawnArrow != null)
                drawnArrow.gameObject.SetActive(false);
        }

        private void UpdateDrawnArrow()
        {
            bool show = stringBone != null && drawnArrowPrefab != null &&
                        bowController.IsBowEquipped && bowController.IsDrawing &&
                        bowController.HasArrows(PlayerEntity.Instance?.Inventory);
            if (!show)
            {
                if (drawnArrow != null)
                    drawnArrow.gameObject.SetActive(false);
                return;
            }

            Vector3 forward = -stringBone.parent.TransformDirection(fullDrawOffset);
            if (forward.sqrMagnitude < 0.000001f)
                return;

            if (drawnArrow == null)
            {
                drawnArrow = Instantiate(drawnArrowPrefab).transform;
                drawnArrow.name = "Drawn Arrow";
                drawnArrow.localScale = Vector3.one * 0.2f;
                drawnArrow.SetParent(transform, true);
            }

            forward.Normalize();
            var aimRotation = Quaternion.LookRotation(forward);
            var offset = new Vector3(drawnArrowSideAndHeightOffset.x,
                drawnArrowSideAndHeightOffset.y, drawnArrowForwardOffset);
            var rotation = aimRotation * Quaternion.Euler(-90f, 0f, 0f);
            drawnArrow.SetPositionAndRotation(stringBone.position + aimRotation * offset, rotation);
            drawnArrow.gameObject.SetActive(true);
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
