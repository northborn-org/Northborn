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
    /// <br> Рисует HealthBar, StaminaBar и панель экипировки </br>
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
        private StaminaSystem _stamina;

        [Header("Equipment Bar")]
        [SerializeField] private GameObject _equippedBar;
        private List<SlotHUD> _slots;

        void OnEnable()
        {
            _stamina = _gameEntity.GetComponent<StaminaSystem>();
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
        void Start()
        {
            UpdateHealthBar();
        }

        private void Update()
        {
            // У StaminaSystem нет событий, поэтому обновляем каждый кадр.
            // Вызов стоит в начале, чтобы его не пропустил return ниже.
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
            if (_stamina == null)
                return;

            if (_staminaBarSlider != null)
                _staminaBarSlider.value = _stamina.CurrentStamina / _stamina.MaxStamina;

            if (_staminaBarText != null)
                _staminaBarText.text = $"{Mathf.FloorToInt(_stamina.CurrentStamina)}";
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
