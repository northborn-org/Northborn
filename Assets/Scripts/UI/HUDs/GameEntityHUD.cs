using NaughtyAttributes;
using System.Collections.Generic;
using System.Linq;
using TheNorth.GameEntities;
using TheNorth.Items;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheNorth.UI
{
    public class GameEntityHUD : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField, Required] Creature _gameEntity;

        [Header("Health Bar")]
        [SerializeField] Slider _healthBarSlider;
        [SerializeField] TextMeshProUGUI _healthBarText;

        [Header("Stamina Bar")]
        [SerializeField] Slider _staminaBarSlider;
        [SerializeField] TextMeshProUGUI _staminaBarText;

        [Header("Equipment Bar")]
        [SerializeField] private GameObject _equippedBar;

        private List<SlotHUD> _slots;
        private PlayerEntity _player;

        void OnEnable()
        {
            _slots = _equippedBar
                .GetComponentsInChildren<SlotHUD>()
                .ToList();

            _player = _gameEntity as PlayerEntity;

            _gameEntity.Damaged += OnGameEntityDamaged;
            _gameEntity.Inventory.ItemAdded += OnItemAdded;
            _gameEntity.Inventory.ItemRemoved += OnItemRemoved;

            foreach (SlotHUD slot in _slots)
                slot.DropItem();

            foreach (InventoryItem item in _gameEntity.Inventory.Container)
                OnItemAdded(item);
        }

        void OnDisable()
        {
            _gameEntity.Damaged -= OnGameEntityDamaged;
            _gameEntity.Inventory.ItemAdded -= OnItemAdded;
            _gameEntity.Inventory.ItemRemoved -= OnItemRemoved;
        }

        private void Update()
        {
            UpdateHealthBar();
            UpdateStaminaBar();

            // Запрещаем переключение оружия во время атаки.
            if (_player == null || !_player.IsAttacking)
            {
                HandleWeaponSwitch();
            }

            UpdateSelectedSlot();
        }

        private void HandleWeaponSwitch()
        {
            var index = -1;

            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                index = 0;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                index = 1;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                index = 2;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                index = 3;
            }

            if (_slots != null &&
                index >= 0 &&
                index < _slots.Count)
            {
                var slot = _slots[index];

                if (slot != null && slot.ItemData != null)
                {
                    var item = _gameEntity.Inventory.Container
                        .FirstOrDefault(data =>
                            data.ItemData == slot.ItemData);

                    if (item != null &&
                        item.ItemData is WeaponData weaponData)
                    {
                        _gameEntity.Inventory.EquipPrimary(weaponData);
                    }
                }
            }
        }

        public void UpdateHealthBar()
        {
            _healthBarSlider.value = _gameEntity.HealthValue;

            _healthBarText.text =
                $"{_gameEntity.Health}";
        }

        public void UpdateStaminaBar()
        {
            if (_gameEntity == null ||
                _gameEntity.StaminaSystem == null)
                return;

            _staminaBarSlider.value =
                _gameEntity.StaminaSystem.StaminaValue;

            _staminaBarText.text =
                $"{Mathf.CeilToInt(_gameEntity.StaminaSystem.CurrentStamina)}";
        }

        private void UpdateSelectedSlot()
        {
            if (_gameEntity == null || _slots == null)
                return;

            var weapon = _gameEntity.Weapon;

            var selectedSlot =
                weapon != null && weapon.HasWeapon
                    ? _slots.FirstOrDefault(slot =>
                        slot != null &&
                        slot.ItemData != null &&
                        slot.ItemData == weapon.WeaponData)
                    : null;

            foreach (var slot in _slots)
            {
                if (slot != null)
                    slot.SetSelected(slot == selectedSlot);
            }
        }

        void OnGameEntityDamaged(
            GameEntity inflictor,
            int damage)
        {
            UpdateHealthBar();
        }

        void OnItemAdded(InventoryItem item)
        {
            var slot = _slots.FirstOrDefault(
                slot => !slot.ItemData);

            slot?.SetItem(item.ItemData);
        }

        void OnItemRemoved(InventoryItem item)
        {
            var slot = _slots.FirstOrDefault(
                slot => slot.ItemData == item.ItemData);

            slot?.DropItem();
        }
    }
}