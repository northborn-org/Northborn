using NaughtyAttributes;
using System.Collections;
using TheNorth.Dialogue;
using UnityEngine;
using Zenject;

namespace TheNorth.GameEntities
{
    public class PlayerEntity : Character
    {
        [HorizontalLine(color: EColor.Green)]
        [Header("PlayerEntity Settings")]

        [SerializeField, Range(0f, 3f)] private float parryDuration = 0.25f;
        [SerializeField] private bool _isBlocking;
        [SerializeField] private StaminaSystem _stamina;

        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        public static PlayerEntity Instance { get; private set; }
        public static DialogueSpeaker Speaker { get; set; }

        public bool IsBlocking => _isBlocking;
        private Coroutine _parryCoroutine;

        public bool IsAttackInFront(Transform attacker)
        {
            if (attacker == null)
                return false;

            Vector3 directionToAttacker =
                attacker.position - transform.position;

            directionToAttacker.y = 0f;

            Vector3 forward = transform.forward;
            forward.y = 0f;

            if (directionToAttacker.sqrMagnitude < 0.001f ||
                forward.sqrMagnitude < 0.001f)
                return false;

            float angle = Vector3.Angle(
                forward.normalized,
                directionToAttacker.normalized
            );

            return angle <= 60f;
        }

        public bool TrySpendBlockStamina()
        {
            if (_stamina == null)
            {
                Debug.LogError("StaminaSystem не назначен!", this);
                return false;
            }

            if (!_stamina.TrySpendBlockStamina())
            {
                _isBlocking = false;
                _stamina.SetBlocking(false);
                return false;
            }

            if (_stamina.IsExhausted)
            {
                _isBlocking = false;
                _stamina.SetBlocking(false);
            }

            return true;
        }

        private void UpdateStaminaBlockingState()
        {
            if (_stamina == null)
                return;

            if (_stamina.IsExhausted)
                _isBlocking = false;

            _stamina.SetBlocking(_isBlocking);
        }

        private void Awake()
        {
            Instance = this;

            _stamina = GetComponent<StaminaSystem>();

            if (_stamina == null)
            {
                Debug.LogError(
                    "На объекте игрока отсутствует StaminaSystem!",
                    this
                );
            }
        }

        private void Update()
        {
            if (_gameFlowManager.IsPaused)
                return;

            if (_input.Player.Attack.IsPressed())
            {
                if (_isArmed)
                    TryAttack();
                else
                    ArmWeapon(true);
            }

            if (Input.GetMouseButtonDown(1))
            {
                if (_isArmed)
                {
                    if (_parryCoroutine == null)
                        _parryCoroutine =
                            StartCoroutine(ParryCoroutine());
                }
                else
                {
                    ArmWeapon(true);
                }
            }

            if (Input.GetMouseButton(1) && _isArmed)
            {
                // После окончания окна парирования включается блок.
                if (_parryCoroutine == null && !_isInvincible)
                    _isBlocking = true;
            }

            if (Input.GetMouseButtonUp(1))
            {
                _isBlocking = false;

                if (_parryCoroutine != null)
                {
                    StopCoroutine(_parryCoroutine);
                    _parryCoroutine = null;
                    _isInvincible = false;
                }
            }

            // Синхронизируем состояние блока с выносливостью.
            UpdateStaminaBlockingState();
        }

        private IEnumerator ParryCoroutine()
        {
            _isInvincible = true;

            yield return new WaitForSeconds(parryDuration);

            _isInvincible = false;
            _parryCoroutine = null;

            // Если ПКМ всё ещё зажата, включаем обычный блок.
            if (Input.GetMouseButton(1) && _isArmed)
                _isBlocking = true;

            // Обновляем состояние выносливости после парирования.
            UpdateStaminaBlockingState();
        }
    }
}