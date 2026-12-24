using NaughtyAttributes;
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

        [SerializeField]
        private bool _isBlocking;

        [Header("Bow Settings")]

        [SerializeField]
        private BowController bowController;

        [SerializeField]
        private StaminaSystem _stamina;

        [Header("Ближний бой")]

        [SerializeField]
        private MeleeAttackController _meleeController;

        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        public static PlayerEntity Instance { get; private set; }

        public static DialogueSpeaker Speaker { get; set; }

        private DialogueRunner _dialogueRunner;

        private bool _dialogueActive;

        public bool IsBlocking => _isBlocking;


        public bool IsAttacking =>
            _meleeController != null &&
            _meleeController.IsAttacking;

        public bool CanStartMeleeAttack =>
            !_dialogueActive &&
            _gameFlowManager != null &&
            !_gameFlowManager.IsPaused &&
            !IsAttacking &&
            !IsBlocking &&
            !Input.GetMouseButton(1) &&
            _isArmed &&
            Weapon != null &&
            Weapon.HasWeapon &&
            !Weapon.WeaponData.IsRanged &&
            _stamina != null &&
            !_stamina.IsExhausted;

        protected override void Awake()
        {
            base.Awake();

            Instance = this;

            _stamina = GetComponent<StaminaSystem>();

            _meleeController =
                GetComponent<MeleeAttackController>();

            if (_stamina == null)
            {
                Debug.LogError(
                    "На объекте игрока отсутствует StaminaSystem!",
                    this);
            }

            if (_meleeController == null)
            {
                Debug.LogError(
                    "На объекте игрока отсутствует MeleeAttackController!",
                    this);
            }
        }

        private void Start()
        {
            _dialogueRunner =
                FindFirstObjectByType<DialogueRunner>();

            if (_dialogueRunner == null)
                return;

            _dialogueRunner.onDialogueStart.AddListener(
                OnDialogueStarted);

            _dialogueRunner.onDialogueComplete.AddListener(
                OnDialogueCompleted);

            _dialogueActive =
                _dialogueRunner.IsDialogueRunning;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;

            if (_dialogueRunner == null)
                return;

            _dialogueRunner.onDialogueStart.RemoveListener(
                OnDialogueStarted);

            _dialogueRunner.onDialogueComplete.RemoveListener(
                OnDialogueCompleted);
        }

        private void Update()
        {
            if (_dialogueActive)
                return;

            if (_gameFlowManager.IsPaused)
                return;

            if (IsAttacking)
            {
                ResetDefense();
                return;
            }

            if (bowController != null)
            {
                bool isAimHeld =
                    _input.Player.Aim.IsPressed();

                bowController.UpdateMovementRestrictions(
                    isAimHeld);
            }

            if (bowController != null &&
                bowController.IsBowEquipped)
            {
                ResetDefense();

                HandleBow();

                return;
            }

            if (_input.Player.Attack.IsPressed())
            {
                if (!_isArmed)
                {
                    ArmWeapon(true);
                }
                else if (Weapon != null &&
                         Weapon.HasWeapon &&
                         Weapon.WeaponData.IsRanged)
                {
                    TryAttack();
                }
            }

            HandleDefense();

            UpdateStaminaBlockingState();
        }

        private void HandleBow()
        {
            bowController.UpdateRecovery(Time.deltaTime);

            if (_input.Player.Aim.IsPressed())
            {
                if (!bowController.IsDrawing &&
                    !bowController.IsRecovering &&
                    _isArmed)
                {
                    bowController.StartDraw();
                }

                bowController.UpdateDraw();
            }
            else
            {
                bowController.CancelDraw();
            }

            if (_input.Player.Attack.WasPressedThisFrame() &&
                bowController.CanShoot &&
                _weapon.IsAllowsAttack &&
                bowController.HasArrows(Inventory))
            {
                float arrowSpeed =
                    bowController.CurrentArrowSpeed;

                if (TryAttack(arrowSpeed))
                {
                    bowController.ConsumeArrow(Inventory);
                    bowController.FinishShot();
                }
            }
        }

        private void HandleDefense()
        {
            if (IsAttacking ||
                Weapon == null ||
                !Weapon.HasWeapon ||
                Weapon.WeaponData.IsRanged ||
                _stamina == null ||
                _stamina.IsExhausted)
            {
                ResetDefense();
                return;
            }

            if (Input.GetMouseButtonDown(1) && !_isArmed)
            {
                ArmWeapon(true);
            }

            _isBlocking =
                Input.GetMouseButton(1) &&
                _isArmed;
        }

        private void ResetDefense()
        {
            _isBlocking = false;

            if (_stamina != null)
                _stamina.SetBlocking(false);
        }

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
                directionToAttacker.normalized);

            return angle <= 60f;
        }

        public bool TrySpendBlockStamina()
        {
            if (_stamina == null)
            {
                Debug.LogError(
                    "StaminaSystem не назначен!",
                    this);

                return false;
            }

            if (IsAttacking || !_isBlocking)
                return false;

            if (!_stamina.TrySpendBlockStamina())
            {
                ResetDefense();
                return false;
            }

            if (_stamina.IsExhausted)
            {
                ResetDefense();
            }

            return true;
        }

        private void UpdateStaminaBlockingState()
        {
            if (_stamina == null)
                return;

            if (_stamina.IsExhausted ||
                IsAttacking)
            {
                _isBlocking = false;
            }

            _stamina.SetBlocking(_isBlocking);
        }

        private void OnDialogueStarted()
        {
            _dialogueActive = true;

            ResetDefense();
        }

        private void OnDialogueCompleted()
        {
            _dialogueActive = false;
        }
    }
}