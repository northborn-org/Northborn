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

        [Header("Ссылки")]

        [Tooltip("Компонент Weapon на игроке.")]
        [SerializeField] private Weapon weapon;

        [Tooltip("Данные лука, при экипировке которого активируется механика натягивания.")]
        [SerializeField] private WeaponData bowData;
        [Header("Скорость стрелы")]

        [Tooltip("Начальная скорость стрелы при минимальном натяжении.")]
        [SerializeField, Min(0f)] private float minArrowSpeed = 30f;

        [Tooltip("Скорость стрелы при полном натяжении.")]
        [SerializeField, Min(0f)] private float maxArrowSpeed = 70f;

        private float drawTime;
        private bool isDrawing;

        public bool IsDrawing => isDrawing;

        public float DrawProgress =>
            Mathf.Clamp01(drawTime / Mathf.Max(drawDuration, 0.01f));

        public bool CanShoot => isDrawing && drawTime >= minDrawTime;
        public bool IsBowEquipped => weapon != null && bowData != null && weapon.WeaponData == bowData;
        public float CurrentArrowSpeed => Mathf.Lerp(minArrowSpeed, maxArrowSpeed, DrawProgress);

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

            // Сбрасываем натяжение для следующей стрелы.
            drawTime = 0f;

            // Если ПКМ продолжает удерживаться,
            // следующий цикл натягивания начинается автоматически.
            Debug.Log("Выстрел выполнен. Начато новое натягивание.");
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
    }
}
