using UnityEngine;
using static UnityEngine.InputSystem.InputAction;
using static TheNorth.InputActions;
using UnityEngine.InputSystem;
using Zenject;

namespace TheNorth
{
    /// <summary>
    /// Считывает пользовательский ввод, связанный с <see cref="InputActions"/>
    /// </summary>
    /// <remarks>
    /// <c>После изменений в файле проекта типа InputActions обязательно скорректируйте этот класс</c>
    /// </remarks>
    /// <seealso cref="https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/index.html"/>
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

        //Кеш ввода для передвижения
        Vector2 _cachedMoveValue;
        Vector2 _cachedLookValue;
        bool _cachedJumpValue;
        bool _cachedCrouchValue;
        bool _cachedSprintValue;
        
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
        public bool JumpValue => _jump.ReadValueAsButton();
        public bool CrouchValue => _crouch.ReadValueAsButton();
        public bool SprintValue => _sprint.ReadValueAsButton();
        public bool AttackValue => _attack.ReadValueAsButton();
        public bool InteractValue => _interact.ReadValueAsButton();
        public bool NextValue => _next.ReadValueAsButton();
        public bool PreviousValue => _previous.ReadValueAsButton();
        public bool InventoryValue => _inventory.ReadValueAsButton();

        // Публичные свойства для доступа к кэшированным значениям
        public Vector2 CachedMoveValue => _cachedMoveValue;
        public Vector2 CachedLookValue => _cachedLookValue;
        public bool CachedJumpValue => _cachedJumpValue;
        public bool CachedCrouchValue => _cachedCrouchValue;
        public bool CachedSprintValue => _cachedSprintValue;

        void Awake()
        {
            Debug.Log($"PlayerActionsReader Awake on {gameObject.name}");
            
            // Инициализируем PlayerActions если InputActions уже инжектирован
            if (_inputActions != null)
            {
                _playerActions = _inputActions.Player;
                Debug.Log($"PlayerActionsReader: PlayerActions initialized - {_playerActions.HasValue}");
            }
            else
            {
                Debug.LogWarning("PlayerActionsReader: InputActions not injected yet. Will try in OnEnable.");
            }
        }

        void OnDestroy()
        {
            // Отменяем регистрацию колбэков
            if (_playerActions.HasValue)
            {
                _playerActions.Value.RemoveCallbacks(this);
            }
            Debug.Log($"PlayerActionsReader OnDestroy on {gameObject.name}");
        }

        void OnEnable()
        {
            Debug.Log($"PlayerActionsReader OnEnable on {gameObject.name}");
            
            // Если InputActions еще не был инжектирован, пытаемся получить через Zenject
            if (_inputActions == null)
            {
                try
                {
                    var projectContext = ProjectContext.Instance;
                    if (projectContext != null)
                    {
                        _inputActions = projectContext.Container.Resolve<InputActions>();
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogWarning($"PlayerActionsReader: Could not resolve InputActions via Zenject: {e.Message}");
                }
            }
            
            // Инициализируем PlayerActions
            if (_inputActions != null && !_playerActions.HasValue)
            {
                _playerActions = _inputActions.Player;
            }
            
            // Регистрируем колбэки и включаем действия
            if (_playerActions.HasValue)
            {
                _playerActions.Value.AddCallbacks(this);
                _playerActions.Value.Enable();
                Debug.Log("PlayerActionsReader: Callbacks registered and actions enabled");
            }
            else
            {
                Debug.LogError("PlayerActionsReader: Failed to initialize PlayerActions! Input will not work. Make sure InputActions is properly injected via Zenject.");
            }
        }

        void OnDisable()
        {
            // Отменяем регистрацию колбэков и выключаем действия
            if (_playerActions.HasValue)
            {
                _playerActions.Value.RemoveCallbacks(this);
                _playerActions.Value.Disable();
                Debug.Log("PlayerActionsReader: Callbacks removed and actions disabled");
            }
            Debug.Log($"PlayerActionsReader OnDisable on {gameObject.name}");
        }

        void Update()
        {
            // Непрерывно обновляем кэшированные значения для непрерывного ввода (мышь, аналоговые стики)
            if (_playerActions.HasValue && _playerActions.Value.enabled)
            {
                // Обновляем Move - читаем значение напрямую из действия
                if (_playerActions.Value.Move.enabled)
                {
                    _cachedMoveValue = _playerActions.Value.Move.ReadValue<Vector2>();
                }
                else
                {
                    _cachedMoveValue = Vector2.zero;
                }
                
                // Обновляем Look - читаем значение напрямую из действия
                if (_playerActions.Value.Look.enabled)
                {
                    _cachedLookValue = _playerActions.Value.Look.ReadValue<Vector2>();
                }
                else
                {
                    _cachedLookValue = Vector2.zero;
                }
            }
        }

        public void OnMove(CallbackContext context)
        {
            _move = context;
            // Обновляем кэш для Move постоянно
            if (context.performed || context.canceled || context.started)
                _cachedMoveValue = context.ReadValue<Vector2>();
        }
        public void OnLook(CallbackContext context)
        {
            _look = context;
            // Обновляем кэш для Look постоянно, так как это непрерывный ввод
            if (context.performed || context.canceled || context.started)
                _cachedLookValue = context.ReadValue<Vector2>();
        }

        public void OnJump(CallbackContext context)
        {
            _jump = context;
            _cachedJumpValue = context.ReadValueAsButton();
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
            // Обработка прицеливания из лука будет добавлена позже.
        }
    }
}
