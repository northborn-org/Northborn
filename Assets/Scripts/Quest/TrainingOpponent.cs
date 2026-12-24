using System.Collections;
using System.Collections.Generic;
using TheNorth.GameEntities;
using TheNorth.Items;
using UnityEngine;
using UnityEngine.AI;

namespace TheNorth.Quest
{
    [RequireComponent(typeof(Creature))]
    [RequireComponent(typeof(StaminaSystem))]
    [RequireComponent(typeof(NavMeshAgent))]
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

        [SerializeField] private float _stopDistance = 2.1f;
        [SerializeField] private float _repathInterval = 0.25f;

        [Header("Combat Start")]

        [SerializeField, Min(0f)]
        private float _combatStartDelay = 3f;

        [Header("Attack Timing")]

        [SerializeField, Min(0.1f)]
        private float _attackAnimationDuration = 2.3f;

        [Header("Block")]

        [SerializeField, Range(0f, 1f)]
        private float _blockChance = 0.3f;

        [SerializeField, Min(0.1f)]
        private float _blockDuration = 1f;

        [Header("Выпад")]

        [SerializeField]
        private AnimationCurve _lungeCurve =
            AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [SerializeField, Min(0.1f)]
        private float _minimumPlayerDistance = 1.3f;

        [SerializeField, Range(0f, 90f)]
        private float _attackStartAngle = 15f;

        [Header("Интеллект противника")]

        [Tooltip("Вероятность выжидания при замахе игрока")]
        [SerializeField, Range(0f, 1f)]
        private float _reactionChance = 0.6f;

        [Tooltip("Задержка после завершения успешной атаки игрока")]
        [SerializeField, Min(0f)]
        private float _hitReactionDelay = 0.4f;

        [Tooltip("Дистанция реакции на замах игрока")]
        [SerializeField, Min(0f)]
        private float _reactionDistance = 3f;

        [Tooltip("Защита от постоянного подавления атаками")]
        [SerializeField, Min(0f)]
        private float _reactionCooldown = 3f;

        [Header("Current State (runtime)")]

        [SerializeField]
        private CombatState _state = CombatState.Idle;

        [SerializeField]
        private float _reactionTimer;

        [SerializeField]
        private bool _waitingForPlayerAttack;

        [Header("Оружие дуэли")]

        [SerializeField]
        private WeaponData _defaultWeapon;

        private static readonly Dictionary<string, TrainingOpponent>
            s_all = new();

        private static readonly int AttackTrigger =
            Animator.StringToHash("Attack");

        private static readonly int BlockTrigger =
            Animator.StringToHash("Block");

        private static readonly int SpeedParameter =
            Animator.StringToHash("Speed");

        private Creature _creature;
        private Animator _animator;
        private NavMeshAgent _agent;
        private StaminaSystem _stamina;

        private ReivnirAttackEventRelay _attackEvents;
        private MeleeAttackController _playerMelee;

        private bool _hitAppliedThisAttack;
        private bool _movementBlocked;
        private bool _playerWasAttacking;
        private bool _warnedNavMesh;

        private Coroutine _attackRoutine;
        private Coroutine _blockRoutine;

        private float _cooldown;
        private float _repathTimer;
        private float _combatStartRemaining;
        private float _reactionCooldownTimer;

        private Vector3 _attackDirection;
        private Quaternion _lockedRotation;
        private Transform _lockedAttackSource;

        private WeaponData _attackWeapon;

        public string Id => _id;

        public CombatState State => _state;

        public bool IsAggressive =>
            _state == CombatState.Fighting ||
            _state == CombatState.Attacking ||
            _state == CombatState.Blocking;

        public Creature Creature =>
            _creature != null
                ? _creature
                : _creature = GetComponent<Creature>();

        public static TrainingOpponent Get(string id)
        {
            id = id.ToLowerInvariant();

            if (s_all.TryGetValue(id, out var cached) &&
                cached != null)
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

            Debug.LogError(
                $"TrainingOpponent: противник '{id}' не найден.");

            return null;
        }

        private void Awake()
        {
            _creature = GetComponent<Creature>();

            _animator =
                GetComponentInChildren<Animator>(true);

            _agent = GetComponent<NavMeshAgent>();

            _stamina = GetComponent<StaminaSystem>();

            _attackEvents =
                GetComponentInChildren<ReivnirAttackEventRelay>(true);

            _state = CombatState.Idle;

            if (_agent != null)
            {
                _agent.updateRotation = false;
                _agent.stoppingDistance = _stopDistance;
            }

            if (_animator != null)
                _animator.applyRootMotion = false;

            GameObject attackSource =
                new GameObject("LockedNPCAttackSource");

            _lockedAttackSource = attackSource.transform;

            _lockedAttackSource.SetParent(transform, false);

            s_all[_id.ToLowerInvariant()] = this;
        }

        private void OnEnable()
        {
            if (_creature == null)
                _creature = GetComponent<Creature>();

            if (_attackEvents != null)
                _attackEvents.HitFrameReached += OnAttackHitFrame;

            _creature.DamageBlockRequested +=
                TryBlockIncomingDamage;

            _creature.Damaged += OnDamageReceived;
        }

        private void OnDisable()
        {
            if (_creature != null)
            {
                _creature.DamageBlockRequested -=
                    TryBlockIncomingDamage;

                _creature.Damaged -= OnDamageReceived;
            }

            if (_attackEvents != null)
                _attackEvents.HitFrameReached -= OnAttackHitFrame;

            StopCombat();
        }

        private void OnDestroy()
        {
            string key = _id.ToLowerInvariant();

            if (s_all.TryGetValue(key, out var opponent) &&
                opponent == this)
            {
                s_all.Remove(key);
            }
        }

        public void StartCombat()
        {
            if (_state != CombatState.Idle)
                return;

            _cooldown = 0f;
            _repathTimer = 0f;

            _reactionTimer = 0f;
            _reactionCooldownTimer = 0f;

            _waitingForPlayerAttack = false;
            _playerWasAttacking = false;

            var player = PlayerEntity.Instance;

            if (player != null)
            {
                _playerMelee =
                    player.GetComponent<MeleeAttackController>();
            }

            StopMoving();

            if (_stamina != null)
            {
                _stamina.SetAttacking(false);
                _stamina.SetBlocking(false);
                _stamina.RestoreStamina();
            }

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
            _reactionTimer = 0f;
            _reactionCooldownTimer = 0f;

            _waitingForPlayerAttack = false;
            _playerWasAttacking = false;

            _state = CombatState.Idle;

            StopMoving();

            if (_stamina != null)
            {
                _stamina.SetAttacking(false);
                _stamina.SetBlocking(false);
            }

            if (_animator != null)
            {
                _animator.ResetTrigger(AttackTrigger);
                _animator.ResetTrigger(BlockTrigger);
            }
        }

        public void SetAggressive(bool aggressive)
        {
            if (aggressive)
                StartCombat();
            else
                StopCombat();
        }

        private void CancelAttack()
        {
            if (_attackRoutine != null)
            {
                StopCoroutine(_attackRoutine);
                _attackRoutine = null;
            }

            _attackWeapon = null;

            if (_stamina != null)
                _stamina.SetAttacking(false);
        }

        private void CancelBlock()
        {
            if (_blockRoutine != null)
            {
                StopCoroutine(_blockRoutine);
                _blockRoutine = null;
            }

            if (_stamina != null)
                _stamina.SetBlocking(false);
        }

        // Реакция на успешное попадание игрока.
        private void OnDamageReceived(
            GameEntity inflictor,
            int damage)
        {
            if (_state != CombatState.Fighting)
                return;

            if (inflictor == null ||
                inflictor != PlayerEntity.Instance)
                return;

            if (damage <= 0)
                return;

            if (_playerMelee == null ||
                !_playerMelee.IsAttacking)
                return;

            // Не позволяем постоянно продлевать задержку.
            if (_reactionCooldownTimer > 0f)
                return;

            float remainingTime =
                _playerMelee.RemainingAttackTime;

            _reactionTimer = Mathf.Max(
                _reactionTimer,
                remainingTime + _hitReactionDelay);

            _reactionCooldownTimer =
                _reactionTimer + _reactionCooldown;

            _waitingForPlayerAttack = false;

            StopMoving();
        }

        // Реакция на начало замаха игрока.
        private void UpdatePlayerReaction(
            PlayerEntity player,
            float distance)
        {
            if (_playerMelee == null)
            {
                _playerMelee =
                    player.GetComponent<MeleeAttackController>();
            }

            if (_playerMelee == null)
                return;

            bool attacking = _playerMelee.IsAttacking;

            // Решение принимается один раз на каждый замах.
            if (attacking && !_playerWasAttacking)
            {
                _waitingForPlayerAttack = false;

                if (_state == CombatState.Fighting &&
                    distance <= _reactionDistance &&
                    _reactionCooldownTimer <= 0f)
                {
                    if (Random.value < _reactionChance)
                    {
                        _waitingForPlayerAttack = true;
                    }
                }
            }

            if (!attacking)
            {
                _waitingForPlayerAttack = false;
            }

            _playerWasAttacking = attacking;
        }

        private bool TryBlockIncomingDamage(
            GameEntity inflictor,
            int damage)
        {
            if (!IsAggressive ||
                inflictor == null ||
                inflictor != PlayerEntity.Instance ||
                _animator == null ||
                _stamina == null)
            {
                return false;
            }

            // Начатый удар нельзя прервать блоком.
            if (_state == CombatState.Attacking)
                return false;

            if (_stamina.IsExhausted)
                return false;

            Vector3 direction =
                inflictor.transform.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return false;

            float angle = Vector3.Angle(
                transform.forward,
                direction.normalized);

            if (angle > 60f)
                return false;

            if (_state != CombatState.Blocking &&
                Random.value >= _blockChance)
            {
                return false;
            }

            if (!_stamina.TrySpendBlockStamina())
            {
                CancelBlock();

                if (_state == CombatState.Blocking)
                    _state = CombatState.Fighting;

                return false;
            }

            if (_state != CombatState.Blocking)
            {
                _state = CombatState.Blocking;

                StopMoving();

                _stamina.SetBlocking(true);

                _animator.SetTrigger(BlockTrigger);

                _blockRoutine =
                    StartCoroutine(PerformBlock());
            }

            if (_stamina.IsExhausted)
            {
                CancelBlock();
                _state = CombatState.Fighting;
            }

            return true;
        }

        private IEnumerator PerformBlock()
        {
            yield return new WaitForSeconds(_blockDuration);

            _blockRoutine = null;

            if (_stamina != null)
                _stamina.SetBlocking(false);

            if (_state == CombatState.Blocking)
                _state = CombatState.Fighting;
        }

        private void StopMoving()
        {
            if (_agent != null &&
                _agent.isActiveAndEnabled &&
                _agent.isOnNavMesh)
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
            if (_state == CombatState.Idle)
                return;

            if (_state == CombatState.Preparing)
            {
                _combatStartRemaining -= Time.deltaTime;

                if (_combatStartRemaining <= 0f)
                    _state = CombatState.Fighting;

                return;
            }

            _reactionTimer = Mathf.Max(
                0f,
                _reactionTimer - Time.deltaTime);

            _reactionCooldownTimer = Mathf.Max(
                0f,
                _reactionCooldownTimer - Time.deltaTime);

            if (_state == CombatState.Attacking)
            {
                transform.rotation = _lockedRotation;
                return;
            }

            if (_state != CombatState.Fighting)
                return;

            _cooldown = Mathf.Max(
                0f,
                _cooldown - Time.deltaTime);

            var player = PlayerEntity.Instance;

            if (player == null)
            {
                StopMoving();
                return;
            }

            Vector3 toPlayer =
                player.transform.position - transform.position;

            toPlayer.y = 0f;

            float distance = toPlayer.magnitude;

            bool canNavigate =
                _agent != null &&
                _agent.isActiveAndEnabled &&
                _agent.isOnNavMesh;

            bool chasing =
                distance > _stopDistance + 0.05f &&
                distance > _minimumPlayerDistance &&
                _reactionTimer <= 0f &&
                !_waitingForPlayerAttack;

            if (canNavigate)
            {
                if (chasing)
                {
                    _agent.isStopped = false;

                    _repathTimer -= Time.deltaTime;

                    if (_repathTimer <= 0f ||
                        (!_agent.hasPath &&
                         !_agent.pathPending))
                    {
                        _agent.SetDestination(
                            player.transform.position);

                        _repathTimer = _repathInterval;
                    }
                }
                else
                {
                    StopMoving();
                }
            }
            else if (!_warnedNavMesh)
            {
                Debug.LogWarning(
                    "TrainingOpponent: Ревнир не находится на NavMesh.",
                    this);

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
                lookDirection =
                    _agent.steeringTarget - transform.position;

                lookDirection.y = 0f;
            }

            if (lookDirection.sqrMagnitude > 0.001f)
            {
                Quaternion targetRotation =
                    Quaternion.LookRotation(lookDirection);

                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    targetRotation,
                    Time.deltaTime * _turnSpeed);
            }
        }

        // Решение об атаке принимаем после обработки
        // управления игрока в Update.
        private void LateUpdate()
        {
            if (!IsAggressive)
                return;

            var player = PlayerEntity.Instance;

            if (player == null)
                return;

            Vector3 toPlayer =
                player.transform.position - transform.position;

            toPlayer.y = 0f;

            float distance = toPlayer.magnitude;

            UpdatePlayerReaction(player, distance);

            if (_state != CombatState.Fighting)
                return;

            // Ревнир выжидает или восстанавливается после удара.
            if (_reactionTimer > 0f ||
                _waitingForPlayerAttack)
            {
                StopMoving();
                return;
            }

            if (distance > _attackRange ||
                _cooldown > 0f)
                return;

            if (_animator == null ||
                _creature.Weapon == null ||
                !_creature.Weapon.HasWeapon ||
                !_creature.Weapon.IsAllowsAttack)
                return;

            if (toPlayer.sqrMagnitude < 0.001f)
                return;

            float angleToPlayer = Vector3.Angle(
                transform.forward,
                toPlayer);

            if (angleToPlayer > _attackStartAngle)
                return;

            TryStartAttack();
        }

        private void TryStartAttack()
        {
            if (_state != CombatState.Fighting)
                return;

            if (_reactionTimer > 0f ||
                _waitingForPlayerAttack)
                return;

            WeaponData weapon =
                _creature.Weapon.WeaponData;

            if (weapon == null || weapon.IsRanged)
                return;

            if (_stamina == null)
                return;

            if (!_stamina.TrySpendAttackStamina(
                    weapon.AttackStaminaCost))
                return;

            _attackWeapon = weapon;

            _state = CombatState.Attacking;

            _cooldown = _attackCooldown;

            _hitAppliedThisAttack = false;
            _movementBlocked = false;

            StopMoving();

            // Фиксируем направление атаки.
            _attackDirection = transform.forward;
            _attackDirection.y = 0f;
            _attackDirection.Normalize();

            _lockedRotation = transform.rotation;

            _stamina.SetAttacking(true);

            _animator.SetTrigger(AttackTrigger);

            _attackRoutine =
                StartCoroutine(PerformAttack());
        }

        private IEnumerator PerformAttack()
        {
            float timer = 0f;

            float duration =
                _attackWeapon.AttackDuration > 0f
                    ? _attackWeapon.AttackDuration
                    : _attackAnimationDuration;

            float lungeDelay =
                _attackWeapon.LungeDelay;

            float lungeDuration = Mathf.Max(
                0.01f,
                _attackWeapon.LungeDuration);

            float previousProgress = 0f;

            while (timer < duration)
            {
                timer += Time.deltaTime;

                transform.rotation = _lockedRotation;

                if (timer >= lungeDelay &&
                    !_movementBlocked)
                {
                    float progress = Mathf.Clamp01(
                        (timer - lungeDelay) /
                        lungeDuration);

                    float curvedProgress = progress >= 1f
                        ? 1f
                        : Mathf.Clamp01(
                            _lungeCurve.Evaluate(progress));

                    curvedProgress = Mathf.Max(
                        curvedProgress,
                        previousProgress);

                    float deltaProgress =
                        curvedProgress - previousProgress;

                    previousProgress = curvedProgress;

                    float distance =
                        deltaProgress *
                        _attackWeapon.LungeDistance;

                    ApplyLunge(distance);
                }

                yield return null;
            }

            _attackRoutine = null;
            _attackWeapon = null;

            if (_stamina != null)
                _stamina.SetAttacking(false);

            if (_state == CombatState.Attacking)
                _state = CombatState.Fighting;
        }

        private void ApplyLunge(float distance)
        {
            if (distance <= 0f)
                return;

            if (_agent == null ||
                !_agent.isActiveAndEnabled ||
                !_agent.isOnNavMesh)
                return;

            var player = PlayerEntity.Instance;

            // Общая проверка дистанции для игрока и Ревнира.
            if (player != null)
            {
                float allowedDistance =
                    CombatDistance.LimitMovement(
                        transform.position,
                        _attackDirection,
                        distance,
                        player.transform.position,
                        _minimumPlayerDistance);

                if (allowedDistance < distance)
                {
                    distance = allowedDistance;
                    _movementBlocked = true;
                }
            }

            if (distance <= 0f)
                return;

            Vector3 destination =
                transform.position +
                _attackDirection * distance;

            // Проверяем границы NavMesh.
            if (_agent.Raycast(
                    destination,
                    out NavMeshHit hit))
            {
                _movementBlocked = true;
                return;
            }

            float radius = Mathf.Max(
                0.05f,
                _agent.radius * 0.9f);

            Vector3 bottom =
                transform.position +
                Vector3.up * (radius + 0.05f);

            Vector3 top =
                transform.position +
                Vector3.up *
                Mathf.Max(
                    radius + 0.05f,
                    _agent.height - radius);

            RaycastHit[] hits = Physics.CapsuleCastAll(
                bottom,
                top,
                radius,
                _attackDirection,
                distance + 0.03f,
                Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore);

            foreach (var obstacle in hits)
            {
                if (obstacle.collider.transform
                    .IsChildOf(transform))
                    continue;

                if (obstacle.normal.y > 0.7f)
                    continue;

                distance = Mathf.Min(
                    distance,
                    Mathf.Max(
                        0f,
                        obstacle.distance - 0.03f));

                _movementBlocked = true;
            }

            if (distance > 0f)
            {
                _agent.Move(
                    _attackDirection * distance);
            }
        }

        public void EquipWeapon(WeaponData weapon)
        {
            if (_creature == null || weapon == null)
                return;

            var inventory = _creature.Inventory;

            if (!inventory.TryGetItem(weapon, out _))
                inventory.AddItem(weapon);

            inventory.EquipPrimary(weapon);

            _creature.ArmWeapon(true);

            Debug.Log(
                $"[TrainingOpponent] {name}: в руках '{weapon.name}'",
                this);
        }

        public void SheatheWeapon()
        {
            if (_creature == null)
                return;

            _creature.Inventory.UnequipPrimary();

            _creature.ArmWeapon(false);

            Debug.Log(
                $"[TrainingOpponent] {name}: оружие убрано",
                this);
        }

        private void OnAttackHitFrame()
        {
            if (_state != CombatState.Attacking ||
                _hitAppliedThisAttack)
                return;

            _hitAppliedThisAttack = true;

            if (_attackWeapon == null ||
                _creature.Weapon == null ||
                _creature.Weapon.WeaponData != _attackWeapon ||
                _creature.AttackSource == null)
                return;

            var player = PlayerEntity.Instance;

            if (player == null)
                return;

            Vector3 toPlayer =
                player.transform.position - transform.position;

            toPlayer.y = 0f;

            if (toPlayer.sqrMagnitude >
                _attackRange * _attackRange)
                return;

            _lockedAttackSource.position =
                _creature.AttackSource.position;

            _lockedAttackSource.rotation =
                Quaternion.LookRotation(_attackDirection);

            _creature.TryAttack(_lockedAttackSource);
        }
    }
}