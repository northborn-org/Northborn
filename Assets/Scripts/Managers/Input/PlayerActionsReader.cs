using UnityEngine;
using static UnityEngine.InputSystem.InputAction;
using static TheNorth.InputActions;
using UnityEngine.InputSystem;
using Zenject;

namespace TheNorth
{
    public class PlayerActionsReader : MonoBehaviour, IPlayerActions
    {
        [Inject] InputActions _inputActions;

        InputActions.PlayerActions? _playerActions;

        CallbackContext _move;
        CallbackContext _look;
        CallbackContext _jump;
        CallbackContext _crouch;
        CallbackContext _sprint;
        CallbackContext _attack;
        CallbackContext _interact;
        CallbackContext _next;
        CallbackContext _previous;
        CallbackContext _inventory;

        Vector2 _cachedMoveValue;
        Vector2 _cachedLookValue;
        bool _cachedJumpValue;
        bool _cachedCrouchValue;
        bool _cachedSprintValue;

        // Защита от прыжка при завершении диалога.
        private bool _waitJumpRelease;
        private int _ignoreJumpFrame = -1;

        public CallbackContext Move => _move;
        public CallbackContext Look => _look;
        public CallbackContext Jump => _jump;
        public CallbackContext Crouch => _crouch;
        public CallbackContext Sprint => _sprint;
        public CallbackContext Attack => _attack;
        public CallbackContext Interact => _interact;
        public CallbackContext Next => _next;
        public CallbackContext Previous => _previous;
        public CallbackContext Inventory => _inventory;

        public Vector2 MoveValue => _move.ReadValue<Vector2>();
        public Vector2 LookValue => _look.ReadValue<Vector2>();
        public bool JumpValue => CachedJumpValue;
        public bool CrouchValue => _crouch.ReadValueAsButton();
        public bool SprintValue => _sprint.ReadValueAsButton();
        public bool AttackValue => _attack.ReadValueAsButton();
        public bool InteractValue => _interact.ReadValueAsButton();
        public bool NextValue => _next.ReadValueAsButton();
        public bool PreviousValue => _previous.ReadValueAsButton();
        public bool InventoryValue => _inventory.ReadValueAsButton();

        public Vector2 CachedMoveValue => _cachedMoveValue;
        public Vector2 CachedLookValue => _cachedLookValue;

        public bool CachedJumpValue =>
            !_waitJumpRelease &&
            Time.frameCount != _ignoreJumpFrame &&
            _cachedJumpValue;

        public bool CachedCrouchValue => _cachedCrouchValue;
        public bool CachedSprintValue => _cachedSprintValue;

        void Awake()
        {
            Debug.Log($"PlayerActionsReader Awake on {gameObject.name}");

            if (_inputActions != null)
            {
                _playerActions = _inputActions.Player;

                Debug.Log(
                    $"PlayerActionsReader: PlayerActions initialized - {_playerActions.HasValue}");
            }
            else
            {
                Debug.LogWarning(
                    "PlayerActionsReader: InputActions not injected yet. Will try in OnEnable.");
            }
        }

        void OnDestroy()
        {
            if (_playerActions.HasValue)
            {
                _playerActions.Value.RemoveCallbacks(this);
            }

            Debug.Log($"PlayerActionsReader OnDestroy on {gameObject.name}");
        }

        void OnEnable()
        {
            Debug.Log($"PlayerActionsReader OnEnable on {gameObject.name}");

            if (_inputActions == null)
            {
                try
                {
                    var projectContext = ProjectContext.Instance;

                    if (projectContext != null)
                    {
                        _inputActions =
                            projectContext.Container.Resolve<InputActions>();
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning(
                        $"PlayerActionsReader: Could not resolve InputActions via Zenject: {e.Message}");
                }
            }

            if (_inputActions != null && !_playerActions.HasValue)
            {
                _playerActions = _inputActions.Player;
            }

            if (_playerActions.HasValue)
            {
                _playerActions.Value.AddCallbacks(this);
                _playerActions.Value.Enable();

                Debug.Log(
                    "PlayerActionsReader: Callbacks registered and actions enabled");
            }
            else
            {
                Debug.LogError(
                    "PlayerActionsReader: Failed to initialize PlayerActions! Check Zenject injection.");
            }
        }

        void OnDisable()
        {
            _cachedJumpValue = false;

            if (_playerActions.HasValue)
            {
                _playerActions.Value.RemoveCallbacks(this);
                _playerActions.Value.Disable();

                Debug.Log(
                    "PlayerActionsReader: Callbacks removed and actions disabled");
            }

            Debug.Log($"PlayerActionsReader OnDisable on {gameObject.name}");
        }

        void Update()
        {
            if (!_playerActions.HasValue || !_playerActions.Value.enabled)
                return;

            var actions = _playerActions.Value;

            _cachedMoveValue = actions.Move.enabled
                ? actions.Move.ReadValue<Vector2>()
                : Vector2.zero;

            _cachedLookValue = actions.Look.enabled
                ? actions.Look.ReadValue<Vector2>()
                : Vector2.zero;

            if (_waitJumpRelease && !JumpHeld())
            {
                _waitJumpRelease = false;
            }
        }

        private bool JumpHeld()
        {
            return (_playerActions.HasValue &&
                    _playerActions.Value.Jump.IsPressed()) ||
                   (Keyboard.current != null &&
                    Keyboard.current.spaceKey.isPressed);
        }

        // Игнорируем прыжок до отпускания пробела.
        public void SuppressJumpUntilRelease()
        {
            _ignoreJumpFrame = Time.frameCount;
            _waitJumpRelease = JumpHeld();
            _cachedJumpValue = false;
        }

        public void OnMove(CallbackContext context)
        {
            _move = context;

            if (context.performed || context.canceled || context.started)
                _cachedMoveValue = context.ReadValue<Vector2>();
        }

        public void OnLook(CallbackContext context)
        {
            _look = context;

            if (context.performed || context.canceled || context.started)
                _cachedLookValue = context.ReadValue<Vector2>();
        }

        public void OnJump(CallbackContext context)
        {
            _jump = context;

            bool pressed =
                !context.canceled && context.ReadValueAsButton();

            if (!pressed && !JumpHeld())
                _waitJumpRelease = false;

            if (pressed && Time.frameCount == _ignoreJumpFrame)
                _waitJumpRelease = true;

            _cachedJumpValue = pressed && !_waitJumpRelease;
        }

        public void OnCrouch(CallbackContext context)
        {
            _crouch = context;
            _cachedCrouchValue = context.ReadValueAsButton();
        }

        public void OnSprint(CallbackContext context)
        {
            _sprint = context;
            _cachedSprintValue = context.ReadValueAsButton();
        }

        public void OnAttack(CallbackContext context) => _attack = context;

        public void OnInteract(CallbackContext context) => _interact = context;

        public void OnNext(CallbackContext context) => _next = context;

        public void OnPrevious(CallbackContext context) => _previous = context;

        public void OnInventory(CallbackContext context) => _inventory = context;

        public void OnAim(InputAction.CallbackContext context)
        {
        }
    }
}