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
        [SerializeField] private bool _somePlayerBool;
        [SerializeField, Range(0f, 3f)] private float parryDuration = 0.5f;

        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        [Tooltip("Ебанное говно. Нормальным прогерам за это руки рубить надо")]
        public static PlayerEntity Instance { get; private set; }
        public static DialogueSpeaker Speaker { get; set; }

        private DialogueRunner _dialogueRunner;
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
        }

        void Update()
        {
            if (_dialogueActive) return;

            if (!_gameFlowManager.IsPaused && _input.Player.Attack.IsPressed())
            {
                if (_isArmed)
                    TryAttack();
                else
                    ArmWeapon(true);
            }

            if (!_gameFlowManager.IsPaused && Input.GetMouseButtonDown(1))
            {
                if (_isArmed)
                    StartCoroutine(ParryCoroutine());
                else
                    ArmWeapon(true);
            }

            if (!_gameFlowManager.IsPaused && Input.GetMouseButtonUp(1))
            {
                if (_isArmed)
                    UpdateResistance(-20);
                else
                    ArmWeapon(true);
            }
        }
        private IEnumerator ParryCoroutine()
        {
            _isInvincible = true;
            yield return new WaitForSeconds(parryDuration);
            _isInvincible = false;
            UpdateResistance(20);
        }

        private void OnDialogueStarted() => _dialogueActive = true;
        private void OnDialogueCompleted() => _dialogueActive = false;
    }
}
