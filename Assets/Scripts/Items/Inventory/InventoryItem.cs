using System;
using UnityEngine;

namespace TheNorth.Items
{
    [Serializable]
    public class InventoryItem
    {
        [SerializeField] private ItemData _itemData;
        [SerializeField, Min(1)] private int _amount;

        public InventoryItem(ItemData itemData, int amount)
        {
            _itemData = itemData != null ? itemData : throw new ArgumentNullException(nameof(itemData));
            _amount = amount > 0 ? amount : throw new ArgumentOutOfRangeException(nameof(amount), $"Value should be greater than 0.");
        }

        public ItemData ItemData => _itemData;
        public int Amount => _amount;

        public void Add(int amount = 1)
        {
            _amount += amount;
        }
        public void Remove(int amount = 1)
        {
            _amount -= amount;
        }
    }
}
