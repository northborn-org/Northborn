using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Каталог подсказок для Yarn-команды hint show/hide.
    /// Лежит в Resources/DialogueHintCatalog.asset; id → префаб подсказки.
    /// </summary>
    [CreateAssetMenu(menuName = "The North/Dialogue/Hint Catalog", fileName = "DialogueHintCatalog")]
    public class DialogueHintCatalog : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [SerializeField] private string _id;
            [SerializeField] private GameObject _prefab;

            public string Id => _id;
            public GameObject Prefab => _prefab;
        }

        [SerializeField] private Entry[] _entries = Array.Empty<Entry>();

        public GameObject Find(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            string key = id.Trim();

            foreach (Entry entry in _entries)
            {
                if (entry != null && entry.Prefab != null &&
                    string.Equals(entry.Id, key, StringComparison.OrdinalIgnoreCase))
                    return entry.Prefab;
            }

            return null;
        }
    }
}
