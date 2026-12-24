using UnityEngine;
using TheNorth.GameEntities;
using TheNorth.Items;
using TheNorth.Quest;
using NaughtyAttributes;

namespace TheNorth
{
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(PlayerController))]
    [RequireComponent(typeof(PlayerCameraController))]
    [RequireComponent(typeof(PlayerEntity))]
    [RequireComponent(typeof(StaminaSystem))]
    public class MeleeAttackController : MonoBehaviour
    {
        public enum AttackState
        {
            Idle,
            Windup,
            Lunge,
            Recovery
        }

        [Header("Состояние атаки")]

        [SerializeField, ReadOnly]
        private AttackState _state = AttackState.Idle;

        [SerializeField, ReadOnly]
        private float _attackTimer;

        [SerializeField, ReadOnly]
        private float _distanceTravelled;

        [SerializeField, ReadOnly]
        private bool _hitApplied;

        [SerializeField, ReadOnly]
        private bool _movementBlocked;

        [Header("Настройки выпада")]

        [SerializeField]
        private AnimationCurve _lungeCurve =
            AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

        [Header("Дистанция до противника")]

        [SerializeField, Min(0.1f)]
        private float _minimumEnemyDistance = 1.3f;

        [Header("Скорость восстановления")]

        [Tooltip("Множитель скорости анимации после момента удара")]
        [SerializeField, Range(1f, 4f)]
        private float _recoverySpeed = 2f;

        private CharacterController _characterController;
        private PlayerController _playerController;
        private PlayerCameraController _cameraController;
        private PlayerEntity _player;
        private StaminaSystem _stamina;

        private Animator _animator;

        private float _originalAnimatorSpeed = 1f;
        private float _currentSpeedMultiplier = 1f;

        private WeaponData _currentWeapon;

        private Vector3 _attackDirection;
        private float _previousProgress;

        private bool _previousMovementEnabled;

        private Transform _lockedAttackSource;

        private TrainingOpponent[] _opponents;

        public bool IsAttacking =>
            _state != AttackState.Idle;

        public AttackState State => _state;

        public Vector3 AttackDirection => _attackDirection;

        public float RemainingAttackTime =>
            IsAttacking && _currentWeapon != null
                ? Mathf.Max(
                    0f,
                    (_currentWeapon.AttackDuration - _attackTimer)
                    / _currentSpeedMultiplier)
                : 0f;

        private void Awake()
        {
            _characterController =
                GetComponent<CharacterController>();

            _playerController =
                GetComponent<PlayerController>();

            _cameraController =
                GetComponent<PlayerCameraController>();

            _player =
                GetComponent<PlayerEntity>();

            _stamina =
                GetComponent<StaminaSystem>();

            var combatAnimator =
                GetComponentInChildren<CombanAnimController>();

            if (combatAnimator != null)
            {
                _animator = combatAnimator.animator;
            }

            if (_animator == null)
            {
                _animator =
                    GetComponentInChildren<Animator>();
            }

            if (_animator == null)
            {
                Debug.LogError(
                    "MeleeAttackController: Animator не найден!",
                    this);
            }

            GameObject attackSource =
                new GameObject("LockedMeleeAttackSource");

            _lockedAttackSource = attackSource.transform;

            _lockedAttackSource.SetParent(transform, false);
        }

        public bool TryStartAttack()
        {
            if (!isActiveAndEnabled)
                return false;

            if (IsAttacking)
                return false;

            if (_animator == null)
                return false;

            if (_player == null ||
                _player.Weapon == null ||
                !_player.Weapon.HasWeapon)
                return false;

            if (!_player.CanStartMeleeAttack)
                return false;

            if (!_player.Weapon.IsAllowsAttack)
                return false;

            if (!_characterController.enabled ||
                !_characterController.isGrounded)
                return false;

            WeaponData weapon =
                _player.Weapon.WeaponData;

            if (weapon == null || weapon.IsRanged)
                return false;

            if (!_stamina.TrySpendAttackStamina(
                    weapon.AttackStaminaCost))
                return false;

            _currentWeapon = weapon;

            _opponents = FindObjectsByType<TrainingOpponent>(
                FindObjectsInactive.Exclude,
                FindObjectsSortMode.None);

            _attackDirection = transform.forward;
            _attackDirection.y = 0f;
            _attackDirection.Normalize();

            _attackTimer = 0f;
            _distanceTravelled = 0f;
            _previousProgress = 0f;

            _hitApplied = false;
            _movementBlocked = false;

            // Запоминаем исходную скорость анимации.
            _originalAnimatorSpeed = _animator.speed;
            _currentSpeedMultiplier = 1f;

            _state = AttackState.Windup;

            _previousMovementEnabled =
                _playerController.CanMove;

            _playerController.SetMovementEnabled(false);
            _playerController.SetJumpRestricted(this, true);
            _playerController.SetSprintRestricted(this, true);

            _cameraController.LockPlayerRotation();

            _stamina.SetAttacking(true);

            return true;
        }

        private void Update()
        {
            if (!IsAttacking)
                return;

            if (_currentWeapon == null ||
                !_characterController.enabled)
            {
                FinishAttack();
                return;
            }

            // Таймер ускоряется вместе с анимацией.
            _attackTimer +=
                Time.deltaTime * _currentSpeedMultiplier;

            float lungeStart =
                _currentWeapon.LungeDelay;

            float lungeDuration =
                Mathf.Max(0.01f, _currentWeapon.LungeDuration);

            float lungeEnd =
                lungeStart + lungeDuration;

            if (_attackTimer < lungeStart)
            {
                _state = AttackState.Windup;
            }
            else
            {
                ApplyLunge(lungeStart, lungeDuration);

                if (_attackTimer < lungeEnd)
                    _state = AttackState.Lunge;
                else
                    _state = AttackState.Recovery;
            }

            if (_attackTimer >= _currentWeapon.AttackDuration)
            {
                FinishAttack();
            }
        }

        private void ApplyLunge(
            float startTime,
            float duration)
        {
            if (_movementBlocked)
                return;

            float progress = Mathf.Clamp01(
                (_attackTimer - startTime) / duration);

            float curvedProgress = progress >= 1f
                ? 1f
                : Mathf.Clamp01(
                    _lungeCurve.Evaluate(progress));

            curvedProgress = Mathf.Max(
                curvedProgress,
                _previousProgress);

            float deltaProgress =
                curvedProgress - _previousProgress;

            _previousProgress = curvedProgress;

            float distance =
                deltaProgress * _currentWeapon.LungeDistance;

            if (distance <= 0f)
                return;

            if (_opponents != null)
            {
                foreach (var opponent in _opponents)
                {
                    if (opponent == null ||
                        !opponent.isActiveAndEnabled)
                        continue;

                    float allowedDistance =
                        CombatDistance.LimitMovement(
                            transform.position,
                            _attackDirection,
                            distance,
                            opponent.transform.position,
                            _minimumEnemyDistance);

                    if (allowedDistance < distance)
                    {
                        distance = allowedDistance;
                        _movementBlocked = true;
                    }
                }
            }

            if (distance <= 0f)
                return;

            Vector3 previousPosition = transform.position;

            CollisionFlags flags =
                _characterController.Move(
                    _attackDirection * distance);

            Vector3 displacement =
                transform.position - previousPosition;

            displacement.y = 0f;

            _distanceTravelled += Mathf.Max(
                0f,
                Vector3.Dot(displacement, _attackDirection));

            if ((flags & CollisionFlags.Sides) != 0)
            {
                _movementBlocked = true;
            }
        }

        // Событие на 26-м кадре анимации.
        public void ApplyAttackHit()
        {
            if (!IsAttacking || _hitApplied)
                return;

            _hitApplied = true;

            // Ускоряем восстановление после удара.
            // Работает также при промахе.
            StartRecovery();

            if (_player == null ||
                !_player.IsArmed ||
                _player.Weapon == null ||
                _player.Weapon.WeaponData != _currentWeapon)
                return;

            if (_currentWeapon == null ||
                _currentWeapon.IsRanged ||
                _player.AttackSource == null)
                return;

            _lockedAttackSource.position =
                _player.AttackSource.position;

            _lockedAttackSource.rotation =
                Quaternion.LookRotation(_attackDirection);

            _player.TryAttack(_lockedAttackSource);
        }

        private void StartRecovery()
        {
            if (_animator == null)
                return;

            _currentSpeedMultiplier =
                Mathf.Max(1f, _recoverySpeed);

            _animator.speed =
                _originalAnimatorSpeed * _currentSpeedMultiplier;
        }

        private void FinishAttack()
        {
            if (!IsAttacking)
                return;

            // Возвращаем обычную скорость анимации.
            if (_animator != null)
            {
                _animator.speed = _originalAnimatorSpeed;
            }

            _currentSpeedMultiplier = 1f;

            _state = AttackState.Idle;

            _attackTimer = 0f;
            _previousProgress = 0f;

            if (_playerController != null)
            {
                _playerController.SetMovementEnabled(
                    _previousMovementEnabled);

                _playerController.SetJumpRestricted(
                    this, false);

                _playerController.SetSprintRestricted(
                    this, false);
            }

            if (_cameraController != null)
                _cameraController.UnlockPlayerRotation();

            if (_stamina != null)
                _stamina.SetAttacking(false);

            _currentWeapon = null;
            _opponents = null;
        }

        private void OnDisable()
        {
            FinishAttack();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!IsAttacking || _currentWeapon == null)
                return;

            Gizmos.color = Color.yellow;

            Vector3 start =
                transform.position + Vector3.up;

            Gizmos.DrawRay(
                start,
                _attackDirection * _currentWeapon.LungeDistance);

            Gizmos.color = Color.red;

            Gizmos.DrawWireSphere(
                transform.position + Vector3.up,
                _minimumEnemyDistance);
        }
#endif
    }
}