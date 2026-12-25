using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Items
{
    /// <summary>
    /// Контейнер с предметами
    /// <br> Может представлять содержимое ящика с лутом </br>
    /// </summary>
    [Serializable]
    public class ItemContainer
    {
        [SerializeField] protected List<InventoryItem> _container = new();
        protected readonly Dictionary<ItemData, InventoryItem> _itemDictionary = new();

        public event Action<InventoryItem> ItemAdded;
        public event Action<InventoryItem> ItemRemoved;

        public IReadOnlyList<InventoryItem> Container => _container.AsReadOnly();

        public void DropItem(ItemData itemData, Vector3 position, Transform parentTransform)
        {
            RemoveItem(itemData);
            if (parentTransform == null)
                UnityEngine.Object.Instantiate(itemData.Prefab, position, Quaternion.identity);
            else
                UnityEngine.Object.Instantiate(itemData.Prefab, position, Quaternion.identity, parentTransform);
        }
        public void TakeItemFrom(ItemContainer fromContainer, InventoryItem inventoryItem)
        {
            TakeItemFrom(fromContainer, inventoryItem.ItemData, inventoryItem.Amount);
        }
        public void TakeItemFrom(ItemContainer fromContainer, ItemData itemData, int amount = 1)
        {
            if (fromContainer.TryGetItem(itemData, out _))
            {
                AddItem(itemData, amount);
                fromContainer.RemoveItem(itemData, amount);
            }
        }
        public bool TryGetItem(ItemData itemData, out InventoryItem value)
        {
            if (_itemDictionary.TryGetValue(itemData, out InventoryItem item))
            {
                value = item;
                return true;
            }

            value = item;
            return false;
        }
        public void AddItem(InventoryItem inventoryItem)
        {
            AddItem(inventoryItem.ItemData, inventoryItem.Amount);
        }
        public void AddItem(ItemData itemData, int amount = 1)
        {
            if (_itemDictionary.TryGetValue(itemData, out InventoryItem item))
            {
                item.Add(amount);
            }
            else
            {
                InventoryItem newItem = new(itemData, amount);
                _container.Add(newItem);
                _itemDictionary.Add(itemData, newItem);
                item = newItem;
            }

            ItemAdded?.Invoke(item);
        }
        public void RemoveItem(InventoryItem inventoryItem)
        {
            RemoveItem(inventoryItem.ItemData, inventoryItem.Amount);
        }
        public void RemoveItem(ItemData itemData, int amount = 1)
        {
            if (_itemDictionary.TryGetValue(itemData, out InventoryItem item))
            {
                item.Remove(amount);

                if (item.Amount <= 0)
                {
                    _container.Remove(item);
                    _itemDictionary.Remove(itemData);
                }

                ItemRemoved?.Invoke(item);
            }
        }
    }
}
