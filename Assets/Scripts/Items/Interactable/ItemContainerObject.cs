using System.Collections.Generic;
using NaughtyAttributes;
using UnityEngine;

namespace TheNorth.Items
{
    /// <summary>
    /// Компонент представляет <see cref="ItemContainer"/> в виде объекта Unity
    /// </summary>
    public class ItemContainerObject : Interactable
    {
        [Header("Item Container")]
        [SerializeField] ItemContainer _startContainer = new();

        [Header("Dinamic Fields")]
        [SerializeField, ReadOnly] ItemContainer _itemContainer = new();

        public IReadOnlyList<InventoryItem> Container => _itemContainer.Container;

        protected override void Start()
        {
            base.Start();
            foreach (InventoryItem item in _startContainer.Container)
            {
                if (item.ItemData != null)
                    _itemContainer.AddItem(item);
            }
        }

        public override void Interact(Interactor interactor)
        {
            while (_itemContainer.Container.Count != 0)
            {
                interactor.Creature.Inventory.TakeItemFrom(_itemContainer, _itemContainer.Container[0]);
            }

            // TODO: exchange inventory menu
            Debug.Log("ItemContainerObject.Interact() {Show exchange inventory menu}");
        }
        public override void ShowInfo()
        {
            throw new System.NotImplementedException();
        }
    }
}