using UnityEngine;
using NaughtyAttributes;

namespace TheNorth.GameEntities
{
    public class StaminaSystem : MonoBehaviour
    {
        [HorizontalLine(color: EColor.Green)]
        [Header("Настройки выносливости")]

        [SerializeField, Label("Максимальная выносливость")]
        [Min(1f)]
        private float _maxStamina = 100f;

        [SerializeField, Label("Текущая выносливость")]
        private float _currentStamina = 100f;

        [SerializeField, Label("Расход на блок")]
        [Min(0f)]
        private float _blockCost = 15f;

        [SerializeField, Label("Расход на бег в секунду")]
        [Min(0f)]
        private float _sprintCost = 12f;

        [SerializeField, Label("Восстановление в секунду")]
        [Min(0f)]
        private float _regenerationRate = 20f;

        [SerializeField, Label("Задержка восстановления")]
        [Min(0f)]
        private float _regenerationDelay = 1.2f;

        [HorizontalLine(color: EColor.Gray)]
        [Header("Состояние")]

        [SerializeField, Label("Блок активен"), ReadOnly]
        private bool _isBlocking;

        [SerializeField, Label("Атака активна"), ReadOnly]
        private bool _isAttacking;

        [SerializeField, Label("Восстановление задержано"), ReadOnly]
        private bool _isRegenerationDelayed;

        [SerializeField, Label("Таймер восстановления"), ReadOnly]
        private float _regenerationTimer;

        public float MaxStamina => _maxStamina;
        public float CurrentStamina => _currentStamina;
        public float BlockCost => _blockCost;
        public float SprintCost => _sprintCost;

        public bool IsExhausted => _currentStamina <= 0f;

        public float StaminaValue =>
            _maxStamina > 0f
                ? _currentStamina / _maxStamina
                : 0f;

        private void Awake()
        {
            _currentStamina = Mathf.Clamp(
                _currentStamina,
                0f,
                _maxStamina);

            _isAttacking = false;
            _isBlocking = false;
        }

        private void Update()
        {
            // Во время блока и атаки восстановление отключено.
            if (_isBlocking || _isAttacking)
                return;

            if (_regenerationTimer > 0f)
            {
                _regenerationTimer = Mathf.Max(
                    0f,
                    _regenerationTimer - Time.deltaTime);

                _isRegenerationDelayed = true;
                return;
            }

            _isRegenerationDelayed = false;

            if (_currentStamina >= _maxStamina)
                return;

            _currentStamina = Mathf.Min(
                _currentStamina +
                _regenerationRate * Time.deltaTime,
                _maxStamina);
        }

        // Проверка наличия необходимой выносливости.
        public bool HasEnoughStamina(float amount)
        {
            return amount >= 0f &&
                   _currentStamina >= amount;
        }

        // Общий метод расходования выносливости.
        public bool TrySpendStamina(float amount)
        {
            if (!HasEnoughStamina(amount))
                return false;

            _currentStamina = Mathf.Max(
                0f,
                _currentStamina - amount);

            ResetRegenerationDelay();

            return true;
        }

        // Расход выносливости на удар.
        public bool TrySpendAttackStamina(float amount)
        {
            if (_isBlocking || _isAttacking || IsExhausted)
                return false;

            return TrySpendStamina(amount);
        }

        // Расход выносливости на блокирование удара.
        public bool TrySpendBlockStamina()
        {
            if (_isAttacking)
                return false;

            return TrySpendStamina(_blockCost);
        }

        // Расход выносливости на бег.
        public bool TrySpendSprintStamina(float deltaTime)
        {
            if (IsExhausted || _isAttacking)
                return false;

            float cost = _sprintCost * deltaTime;

            _currentStamina = Mathf.Max(
                _currentStamina - cost,
                0f);

            ResetRegenerationDelay();

            return _currentStamina > 0f;
        }

        // Дополнительный урон по выносливости от оружия.
        public void TakeStaminaDamage(float amount)
        {
            if (amount <= 0f)
                return;

            _currentStamina = Mathf.Max(
                0f,
                _currentStamina - amount);

            ResetRegenerationDelay();

            if (IsExhausted)
                _isBlocking = false;
        }

        // Управление состоянием блока.
        public void SetBlocking(bool isBlocking)
        {
            if (isBlocking && (_isAttacking || IsExhausted))
                isBlocking = false;

            if (_isBlocking && !isBlocking)
                ResetRegenerationDelay();

            _isBlocking = isBlocking;
        }

        // Управление состоянием атаки.
        public void SetAttacking(bool isAttacking)
        {
            if (_isAttacking == isAttacking)
                return;

            _isAttacking = isAttacking;

            if (_isAttacking)
                _isBlocking = false;

            ResetRegenerationDelay();
        }

        // Сброс задержки восстановления.
        public void ResetRegenerationDelay()
        {
            _regenerationTimer = _regenerationDelay;
            _isRegenerationDelayed = true;
        }

        // Полное восстановление выносливости.
        public void RestoreStamina()
        {
            _currentStamina = _maxStamina;
            _regenerationTimer = 0f;
            _isRegenerationDelayed = false;
        }
    }
}