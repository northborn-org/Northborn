using System;
using UnityEngine;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Данные экрана карты (раздел 4.3 дизайн-дока): список деревень, их подписи,
    /// позиции маркеров на карте и переменные прочитанности.
    /// Лежит в Resources/DialogueMapDatabase.asset.
    /// </summary>
    [CreateAssetMenu(menuName = "The North/Dialogue/Map Database", fileName = "DialogueMapDatabase")]
    public class DialogueMapDatabase : ScriptableObject
    {
        [Serializable]
        public class Village
        {
            [SerializeField] private string _id;
            [SerializeField] private string _displayName;
            [SerializeField] private string[] _aliases = Array.Empty<string>();
            [Tooltip("Позиция маркера в долях экрана: x слева направо, y снизу вверх.")]
            [SerializeField] private Vector2 _position = new Vector2(0.5f, 0.6f);
            [Tooltip("Переменная Yarn, которая становится true после рассказа о деревне.")]
            [SerializeField] private string _readVariable;

            public string Id => _id;
            public string DisplayName => _displayName;
            public Vector2 Position => _position;
            public string ReadVariable => _readVariable;
            public string[] Aliases => _aliases;

            public bool Matches(string optionText)
            {
                if (string.IsNullOrWhiteSpace(optionText)) return false;
                string normalized = Normalize(optionText);

                if (!string.IsNullOrWhiteSpace(_displayName) &&
                    normalized.Contains(Normalize(_displayName)))
                    return true;

                if (_aliases == null) return false;
                foreach (string alias in _aliases)
                {
                    if (!string.IsNullOrWhiteSpace(alias) && normalized.Contains(Normalize(alias)))
                        return true;
                }

                return false;
            }
        }

        [SerializeField] private string _title = "Карта окрестностей";
        [SerializeField] private Village[] _villages = Array.Empty<Village>();

        public string Title => _title;
        public Village[] Villages => _villages;

        public Village FindByOptionText(string optionText)
        {
            if (_villages == null) return null;
            foreach (Village village in _villages)
            {
                if (village != null && village.Matches(optionText)) return village;
            }
            return null;
        }

        private static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text)) return string.Empty;
            return text.Trim().ToLowerInvariant().Replace('ё', 'е');
        }
    }
}
