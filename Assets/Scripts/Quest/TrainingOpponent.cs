
using System.Collections;
using System.Collections.Generic;
using TheNorth.GameEntities;
using UnityEngine;
using UnityEngine.AI;
using TheNorth.Items;

namespace TheNorth.Quest
{
    [RequireComponent(typeof(Creature))]
    public class TrainingOpponent : MonoBehaviour
    {
        public enum CombatState
        {
            Idle,
            Preparing,
            Fighting,
            Attacking,
            Blocking
        }

        [SerializeField] private string _id = "reivnir";
        [SerializeField] private float _attackRange = 2.2f;
        [SerializeField] private float _attackCooldown = 2f;
        [SerializeField] private float _turnSpeed = 8f;

        [Header("Combat Movement")]
        [SerializeField] private float _stopDistance = 1.9f;
        [SerializeField] private float _repathInterval = 0.25f;

        [Header("Combat Start")]
        [SerializeField, Min(0f)] private float _combatStartDelay = 3f;

        [Header("Attack Timing")]
        [SerializeField, Min(0f)] private float _hitDelay = 1f;
        [SerializeField, Min(0.1f)] private float _attackAnimationDuration = 1.2f;

        [Header("Block")]
        [SerializeField, Range(0f, 1f)] private float _blockChance = 0.5f;
        [SerializeField, Min(0.1f)] private float _blockDuration = 2f;

        [Header("Current State (runtime)")]
        [SerializeField] private CombatState _state = CombatState.Idle;

        [Header("Оружие дуэли")]
        [SerializeField] private WeaponData _defaultWeapon;

        private static readonly Dictionary<string, TrainingOpponent> s_all = new();
        private static readonly int AttackTrigger = Animator.StringToHash("Attack");
        private static readonly int BlockTrigger = Animator.StringToHash("Block");
        private static readonly int SpeedParameter = Animator.StringToHash("Speed");

        private Creature _creature;
        private Animator _animator;
        private NavMeshAgent _agent;
        private Coroutine _attackRoutine;
        private Coroutine _blockRoutine;
        private float _cooldown;
        private float _repathTimer;
        private float _combatStartRemaining;
        private bool _warnedNavMesh;

        public string Id => _id;
        public CombatState State => _state;
        public bool IsAggressive =>
            _state == CombatState.Fighting ||
            _state == CombatState.Attacking ||
            _state == CombatState.Blocking;

        public Creature Creature =>
            _creature != null ? _creature : _creature = GetComponent<Creature>();

        public static TrainingOpponent Get(string id)
        {
            id = id.ToLowerInvariant();

            if (s_all.TryGetValue(id, out var cached) && cached != null)
                return cached;

            var all = FindObjectsByType<TrainingOpponent>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

            foreach (var opponent in all)
            {
                if (opponent.Id.ToLowerInvariant() != id)
                    continue;

                s_all[id] = opponent;
                return opponent;
            }

            Debug.LogError($"TrainingOpponent: противник '{id}' не найден.");
            return null;
        }

        private void Awake()
        {
            _creature = GetComponent<Creature>();
            _animator = GetComponentInChildren<Animator>(true);
            _agent = GetComponent<NavMeshAgent>();
            _state = CombatState.Idle;

            if (_agent != null)
            {
                _agent.updateRotation = false;
                _agent.stoppingDistance = _stopDistance;
            }

            if (_animator != null)
                _animator.applyRootMotion = false;

            s_all[_id.ToLowerInvariant()] = this;
        }

        private void OnEnable()
        {
            if (_creature == null)
                _creature = GetComponent<Creature>();

            _creature.DamageBlockRequested += TryBlockIncomingDamage;
        }

        private void OnDisable()
        {
            _creature.DamageBlockRequested -= TryBlockIncomingDamage;
            StopCombat();
        }

        private void OnDestroy()
        {
            string key = _id.ToLowerInvariant();

            if (s_all.TryGetValue(key, out var opponent) && opponent == this)
                s_all.Remove(key);
        }

        // Удобные команды для квеста или адаптера диалоговой системы.
        public void StartCombat()
        {
            if (_state != CombatState.Idle)
                return;

            _cooldown = 0f;
            _repathTimer = 0f;
            StopMoving();

            if (_combatStartDelay <= 0f)
            {
                _state = CombatState.Fighting;
            }
            else
            {
                _combatStartRemaining = _combatStartDelay;
                _state = CombatState.Preparing;
            }
        }

        public void StopCombat()
        {
            CancelAttack();
            CancelBlock();
            _combatStartRemaining = 0f;
            _cooldown = 0f;
            _state = CombatState.Idle;
            StopMoving();

            if (_animator != null)
            {
                _animator.ResetTrigger(AttackTrigger);
                _animator.ResetTrigger(BlockTrigger);
            }
        }

        // Совместимость с существующим SwordDuelTask.
        public void SetAggressive(bool aggressive)
        {
            if (aggressive)
                StartCombat();
            else
                StopCombat();
        }

        private void CancelAttack()
        {
            if (_attackRoutine == null)
                return;

            StopCoroutine(_attackRoutine);
            _attackRoutine = null;
        }

        private void CancelBlock()
        {
            if (_blockRoutine == null)
                return;

            StopCoroutine(_blockRoutine);
            _blockRoutine = null;
        }

        private bool TryBlockIncomingDamage(GameEntity inflictor, int damage)
        {
            if (!IsAggressive ||
                inflictor == null ||
                inflictor != PlayerEntity.Instance ||
                _animator == null)
            {
                return false;
            }

            if (_state == CombatState.Blocking)
                return true;

            if (Random.value >= _blockChance)
                return false;

            CancelAttack();
            _state = CombatState.Blocking;
            StopMoving();

            _animator.ResetTrigger(AttackTrigger);
            _animator.SetTrigger(BlockTrigger);
            _blockRoutine = StartCoroutine(PerformBlock());
            return true;
        }

        private IEnumerator PerformBlock()
        {
            yield return new WaitForSeconds(_blockDuration);

            _blockRoutine = null;
            if (_state == CombatState.Blocking)
                _state = CombatState.Fighting;
        }

        private void StopMoving()
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                if (_agent.hasPath)
                    _agent.ResetPath();
            }

            if (_animator != null)
                _animator.SetFloat(SpeedParameter, 0f);
        }

        private void Update()
        {
            if (_state == CombatState.Preparing)
            {
                _combatStartRemaining -= Time.deltaTime;
                if (_combatStartRemaining <= 0f)
                    _state = CombatState.Fighting;
                return;
            }

            if (_state != CombatState.Fighting)
                return;

            _cooldown -= Time.deltaTime;

            var player = PlayerEntity.Instance;
            if (player == null)
            {
                StopMoving();
                return;
            }

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float distance = toPlayer.magnitude;
            bool chasing = distance > _stopDistance;

            bool canNavigate =
                _agent != null && _agent.enabled && _agent.isOnNavMesh;

            if (canNavigate)
            {
                if (chasing)
                {
                    _agent.isStopped = false;
                    _repathTimer -= Time.deltaTime;

                    if (_repathTimer <= 0f)
                    {
                        _agent.SetDestination(player.transform.position);
                        _repathTimer = _repathInterval;
                    }
                }
                else
                {
                    _agent.isStopped = true;
                    if (_agent.hasPath)
                        _agent.ResetPath();
                }
            }
            else if (!_warnedNavMesh)
            {
                Debug.LogWarning(
                    "TrainingOpponent: Reivnir не находится на NavMesh.", this);
                _warnedNavMesh = true;
            }

            if (_animator != null)
            {
                float speed = canNavigate && chasing
                    ? _agent.velocity.magnitude
                    : 0f;
                _animator.SetFloat(SpeedParameter, speed);
            }

            Vector3 lookDirection = toPlayer;
            if (canNavigate && chasing && _agent.hasPath)
            {
                lookDirection = _agent.steeringTarget - transform.position;
                lookDirection.y = 0f;
            }

            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation = Quaternion.LookRotation(lookDirection);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    Time.deltaTime * _turnSpeed);
            }

            if (distance > _stopDistance || _cooldown > 0f)
                return;

            if (_animator == null ||
                _creature.Weapon == null ||
                !_creature.Weapon.HasWeapon ||
                !_creature.Weapon.IsAllowsAttack)
            {
                return;
            }

            _cooldown = _attackCooldown;
            _state = CombatState.Attacking;
            StopMoving();
            _animator.SetTrigger(AttackTrigger);
            _attackRoutine = StartCoroutine(PerformAttack());
        }

        private IEnumerator PerformAttack()
        {
            float hitTime = Mathf.Max(0f, _hitDelay);
            float totalTime = Mathf.Max(
                _attackAnimationDuration,
                hitTime + 0.05f);

            if (hitTime > 0f)
                yield return new WaitForSeconds(hitTime);
            else
                yield return null;

            if (_state == CombatState.Attacking)
            {
                var player = PlayerEntity.Instance;
                if (player != null)
                {
                    Vector3 toPlayer =
                        player.transform.position - transform.position;
                    toPlayer.y = 0f;

                    if (toPlayer.sqrMagnitude <= _attackRange * _attackRange)
                        _creature.TryAttack();
                }
            }

            yield return new WaitForSeconds(totalTime - hitTime);

            _attackRoutine = null;
            if (_state == CombatState.Attacking)
                _state = CombatState.Fighting;
        }

        /// <summary>Взять оружие в руки (создаёт модель через Creature.OnEquipmentChanged).</summary>
        public void EquipWeapon(WeaponData weapon)
        {
            if (_creature == null || weapon == null) return;

            var inventory = _creature.Inventory;

            if (!inventory.TryGetItem(weapon, out _))
                inventory.AddItem(weapon);

            inventory.EquipPrimary(weapon);
            _creature.ArmWeapon(true);

            Debug.Log($"[TrainingOpponent] {name}: в руках '{weapon.name}' ({weapon.GetType().Name})", this);
        }

        /// <summary>Убрать оружие (модель удаляется, атаковать нечем).</summary>
        public void SheatheWeapon()
        {
            if (_creature == null) return;

            _creature.Inventory.UnequipPrimary();
            _creature.ArmWeapon(false);

            Debug.Log($"[TrainingOpponent] {name}: оружие убрано", this);
        }
    }
}
