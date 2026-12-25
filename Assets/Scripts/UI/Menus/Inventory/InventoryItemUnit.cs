using NaughtyAttributes;
using TheNorth.Items;
using UnityEngine;

namespace TheNorth.UI
{
    public class InventoryItemUnit : MonoBehaviour
    {
        [SerializeField, ReadOnly] InventoryMenu _inventoryMenu;
        [SerializeField, ReadOnly] ItemData _itemData;

        [Header("Buttons")]
        [SerializeField] RectTransform _useButton;
        [SerializeField] RectTransform _equipButton;
        [SerializeField] RectTransform _dropButton;
        [SerializeField] RectTransform _dropAllButton;

        public InventoryMenu InventoryMenu { get => _inventoryMenu; set => _inventoryMenu = value; }
        public ItemData ItemData { get => _itemData; set => _itemData = value; }

        void Start()
        {
            if (_itemData != null)
            {
                _useButton.gameObject.SetActive(_itemData.Interactions.HasFlag(ItemInteractions.Use));
                _equipButton.gameObject.SetActive(_itemData.Interactions.HasFlag(ItemInteractions.Equip));
                _dropButton.gameObject.SetActive(_itemData.Interactions.HasFlag(ItemInteractions.Drop));
                _dropAllButton.gameObject.SetActive(_itemData.Interactions.HasFlag(ItemInteractions.Drop));
            }
        }

        public void Button_SelectItem()
        {
            _inventoryMenu.SelectItem(_itemData);
        }
        public void Button_UseItem()
        {
            throw new System.NotImplementedException();
        }
        public void Button_EquipItem()
        {
            _inventoryMenu.Creature.Inventory.EquipPrimary(_itemData as WeaponData);
        }
        public void Button_DropItem()
        {
            _inventoryMenu.Creature.Inventory.DropItem(_itemData,
                                                       Random.insideUnitSphere + _inventoryMenu.Creature.Eyes.position + _inventoryMenu.Creature.Eyes.transform.forward * 1.5f,
                                                       _inventoryMenu.ItemsParent);
        }
        public void Button_DropAllItem()
        {
            while (_inventoryMenu.Creature.Inventory.TryGetItem(_itemData, out _))
                Button_DropItem();
        }
    }
}
