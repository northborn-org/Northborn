using UnityEngine;

namespace TheNorth.GameEntities
{
    public class NPC : Character
    {
        [Header("NPC Settings")]
        [SerializeField] private AttitudeToFactionData _relationship;

        [Header("NPC Health")]
        [SerializeField, Min(1)] private int _normalHealth = 10000;
        [SerializeField, Min(1)] private int _duelHealth = 100;

        private bool _duelMode;

        protected override void Awake()
        {
            base.Awake();

            _maxHealth = _normalHealth;
            RestoreHealth();
        }

        public void SetDuelMode(bool enabled)
        {
            if (_duelMode == enabled)
                return;

            _duelMode = enabled;
            _maxHealth = enabled ? _duelHealth : _normalHealth;

            RestoreHealth();
        }
    }
}