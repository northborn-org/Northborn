using TheNorth.Items;
using UnityEngine;

namespace TheNorth
{
    public class BowController : MonoBehaviour
    {
        [Header("Настройки натягивания лука")]

        [Tooltip("Время в секундах, необходимое для полного натягивания тетивы.")]
        [SerializeField] private float drawDuration = 1.5f;

        [Tooltip("Минимальное время натягивания в секундах, после которого разрешён выстрел.")]
        [SerializeField] private float minDrawTime = 0.3f;

        [Tooltip("Начальная скорость стрелы при минимальном натяжении.")]
        [SerializeField, Min(0f)] private float minArrowSpeed = 30f;

        [Tooltip("Скорость стрелы при полном натяжении.")]
        [SerializeField, Min(0f)] private float maxArrowSpeed = 70f;

        [Header("Восстановление после выстрела")]

        [SerializeField, Min(0f)] private float recoveryDuration = 0.4f;

        [Header("Ссылки")]

        [Tooltip("Компонент Weapon на игроке.")]
        [SerializeField] private Weapon weapon;

        [Tooltip("Данные лука, при экипировке которого активируется механика натягивания.")]
        [SerializeField] private WeaponData bowData;
        [SerializeField] private Animator animator;

        [Header("Контроллер движения игрока для ограничений движения")]
        [SerializeField] private PlayerController playerController;
        [Header("Стрела")]
        [SerializeField] private ItemData arrowData;

        private bool restrictionsApplied;

        private static readonly int IsBowDrawingHash = Animator.StringToHash("IsBowDrawing");
        private static readonly int BowDrawProgressHash = Animator.StringToHash("BowDrawProgress");
        private static readonly int BowShootHash = Animator.StringToHash("BowShoot");

        private float drawTime;
        private bool isDrawing;
        private float recoveryTime;
        private bool isRecovering;
        public bool IsDrawing => isDrawing;

        public float DrawProgress =>
            Mathf.Clamp01(drawTime / Mathf.Max(drawDuration, 0.01f));

        public bool CanShoot => isDrawing && drawTime >= minDrawTime;
        public bool IsBowEquipped => weapon != null && bowData != null && weapon.WeaponData == bowData;
        public float CurrentArrowSpeed => Mathf.Lerp(minArrowSpeed, maxArrowSpeed, DrawProgress);

        private void Update()
        {
            UpdateAnimator();
        }

        private void UpdateAnimator()
        {
            if (animator == null)
                return;

            bool shouldDraw = IsBowEquipped && isDrawing;

            animator.SetBool(IsBowDrawingHash, IsBowEquipped && isDrawing);
            animator.SetFloat(BowDrawProgressHash, DrawProgress);

            // Временная диагностика
            if (isDrawing && !shouldDraw)
            {
                Debug.LogWarning(
                    $"BowAnimator: IsBowEquipped={IsBowEquipped}, " +
                    $"isDrawing={isDrawing}"
                );
            }
        }
        public void UpdateRecovery(float deltaTime)
        {
            if (!isRecovering)
                return;

            recoveryTime -= deltaTime;

            if (recoveryTime <= 0f)
            {
                isRecovering = false;
                recoveryTime = 0f;
            }
        }

        public bool IsRecovering => isRecovering;

        public void StartDraw()
        {
            if (isDrawing)
                return;

            isDrawing = true;
            drawTime = 0f;

            Debug.Log("Начато натягивание лука");
        }
        public void FinishShot()
        {
            if (!isDrawing)
                return;

            drawTime = 0f;
            isDrawing = false;

            isRecovering = true;
            recoveryTime = recoveryDuration;

            if (animator != null)
                animator.SetTrigger(BowShootHash);

            Debug.Log("Выстрел выполнен. Восстановление.");
        }

        public void UpdateDraw()
        {
            if (!isDrawing)
                return;

            drawTime = Mathf.Min(drawTime + Time.deltaTime, drawDuration);
        }

        public void CancelDraw()
        {
            if (!isDrawing)
                return;

            isDrawing = false;
            drawTime = 0f;

            Debug.Log("Натягивание отменено");
        }

        public void UpdateMovementRestrictions(bool isAimHeld)
        {
            if (playerController == null)
                return;

            bool shouldRestrict = IsBowEquipped && isAimHeld;

            if (restrictionsApplied == shouldRestrict)
                return;

            playerController.SetSprintRestricted(this, shouldRestrict);

            restrictionsApplied = shouldRestrict;
        }
        private void OnDisable()
        {
            if (playerController != null && restrictionsApplied)
            {
                playerController.SetSprintRestricted(this, false);
            }

            restrictionsApplied = false;
        }
        public bool HasArrows(Inventory inventory)
        {
            if (inventory == null || arrowData == null)
                return false;

            return inventory.TryGetItem(arrowData, out InventoryItem item)
                   && item.Amount > 0;
        }

        public bool ConsumeArrow(Inventory inventory)
        {
            if (!HasArrows(inventory))
                return false;

            inventory.RemoveItem(arrowData, 1);
            return true;
        }
    }
}
