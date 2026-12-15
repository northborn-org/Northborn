using UnityEngine;
using NaughtyAttributes;
using System.ComponentModel;

namespace TheNorth.GameEntities
{
    public class StaminaSystem : MonoBehaviour
    {
        [HorizontalLine(color: EColor.Green)]
        [Header("Настройки стамины")]
        [SerializeField, Label("Максимальная выносливость")] private float _maxStamina = 100f;
        [SerializeField, Label("Текущая выносливость")] private float _currentStamina = 100f;
        [SerializeField, Label("Расход за блок")] private float _blockCost = 15f;
        [SerializeField, Label("Расход за бег в секунду")] private float _sprintCost = 12f;
        [SerializeField, Label("Регенерация в секунду")] private float _regenerationRate = 20f;
        [SerializeField, Label("Задержка регенерации")] private float _regenerationDelay = 1.2f;
        [HorizontalLine(color: EColor.Gray)]
        [Header("Проверки")]
        [SerializeField, Label("Блок активен")] private bool _isBlocking;
        [SerializeField, Label("Идёт задержка регенерации")] private bool _isRegenerationDelayed;
        [SerializeField, Label("Осталось до регенерации")] private float _regenerationTimer;

        public float MaxStamina => _maxStamina;
        public float CurrentStamina => _currentStamina;
        public float BlockCost => _blockCost;
        public float SprintCost => _sprintCost;
        public bool IsExhausted => _currentStamina <= 0f;
        public float StaminaValue => _currentStamina / _maxStamina;

        private void Awake()
        {
            _currentStamina = Mathf.Clamp(
                _currentStamina, 0f, _maxStamina);
        }

        private void Update()
        {
            if (_isBlocking || _currentStamina >= _maxStamina)
                return;

            if (_regenerationTimer > 0f)
            {
                _regenerationTimer -= Time.deltaTime;
                _isRegenerationDelayed = true;
                return;
            }

            _isRegenerationDelayed = false;

            _currentStamina = Mathf.Min(
                _currentStamina + _regenerationRate * Time.deltaTime,
                _maxStamina);
        }

        public void SetBlocking(bool isBlocking)
        {
            _isBlocking = isBlocking;
        }

        public bool TrySpendBlockStamina()
        {
            if (_currentStamina < _blockCost)
                return false;

            _currentStamina -= _blockCost;

            _regenerationTimer = _regenerationDelay;
            _isRegenerationDelayed = true;

            return true;
        }
        public bool TrySpendSprintStamina(float deltaTime)
        {
            if (_currentStamina <= 0f)
                return false;

            float cost = _sprintCost * deltaTime;

            _currentStamina = Mathf.Max(
                _currentStamina - cost,
                0f
            );

            _regenerationTimer = _regenerationDelay;
            _isRegenerationDelayed = true;

            return _currentStamina > 0f;
        }
    }
}