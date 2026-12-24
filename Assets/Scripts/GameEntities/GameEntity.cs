using System;
using CsvHelper.Configuration.Attributes;
using NaughtyAttributes;
using TheNorth.Items;
using UnityEngine;

namespace TheNorth.GameEntities
{
    [SelectionBase]
    public class GameEntity : MonoBehaviour
    {
        [HorizontalLine(color: EColor.Gray)]
        [Header("GameEntity Settings")]
        [HorizontalLine(color: EColor.Gray)]
        [Header("Параметры игрока")]
        [SerializeField, Label("Максимальное здоровье: ")] protected int _maxHealth;
        [SerializeField, Label("Здоровье: ")] protected int _health;
        [SerializeField, Label("Сопротивление к урону: ")] protected float _resistance;
        [HorizontalLine(color: EColor.Gray)]
        [Header("Проверки")]
        [SerializeField, Label("Неуязвимость: ")] protected bool _isInvincible;
        /// <summary>Нижняя граница HP: 0 — обычное поведение, 1 — боец не может умереть (тренировка).</summary>
        public int MinHealth { get; set; }
        [SerializeField, Label("Получил урон? ")] private bool _isLogTakeDamage = false;

        [HorizontalLine(color: EColor.Gray)]
        [Header("Выносливость")]
        [SerializeField, Required] protected StaminaSystem _staminaSystem;

        public event Action<GameEntity, int> Damaged;
        public event Action Died;
        public event Func<GameEntity, int, bool> DamageBlockRequested;

        public int MaxHealth => _maxHealth;
        public int Health => _health;
        public float Resistance => _resistance;
        public StaminaSystem StaminaSystem => _staminaSystem;

        protected virtual void Awake()
        {
            if (_staminaSystem == null)
                _staminaSystem = GetComponent<StaminaSystem>();
        }

        public void TakeDamage(
            GameEntity inflictor,
            int pureDamage,
            DamageType damageType = DamageType.Melee)
        {
            int damage = CalculateTakenDamage(pureDamage);

            if (_isInvincible || damage <= 0)
            {
                if (_isInvincible)
                    Debug.Log("Неуязвимость / парирование!");

                return;
            }

            Debug.Log("Чистый урон: " + damage);

            if (this is PlayerEntity player
                && player.IsBlocking
                && damageType == DamageType.Melee
                && player.IsAttackInFront(
                    inflictor != null ? inflictor.transform : null)
                && player.TrySpendBlockStamina())
            {
                damage -= Mathf.FloorToInt(damage * 0.8f);

                Debug.Log(
                    "Блокирование!\n" +
                    "Урон: " + damage + "\n" +
                    "Состояние: " + player.IsBlocking);
            }

            if (damage <= 0)
                return;

            if (DamageBlockRequested?.Invoke(inflictor, damage) == true)
                return;

            _health -= damage;

            if (MinHealth > 0 && _health < MinHealth)
                _health = MinHealth;

            Damaged?.Invoke(inflictor, damage);

            if (_isLogTakeDamage)
                LogTakeDamage(inflictor, damage, pureDamage);

            if (_health <= 0)
                Die();
        }
        public float HealthValue => (float)_health / _maxHealth;
        public void Die()
        {
            Died?.Invoke();

            Damaged = null;
            Died = null;
            DamageBlockRequested = null;

            Destroy(gameObject);
        }

        protected virtual int CalculateTakenDamage(int pureDamage)
        {
            float reflectedDamage = pureDamage * ((Resistance) / 100.0f);
            Debug.Log("Resistance: " + Resistance);
            Debug.Log("_resistance: " + _resistance);
            return pureDamage - Mathf.FloorToInt(reflectedDamage);
        }

        private void LogTakeDamage(GameEntity inflictor, int damage, int pureDamage)
        {
            string message = $"<color=red><b>{inflictor.name}</b>{{{inflictor.GetInstanceID()}}} " +
                $"damaged <b>{gameObject.name}</b>{{{gameObject.GetInstanceID()}}} on <b>{damage} HP</b>" +
                $"<b> Pure Damage</b> = <b> {pureDamage}</b></color>";
            Debug.Log(message);
        }

        public void UpdateResistance(float resistance)
        {
            _resistance += resistance;
        }

        public void RestoreHealth()
        {
            _health = _maxHealth;
        }
    }
}
