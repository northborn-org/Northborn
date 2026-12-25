using System;
using TheNorth.Items;
using UnityEngine;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Реестр предметов для Yarn-команды give_item.
    /// Лежит в Resources/DialogueItemDatabase.asset. Поиск по IdName, имени или имени ассета.
    /// </summary>
    [CreateAssetMenu(menuName = "The North/Dialogue/Item Database", fileName = "DialogueItemDatabase")]
    public class DialogueItemDatabase : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [SerializeField] private string _id;
            [SerializeField] private ItemData _item;

            public string Id => _id;
            public ItemData Item => _item;
        }

        [SerializeField] private ItemData[] _items = Array.Empty<ItemData>();
        [SerializeField] private Entry[] _aliases = Array.Empty<Entry>();

        public ItemData Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            string key = id.Trim();

            foreach (Entry entry in _aliases)
            {
                if (entry != null && entry.Item != null &&
                    string.Equals(entry.Id, key, StringComparison.OrdinalIgnoreCase))
                    return entry.Item;
            }

            foreach (ItemData item in _items)
            {
                if (item == null) continue;
                if (string.Equals(item.IdName, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(item.name, key, StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(item.Name, key, StringComparison.OrdinalIgnoreCase))
                    return item;
            }

            return null;
        }
    }
}
