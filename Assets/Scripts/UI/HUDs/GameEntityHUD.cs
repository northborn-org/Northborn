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
    /// <summary>
    /// Рисует и обновляет Head-Up Display некой <see cref="GameEntity"/>
    /// <br> Пока рисует только HealthBar </br>
    /// </summary>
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

        void OnEnable()
        {
            _slots = _equippedBar.GetComponentsInChildren<SlotHUD>().ToList();
            _gameEntity.Damaged += OnGameEntityDamaged;
            _gameEntity.Inventory.ItemAdded += OnItemAdded;
            _gameEntity.Inventory.ItemRemoved += OnItemRemoved;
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

            var index = 0;
            var isAlphaButtonPressed = false;

            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                index = 0;
                isAlphaButtonPressed = true;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                index = 1;
                isAlphaButtonPressed = true;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha3))
            {
                index = 2;
                isAlphaButtonPressed = true;
            }
            else if (Input.GetKeyDown(KeyCode.Alpha4))
            {
                index = 3;
                isAlphaButtonPressed = true;
            }

            if (isAlphaButtonPressed)
            {
                var slot = _slots[index];
                if (slot == null)
                    return;

                var item = _gameEntity.Inventory.Container.FirstOrDefault(data => data.ItemData == slot.ItemData);

                if (item != null)
                {
                    var weaponData = item.ItemData as WeaponData;
                    _gameEntity.Inventory.EquipPrimary(weaponData);
                }
            }
        }

        public void UpdateHealthBar()
        {
            _healthBarSlider.value = _gameEntity.HealthValue;
            _healthBarText.text = $"{_gameEntity.Health}";
        }

        public void UpdateStaminaBar()
        {
            if (_gameEntity == null || _gameEntity.StaminaSystem == null)
                return;

            _staminaBarSlider.value =
                _gameEntity.StaminaSystem.StaminaValue;

            _staminaBarText.text =
                $"{Mathf.CeilToInt(_gameEntity.StaminaSystem.CurrentStamina)}";
        }

        void OnGameEntityDamaged(GameEntity inflictor, int damage)
        {
            UpdateHealthBar();
        }

        void OnItemAdded(InventoryItem item)
        {
            var slot = _slots.FirstOrDefault(slot => !slot.ItemData);
            slot?.SetItem(item.ItemData);
        }

        void OnItemRemoved(InventoryItem item)
        {
            var slot = _slots.FirstOrDefault(slot => slot.ItemData == item.ItemData);
            slot?.DropItem();
        }
    }
}
