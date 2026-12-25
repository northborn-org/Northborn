using System;
using NaughtyAttributes;
using UnityEngine;

namespace TheNorth.GameEntities
{
    public enum CharacterFaction
    {
        Default,
        Viking,
    }

    public class Character : Creature
    {
        [HorizontalLine(color: EColor.Yellow)]
        [Header("Character Settings")]
        [SerializeField] protected CharacterFaction _faction = CharacterFaction.Default;
        [SerializeField] private bool _isLogChangeFaction = false;

        public event Action<CharacterFaction> FactionChanged;

        public CharacterFaction Faction => _faction;

        public void ChangeFaction(CharacterFaction newFaction)
        {
            _faction = newFaction;
            FactionChanged?.Invoke(newFaction);

            if (_isLogChangeFaction)
                LogChangeFaction(newFaction);
        }

        private void LogChangeFaction(CharacterFaction newFaction)
        {
            string message = $"<b>{gameObject.name}</b>{{{gameObject.GetInstanceID()}}} changed faction to <b>{newFaction}</b>";
            Debug.Log(message);
        }
    }
}
