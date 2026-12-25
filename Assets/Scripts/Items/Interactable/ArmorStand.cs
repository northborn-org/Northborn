using NaughtyAttributes;
using UnityEngine;

namespace TheNorth.Items
{
    /// <summary>
    /// Стойка при клике меняется надетой броней с игроком
    /// </summary>
    public class ArmorStandObject : Interactable
    {
        [Header("Armor Stand")]
        [SerializeField] private ArmorData _helmetSlot;
        [SerializeField] private ArmorData _armorSlot;

        [Header("Dynamic Fields")]
        [SerializeField, ReadOnly] private ArmorData _currentHelmet;
        [SerializeField, ReadOnly] private ArmorData _currentArmor;

        public ArmorData CurrentHelmet => _currentHelmet;
        public ArmorData CurrentArmor => _currentArmor;

        protected override void Start()
        {
            base.Start();
            _currentHelmet = _helmetSlot;
            _currentArmor = _armorSlot;
        }

        public override void Interact(Interactor interactor)
        {
            Inventory inventory = interactor.Creature.Inventory;

            SwapHelmet(inventory);
            SwapArmor(inventory);
        }

        public override void ShowInfo()
        {
            throw new System.NotImplementedException();
        }

        private void SwapHelmet(Inventory inventory)
        {
            ArmorData playerHelmet = inventory.Equipment.HelmetSlot;

            if (_currentHelmet != null)
            {
                inventory.AddItem(_currentHelmet);
                inventory.EquipHelmet(_currentHelmet);
            }
            else
            {
                inventory.UnequipHelmet();
            }

            if (playerHelmet != null)
            {
                inventory.RemoveItem(playerHelmet);
            }

            _currentHelmet = playerHelmet;
        }

        private void SwapArmor(Inventory inventory)
        {
            ArmorData playerArmor = inventory.Equipment.ArmorSlot;

            if (_currentArmor != null)
            {
                inventory.AddItem(_currentArmor);
                inventory.EquipArmor(_currentArmor);
            }
            else
            {
                inventory.UnequipArmor();
            }

            if (playerArmor != null)
            {
                inventory.RemoveItem(playerArmor);
            }

            _currentArmor = playerArmor;
        }
    }
}
