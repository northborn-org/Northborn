using TheNorth.Attributes;
using TheNorth.GameEntities;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Quest.Tasks
{
    [TaskInfo]
    public class MovementTask : TutorialStageTask
    {
        [Header("Что игрок должен попробовать")]
        [SerializeField] private bool _requireMove = true;
        [SerializeField] private bool _requireSprint = true;
        [SerializeField] private bool _requireJump = true;

        [Header("Проводник")]
        [SerializeField] private string _guideId = "reivnir";

        [SerializeField, Tooltip("Радиус завершения этапа")]
        [Min(0.5f)] private float _finishRadius = 3f;

        private PlayerActionsReader _input;
        private PlayerEntity _player;
        private NpcPathWalker _walker;
        private DialogueRunner _dialogueRunner;

        private bool _moved;
        private bool _sprinted;
        private bool _jumped;
        private bool _movementStarted;

        private bool _waitMoveRelease;
        private bool _waitSprintRelease;
        private bool _waitJumpRelease;

        protected override void Bind()
        {
            _moved = false;
            _sprinted = false;
            _jumped = false;
            _movementStarted = false;

            var handler = FindFirstObjectByType<InputHandler>();
            _input = handler != null ? handler.Player : null;

            if (_input == null)
                Debug.LogError(
                    "MovementTask: не найден InputHandler.",
                    this);

            _player = PlayerEntity.Instance;

            if (_player == null)
                Debug.LogError(
                    "MovementTask: PlayerEntity не найден.",
                    this);

            _walker = NpcPathWalker.Get(_guideId);

            _dialogueRunner =
                FindFirstObjectByType<DialogueRunner>();

            Debug.Log(
                "[MovementTask] Ожидание завершения диалога.",
                this);
        }

        protected override void Unbind()
        {
            _movementStarted = false;
        }

        public override void Tick(float deltaTime)
        {
            if (_player == null)
                return;

            // Пока идёт диалог, обучение не запускается.
            if (_dialogueRunner != null &&
                _dialogueRunner.IsDialogueRunning)
                return;

            // Запускаем движение только один раз.
            if (!_movementStarted)
            {
                StartMovement();
                return;
            }

            TrackKeys();

            if (!IsKeysDone())
                return;

            if (!IsGuideReady())
                return;

            if (!IsPlayerNearGuide())
                return;

            Debug.Log(
                "[MovementTask] Все условия выполнены — этап сдан.",
                this);

            FinishRound(true);
        }

        private void StartMovement()
        {
            _movementStarted = true;

            _waitMoveRelease =
                _input != null &&
                _input.CachedMoveValue.sqrMagnitude >= 0.01f;

            _waitSprintRelease =
                _input != null &&
                _input.CachedSprintValue;

            _waitJumpRelease =
                _input != null &&
                _input.CachedJumpValue;

            if (_walker != null)
            {
                _walker.Walk();

                Debug.Log(
                    $"[MovementTask] {_guideId} начал движение после диалога.",
                    this);
            }
            else
            {
                Debug.LogWarning(
                    $"[MovementTask] Проводник '{_guideId}' не найден.",
                    this);
            }
        }

        private void TrackKeys()
        {
            if (_input == null)
                return;

            bool move =
                _input.CachedMoveValue.sqrMagnitude >= 0.01f;

            bool sprint = _input.CachedSprintValue;
            bool jump = _input.CachedJumpValue;

            _waitMoveRelease &= move;
            _waitSprintRelease &= sprint;
            _waitJumpRelease &= jump;

            if (!_moved && move && !_waitMoveRelease)
            {
                _moved = true;
                Debug.Log("[MovementTask] WASD — есть", this);
            }

            if (!_sprinted && sprint && !_waitSprintRelease)
            {
                _sprinted = true;
                Debug.Log("[MovementTask] Shift — есть", this);
            }

            if (!_jumped && jump && !_waitJumpRelease)
            {
                _jumped = true;
                Debug.Log("[MovementTask] Space — есть", this);
            }
        }

        private bool IsKeysDone()
        {
            if (_requireMove && !_moved)
                return false;

            if (_requireSprint && !_sprinted)
                return false;

            if (_requireJump && !_jumped)
                return false;

            return true;
        }

        private bool IsGuideReady()
        {
            return _walker == null || _walker.HasArrived;
        }

        private bool IsPlayerNearGuide()
        {
            if (_walker == null)
                return true;

            Vector3 offset =
                _walker.transform.position -
                _player.transform.position;

            offset.y = 0f;

            return offset.sqrMagnitude <=
                   _finishRadius * _finishRadius;
        }
    }
}