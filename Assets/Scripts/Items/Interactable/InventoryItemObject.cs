using UnityEngine;

namespace TheNorth.Items
{
    /// <summary>
    /// Компонент представляет <see cref="InventoryItem"/> в виде объекта Unity
    /// </summary>
    public class InventoryItemObject : Interactable
    {
        [Header("Item")]
        [SerializeField] InventoryItem _item;

        public InventoryItem Item => _item;

        public override void Interact(Interactor interactor)
        {
            interactor.Creature.Inventory.AddItem(_item);
            Destroy(gameObject); // TODO: После создания ObjectPool, вместо этого выключать и перемещать в пул
        }
        public override void ShowInfo()
        {
            throw new System.NotImplementedException();
        }
    }
}
