using System;
using UnityEngine;

namespace TheNorth.GameEntities
{
    [CreateAssetMenu(fileName = "NewAttitudeToFaction", menuName = "The North/Entity Utils/Attitude To Faction Data", order = 0)]
    public class AttitudeToFactionData : ScriptableObject
    {
        public Attitude[] Attitudes;

        private void OnValidate()
        {
            var factions = Enum.GetNames(typeof(CharacterFaction)).Length;
            Array.Resize(ref Attitudes, factions);
        }

        public bool Any(CharacterFaction faction, Attitude attitude)
        {
            var gameFaction = (byte)faction;
            return gameFaction < Attitudes.Length && (Attitudes[gameFaction] & attitude) != 0;
        }

        public enum Attitude
        {
            Neutral, // default for all entities
            Fearful,
            Hostile,
            Friendly,
        }
    }
}
