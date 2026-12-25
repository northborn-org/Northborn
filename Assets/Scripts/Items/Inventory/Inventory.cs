using System;
using UnityEngine;

namespace TheNorth.Items
{
    /// <summary>
    /// Контейнер с предметами + экипированные предметы из контейнера
    /// </summary>
    [Serializable]
    public class Inventory : ItemContainer
    {
        [SerializeField] protected InvEquipment _equipment = new();

        public Inventory()
        {
            ItemRemoved += OnInventoryItemRemoved;
        }
        ~Inventory()
        {
            ItemRemoved -= OnInventoryItemRemoved;
        }

        public event Action EquipmentChanged;

        public InvEquipment Equipment => _equipment;

        public bool IsEquipped(ItemData itemData)
        {
            return itemData == _equipment.PrimaryWeaponSlot
                   || itemData == _equipment.SecondaryWeaponSlot
                   || itemData == _equipment.HelmetSlot
                   || itemData == _equipment.ArmorSlot;
        }
        public void EquipPrimary(WeaponData weaponData)
        {
            if (weaponData != null)
            {
                if (TryGetItem(weaponData, out InventoryItem value))
                {
                    _equipment.PrimaryWeaponSlot = value.ItemData as WeaponData;
                    EquipmentChanged?.Invoke();
                }
            }
        }
        public void EquipSecondary(WeaponData weaponData)
        {
            if (weaponData != null)
            {
                if (TryGetItem(weaponData, out InventoryItem value))
                {
                    _equipment.SecondaryWeaponSlot = value.ItemData as WeaponData;
                    EquipmentChanged?.Invoke();
                }
            }
        }
        public void EquipHelmet(ArmorData helmetData)
        {
            if (helmetData != null)
            {
                if (TryGetItem(helmetData, out InventoryItem value))
                {
                    _equipment.HelmetSlot = value.ItemData as ArmorData;
                    EquipmentChanged?.Invoke();
                }
            }
        }
        public void EquipArmor(ArmorData armorData)
        {
            if (armorData != null)
            {
                if (TryGetItem(armorData, out InventoryItem value))
                {
                    _equipment.ArmorSlot = value.ItemData as ArmorData;
                    EquipmentChanged?.Invoke();
                }
            }
        }
        public void UnequipPrimary()
        {
            _equipment.PrimaryWeaponSlot = null;
            EquipmentChanged?.Invoke();
        }
        public void UnequipSecondary()
        {
            _equipment.SecondaryWeaponSlot = null;
            EquipmentChanged?.Invoke();
        }
        public void UnequipHelmet()
        {
            _equipment.HelmetSlot = null;
            EquipmentChanged?.Invoke();
        }
        public void UnequipArmor()
        {
            _equipment.ArmorSlot = null;
            EquipmentChanged?.Invoke();
        }
        
        private void OnInventoryItemRemoved(InventoryItem obj)
        {
            if (obj.ItemData == _equipment.PrimaryWeaponSlot)
                UnequipPrimary();
            if (obj.ItemData == _equipment.SecondaryWeaponSlot)
                UnequipSecondary();
            if (obj.ItemData == _equipment.HelmetSlot)
                UnequipHelmet();
            if (obj.ItemData == _equipment.ArmorSlot)
                UnequipArmor();
        }

        /// <summary>
        /// Представляет экипировку для <see cref="Inventory"/>
        /// <br> Возможно сделать реализацию лучше </br>
        /// </summary>
        [Serializable]
        public class InvEquipment
        {
            [SerializeField] private WeaponData _primary;
            [SerializeField] private WeaponData _secondary;
            [SerializeField] private ArmorData _helmet;
            [SerializeField] private ArmorData _armor;

            public event Action PrimaryChanged;
            public event Action SecondaryChanged;
            public event Action HelmetChanged;
            public event Action ArmorChanged;

            public WeaponData PrimaryWeaponSlot
            {
                get => _primary;
                set
                {
                    _primary = value;
                    PrimaryChanged?.Invoke();
                }
            }
            public WeaponData SecondaryWeaponSlot
            {
                get => _secondary;
                set
                {
                    _secondary = value;
                    SecondaryChanged?.Invoke();
                }
            }
            public ArmorData HelmetSlot
            {
                get => _helmet;
                set
                {
                    _helmet = value;
                    HelmetChanged?.Invoke();
                }
            }
            public ArmorData ArmorSlot
            {
                get => _armor;
                set
                {
                    _armor = value;
                    ArmorChanged?.Invoke();
                }
            }
            public int Protection => (_helmet != null ? _helmet.Protection : 0)
                                     + (_armor != null ? _armor.Protection : 0);
        }
    }
}
