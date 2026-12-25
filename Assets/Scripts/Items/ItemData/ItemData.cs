using System;
using UnityEngine;

namespace TheNorth.Items
{
    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Legendary,
    }

    [Flags]
    public enum ItemInteractions
    {
        None    = 0,
        Use     = 1 << 0,
        Equip   = 1 << 1,
        Drop    = 1 << 2,
        All     = ~(~0 << 4)
    }

    [CreateAssetMenu(fileName = "NewItem", menuName = "The North/Inventory/Item Data", order = 0)]
    public class ItemData : ScriptableObject
    {
        [Header("Item Data")]
        [SerializeField] protected string _idName;
        [SerializeField] protected string _name;
        [SerializeField, Multiline] protected string _description;
        [SerializeField] protected ItemRarity _rarity;
        [SerializeField] protected ItemInteractions _interactions;
        [SerializeField] protected Sprite _icon;
        [SerializeField] protected GameObject _model;
        [SerializeField] protected GameObject _itemObjectPrefab;

        [SerializeField] private bool _hideFromHotbar;

        public bool HideFromHotbar => _hideFromHotbar;
        public string IdName => _idName;
        public string Name => _name;
        public string Description => _description;
        public ItemRarity Rarity => _rarity;
        public ItemInteractions Interactions => _interactions;
        public Sprite Icon => _icon;
        public GameObject Model => _model;
        public GameObject Prefab => _itemObjectPrefab;

        protected virtual void Reset()
        {
            _idName = "item_";
        }
    }
}
