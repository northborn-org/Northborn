using System;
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
        [SerializeField] protected int _maxHealth;
        [SerializeField, Label("Current Health")] protected int _health;
        [SerializeField] protected float _resistance;
        [SerializeField] protected bool _isInvincible;
        /// <summary>Нижняя граница HP: 0 — обычное поведение, 1 — боец не может умереть (тренировка).</summary>
        public int MinHealth { get; set; }
        [SerializeField] private bool _isLogTakeDamage = false;

        /// <summary>
        /// <br> <see cref="GameEntity"/> - inflictor </br>
        /// <br> <see cref="int"/> - damage amount </br>
        /// </summary>
        public event Action<GameEntity, int> Damaged;
        public event Action Died;
        public event Func<GameEntity, int, bool> DamageBlockRequested;

        public int MaxHealth => _maxHealth;
        public int Health => _health;
        public float Resistance => _resistance;
        public float HealthValue => (float)_health / _maxHealth;
        public bool IsInvincible => _isInvincible;

        public void TakeDamage(GameEntity inflictor, int pureDamage)
        {
            int damage = CalculateTakenDamage(pureDamage);

            if (_isInvincible || damage <= 0)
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
            string message = $"<color=red><b>{inflictor.name}</b>{{{inflictor.GetInstanceID()}}} damaged <b>{gameObject.name}</b>{{{gameObject.GetInstanceID()}}} on <b>{damage} HP</b>" +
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
