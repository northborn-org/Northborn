using TheNorth.Attributes;
using TheNorth.GameEntities;
using TheNorth.Items;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Quest.Tasks
{
    [TaskInfo]
    public class SwordDuelTask : TutorialStageTask
    {
        [Header("Сцена")]
        [SerializeField] private string _opponentId = "reivnir";

        [Header("Правила дуэли")]
        [SerializeField] private string _resultVariable = "$sword_result";
        [Tooltip("Бой начнётся, когда это оружие окажется в руках. Пусто — сразу.")]
        [SerializeField] private WeaponData _requiredWeapon;
        [SerializeField, Min(1)] private int _healthToStop = 1;
        [SerializeField, Min(1f)] private float _noDamageTimeout = 60f;

        [Header("Оружие противника")]
        [SerializeField] private WeaponData _opponentWeapon;

        private TrainingOpponent _opponent;
        private GameEntity _opponentEntity;
        private PlayerEntity _player;
        private VariableStorageBehaviour _storage;
        private WeaponData _weaponAtBind;

        private float _sinceLastDamageDealt;
        private bool _roundEnded;
        private bool _fightStarted;

        protected override void Bind()
        {
            _roundEnded = false;
            _fightStarted = false;
            _sinceLastDamageDealt = 0f;

            _opponent = TrainingOpponent.Get(_opponentId);
            if (_opponent == null)
            {
                Debug.LogError($"SwordDuelTask: противник '{_opponentId}' не найден.", this);
                return;
            }

            _opponent.SheatheWeapon();

            _player = PlayerEntity.Instance;
            if (_player == null)
            {
                Debug.LogError("SwordDuelTask: PlayerEntity.Instance == null.", this);
                return;
            }

            _weaponAtBind = _player.Weapon != null
                ? _player.Weapon.WeaponData : null;

            if (_requiredWeapon == null)
            {
                Debug.LogError("SwordDuelTask: не задано Required Weapon — " +
                               "бой начнётся только когда игрок сменит оружие", this);
            }

            _opponentEntity = _opponent.Creature;
            if (_opponentEntity == null)
            {
                Debug.LogError($"SwordDuelTask: у противника '{_opponentId}' нет Creature.", this);
                return;
            }

            _storage = FindFirstObjectByType<VariableStorageBehaviour>();

            _opponentEntity.RestoreHealth();
            _player.RestoreHealth();

            _opponentEntity.MinHealth = _healthToStop;
            _player.MinHealth = _healthToStop;

            _opponentEntity.Damaged += OnOpponentDamaged;
            _player.Damaged += OnPlayerDamaged;

            if (HasRequiredWeapon())
            {
                StartFight();
                return;
            }

            _player.Inventory.EquipmentChanged += OnEquipmentChanged;

            Debug.Log($"[Sword] ждём в руках '{(_requiredWeapon != null ? _requiredWeapon.name : "любое оружие")}'", this);
        }

        protected override void Unbind()
        {
            if (_opponentEntity != null)
            {
                _opponentEntity.Damaged -= OnOpponentDamaged;
                _opponentEntity.MinHealth = 0;

                if (_opponentEntity is NPC npc)
                    npc.SetDuelMode(false);
            }

            if (_player != null)
            {
                _player.Damaged -= OnPlayerDamaged;
                _player.MinHealth = 0;
                _player.Inventory.EquipmentChanged -= OnEquipmentChanged;
            }

            _opponent?.SetAggressive(false);
        }

        public override void Tick(float deltaTime)
        {
            if (_roundEnded || !_fightStarted) return;

            _sinceLastDamageDealt += deltaTime;

            if (_sinceLastDamageDealt >= _noDamageTimeout)
            {
                Debug.Log($"[Sword] {_noDamageTimeout:F0} с без урона — ветка «боишься»", this);
                EndRound(false, "flee");
            }
        }

        private bool HasRequiredWeapon()
        {
            if (_player == null || _player.Weapon == null)
                return false;

            WeaponData current = _player.Weapon.WeaponData;

            if (current == null)
                return false;

            if (_requiredWeapon != null)
                return current == _requiredWeapon;

            return current != _weaponAtBind;
        }

        private void OnEquipmentChanged()
        {
            if (_fightStarted || _roundEnded) return;
            if (!HasRequiredWeapon()) return;

            _player.Inventory.EquipmentChanged -= OnEquipmentChanged;
            StartFight();
        }

        private void StartFight()
        {
            if (_fightStarted) return;

            _fightStarted = true;
            _sinceLastDamageDealt = 0f;

            if (_opponentEntity is NPC npc)
                npc.SetDuelMode(true);

            _opponent?.EquipWeapon(_opponentWeapon);
            _opponent?.SetAggressive(true);

            Debug.Log("[Sword] бой начался", this);
        }

        private void OnOpponentDamaged(GameEntity inflictor, int damage)
        {
            if (_roundEnded || !_fightStarted) return;
            if (inflictor != (GameEntity)_player) return;

            _sinceLastDamageDealt = 0f;

            if (_opponentEntity.Health <= _healthToStop)
                EndRound(true, "win");
        }

        private void OnPlayerDamaged(GameEntity inflictor, int damage)
        {
            if (_roundEnded || !_fightStarted) return;

            if (_player.Health <= _healthToStop)
                EndRound(false, "lose");
        }

        private void EndRound(bool isWin, string result)
        {
            if (_roundEnded) return;

            _roundEnded = true;

            _opponent?.SetAggressive(false);
            _opponent?.SheatheWeapon();

            if (_opponentEntity is NPC npc)
                npc.SetDuelMode(false);

            _storage?.SetValue(_resultVariable, result);

            Debug.Log($"[Sword] раунд окончен: {result}", this);
            FinishRound(isWin);
        }
    }
}