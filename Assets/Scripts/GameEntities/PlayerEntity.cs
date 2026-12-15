using NaughtyAttributes;
using System.Collections;
using TheNorth.Dialogue;
using UnityEngine;
using Zenject;
using Yarn.Unity;

namespace TheNorth.GameEntities
{
    public class PlayerEntity : Character
    {
        [HorizontalLine(color: EColor.Green)]
        [Header("PlayerEntity Settings")]

        [SerializeField, Range(0f, 3f)] private float parryDuration = 0.25f;
        [SerializeField] private bool _isBlocking;

        [Header("Bow Settings")]
        [Tooltip("Сюда скрипт вставить контроллер механики натягивания лука.")]
        [SerializeField] private BowController bowController;
        [SerializeField] private StaminaSystem _stamina;

        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        public static PlayerEntity Instance { get; private set; }
        public static DialogueSpeaker Speaker { get; set; }

        private DialogueRunner _dialogueRunner;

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
        private bool _dialogueActive;

        private void Start()
        {
            _dialogueRunner = FindFirstObjectByType<DialogueRunner>();
            if (_dialogueRunner == null) return;

            _dialogueRunner.onDialogueStart.AddListener(OnDialogueStarted);
            _dialogueRunner.onDialogueComplete.AddListener(OnDialogueCompleted);
        }

        private void OnDestroy()
        {
            if (_dialogueRunner == null) return;

            _dialogueRunner.onDialogueStart.RemoveListener(OnDialogueStarted);
            _dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueCompleted);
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
            if (_dialogueActive) return;

            if (_gameFlowManager.IsPaused)
                return;

            if (_input.Player.Attack.IsPressed())
            if (_gameFlowManager.IsPaused)
                return;

            // Отдельная обработка управления луком.
            if (bowController != null && bowController.IsBowEquipped)
            {
                // Начинаем натягивание при нажатии ПКМ.
                if (_input.Player.Aim.WasPressedThisFrame() && _isArmed)
                {
                    bowController.StartDraw();
                }

                // Пока удерживается ПКМ, обновляем натяжение.
                if (_input.Player.Aim.IsPressed())
                {
                    bowController.UpdateDraw();
                }
                else
                {
                    // Отпустили ПКМ — отменяем натягивание.
                    bowController.CancelDraw();
                }

                // Выстрел по однократному нажатию ЛКМ.
                if (_input.Player.Attack.WasPressedThisFrame()
                    && bowController.CanShoot
                    && _weapon.IsAllowsAttack)
                {
                    // Получаем скорость до сброса натяжения.
                    float arrowSpeed = bowController.CurrentArrowSpeed;

                    // Выполняем выстрел с рассчитанной скоростью.
                    if (TryAttack(arrowSpeed))
                    {
                        Debug.Log($"Скорость стрелы: {arrowSpeed:F1}");
                        bowController.FinishShot();
                    }
                }

                return;
            }

            // что было не меняю.(можно убрать !_gameFlowManager.IsPaused из if, я добавила в начало общее требование)
            if (!_gameFlowManager.IsPaused && _input.Player.Attack.IsPressed())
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

        private void OnDialogueStarted() => _dialogueActive = true;
        private void OnDialogueCompleted() => _dialogueActive = false;
    }
}