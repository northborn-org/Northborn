using NaughtyAttributes;
using UnityEngine;
using Yarn.Unity;
using TheNorth.GameEntities;

namespace TheNorth
{
    [SelectionBase]
    [RequireComponent(typeof(CharacterController), typeof(InputHandler), typeof(PlayerCameraController))]
    public class PlayerController : MonoBehaviour
    {

        [field: Header("Movement Settings")]
        [field: SerializeField] public bool CanMove { get; private set; } = true;
        [field: SerializeField, ShowIf(nameof(CanMove)), Min(0f)] public float MoveSpeed { get; private set; } = 8f;
        [field: SerializeField, ShowIf(nameof(CanMove)), Range(0.1f, 20f)] public float MoveAcceleration { get; private set; } = 10.0f;
        [field: SerializeField, ShowIf(nameof(CanMove))] public bool CanMoveInAir { get; private set; } = true;
        [field: SerializeField, ShowIf(nameof(CanMove)), Space(10)] public bool CanSprint { get; private set; } = true;
        [field: SerializeField, ShowIf(EConditionOperator.And, nameof(CanMove), nameof(CanSprint)), Min(1f)] public float SprintSpeedMultiplier { get; private set; } = 2f;

        [field: SerializeField, Space(10)] public bool CanJump { get; private set; } = true;
        [field: SerializeField, ShowIf(nameof(CanJump)), Min(0f)] public float JumpHeight { get; private set; } = 8.0f;

        [field: SerializeField, Space(10)] public bool CanCrouch { get; private set; } = true;
        [field: SerializeField, ShowIf(nameof(CanCrouch)), Range(0f, 1f)] public float CrouchHeightMultiplier { get; private set; } = 0.5f;
        [field: SerializeField, ShowIf(EConditionOperator.And, nameof(CanMove), nameof(CanCrouch)), Range(0f, 1f)] public float CrouchSpeedMultiplier { get; private set; } = 0.5f;
        [field: SerializeField, ShowIf(nameof(CanMove))] public float HeightAcceleration { get; private set; } = 10.0f;

        [field: SerializeField] private Animator _animator;

        [field: Header("Physics Settings")]
        [field: SerializeField] public bool IsAffectedByGravity { get; private set; } = true;
        [field: SerializeField, ShowIf(nameof(IsAffectedByGravity)), Range(-20, 0)] public int Gravity { get; private set; } = -10;

        [field: SerializeField, Space(10)] public bool CanPush { get; private set; } = true;
        [field: SerializeField, ShowIf(nameof(CanPush)), Range(0, 50)] public int PushPower { get; private set; } = 25;

        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public Vector3 CurrentVelocity { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public float CurrentSpeed { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public bool IsMoving { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public bool IsSprinting { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public bool IsCrouching { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public bool IsGrounded { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public bool IsCeiling { get; private set; }
        [field: SerializeField, Foldout("Dynamic Parameters"), ReadOnly] public bool IsCollideSides { get; private set; }

        InputHandler _inputHandler;
        PlayerCameraController _cameraController;
        CharacterController _characterController;
        Vector3 _moveVelocity;
        Vector3 _moveVelocityVertical;
        Vector3 _moveVelocityHorizontal;
        Vector3 _moveVelocityHorizontalInAir;
        Vector3 _targetDirection;
        Vector3 _defaultCenter;
        Vector3 _defaultCameraPivotPosition;
        float _defaultHeight;
        float _targetRotation;
        float _speed;
        float _speedMultiplier;
        float _speedMultiplierInAir;
        bool _canStandHere;
        StaminaSystem _stamina;
        bool _sprintBlockedUntilRelease;

        // Платформы и движущиеся объекты
        Transform _currentPlatform;
        IMovingObject _currentPlatformMover;
        Vector3 _platformVelocity;
        Vector3 _platformAngularVelocity;
        Vector3 _lastPlatformVelocity;
        bool _wasOnPlatformLastFrame;

        private DialogueRunner _dialogueRunner;
        private bool _dialogueActive;

        void Awake()
        {
            // Получаем обязательные компоненты
            _characterController = GetComponent<CharacterController>();
            _inputHandler = GetComponent<InputHandler>();
            _cameraController = GetComponent<PlayerCameraController>();
            _stamina = GetComponent<StaminaSystem>();

            // Инициализируем камеру
            _cameraController.Initialize(transform, _inputHandler);
            _defaultCameraPivotPosition = _cameraController.GetCameraPivotLocalPosition();

        }
        void Start()
        {
            Debug.Log($"PlayerController Initialize: InputHandler={_inputHandler != null}, CameraController={_cameraController != null}");

            // Проверяем готовность компонентов
            if (_inputHandler == null || _cameraController == null)
            {
                Debug.LogError("Critical components missing! Disabling PlayerController.", this);
                enabled = false;
                return;
            }

            // Инициализируем камеру
            _cameraController.Initialize(transform, _inputHandler);
            _defaultCameraPivotPosition = _cameraController.GetCameraPivotLocalPosition();
            
            _defaultHeight = _characterController.height;
            _defaultCenter = _characterController.center;

            _dialogueRunner = FindFirstObjectByType<DialogueRunner>();
            if (_dialogueRunner != null)
            {
                _dialogueRunner.onDialogueStart.AddListener(OnDialogueStarted);
                _dialogueRunner.onDialogueComplete.AddListener(OnDialogueCompleted);
            }

            Debug.Log("PlayerController initialized successfully");
        }
        void Update()
        {
            if (_inputHandler == null || _inputHandler.Player == null)
            {
                Debug.LogError("Input system became unavailable!");
                enabled = false;
                return;
            }

            CheckStates();
            HandleSprintStamina();

            if (IsAffectedByGravity)
                ApplyGravity();

            if (CanCrouch)
            {
                ApplyHeight();
                _animator.SetBool("isCrouching", IsCrouching);
            }

            _speedMultiplier = GetSpeedMultiplier();
            
            if (!IsGrounded && _moveVelocityHorizontalInAir == Vector3.zero)
                _moveVelocityHorizontalInAir = _moveVelocityHorizontal;

            if (CanJump && !_dialogueActive)
                ApplyJump();

            if (CanMove && !_dialogueActive)
            {
                ApplyMove();
            }
            else if (_dialogueActive)
            {
                // Гасим остаточную скорость, иначе персонаж «доезжает» по инерции.
                _moveVelocityHorizontal = Vector3.zero;

                if (_animator != null)
                {
                    _animator.SetFloat("moveX", 0f);
                    _animator.SetFloat("moveY", 0f);
                }
            }

            FinalizeMove();
            _characterController.Move(_moveVelocity * Time.deltaTime);
        }
        // Добавь эти методы в PlayerController.cs
        public void SetMovementEnabled(bool isEnabled)
        {
            CanMove = isEnabled;
            if (!isEnabled) 
            {
                _moveVelocityHorizontal = Vector3.zero;
                _animator.SetFloat("moveX", 0f);
                _animator.SetFloat("moveY", 0f);
            }
        }
        void HandleSprintStamina()
        {
            if (_stamina == null)
                return;

            // После истощения ждём, пока игрок отпустит Shift.
            if (_sprintBlockedUntilRelease)
            {
                if (!_inputHandler.Player.CachedSprintValue)
                    _sprintBlockedUntilRelease = false;

                IsSprinting = false;
                return;
            }

            if (!IsSprinting)
                return;

            // Если стамины уже нет — прекращаем бег.
            if (_stamina.IsExhausted ||
                !_stamina.TrySpendSprintStamina(Time.deltaTime))
            {
                _sprintBlockedUntilRelease = true;
                IsSprinting = false;
            }
        }

        public void SetJumpEnabled(bool isEnabled) => CanJump = isEnabled;

        public void SetCrouchEnabled(bool isEnabled) => CanCrouch = isEnabled;
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            // Обнаружение платформы
            IMovingObject movingObject = hit.gameObject.GetComponent<IMovingObject>();
            if (movingObject != null && IsGrounded && hit.moveDirection.y < -0.3f)
            {
                // Игрок стоит на движущемся объекте
                Debug.Log($"PlayerController: встал на платформу: {hit.gameObject.name}");
                _currentPlatform = hit.transform;
                _currentPlatformMover = movingObject;
            }
            else if (_currentPlatform == hit.transform && !IsGrounded)
            {
                // Игрок больше не на платформе
                Debug.Log($"PlayerController: сбросил платформу: {hit.gameObject.name}");
                _currentPlatform = null;
                _currentPlatformMover = null;
            }
            
            // Логика толкания объектов
            if (!CanPush)
                return;

            Rigidbody body = hit.rigidbody;

            // No rigidbody
            if (body == null || body.isKinematic)
                return;

            // We dont want to push objects below us
            if (hit.moveDirection.y < -0.3f)
                return;

            // Calculate push direction from move direction
            // We only push objects to the sides never up and down
            Vector3 pushDir = new(hit.moveDirection.x, 0f, hit.moveDirection.z);

            // Apply the push
            body.AddForce(pushDir * PushPower);
        }
        void OnDrawGizmos()
        {
            if (IsMoving)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawRay(transform.position + _characterController.center, _moveVelocityHorizontal * 0.5f);
            }
            if (IsCrouching)
            {
                Gizmos.color = Color.red;
                Gizmos.DrawRay(transform.position + new Vector3(0f, _defaultHeight * CrouchHeightMultiplier, 0f), Vector3.up * (_defaultHeight - (_defaultHeight * CrouchHeightMultiplier)));
            }
            Gizmos.color = Color.red;
            Gizmos.DrawSphere(transform.position + new Vector3(0f, _defaultHeight, 0f), 0.02f);
        }

        void CheckStates()
        {
            // Обработка платформы
            UpdatePlatformState();

            if (_inputHandler == null || _inputHandler.Player == null)
            {
                Debug.LogWarning("InputHandler or Player is null in CheckStates()");
                return;
            }
            CurrentVelocity = _characterController.velocity;
            CurrentSpeed = CurrentVelocity.magnitude;
            IsGrounded = _characterController.isGrounded;
            IsCeiling = (_characterController.collisionFlags & CollisionFlags.Above) != 0;
            IsCollideSides = (_characterController.collisionFlags & CollisionFlags.Sides) != 0;
            IsMoving = CurrentSpeed != 0f;
            CheckOverheadObstaсles();
            IsCrouching = CanCrouch && _inputHandler.Player.CachedCrouchValue || !_canStandHere;
            IsSprinting = CanSprint && IsGrounded && IsMoving && _inputHandler.Player.CachedSprintValue && !IsCrouching;
        }
        void UpdatePlatformState()
        {
            bool isOnPlatform = _currentPlatformMover != null && IsGrounded;
            
            if (isOnPlatform)
            {
                ProcessPlatformMovement();
            }
            else
            {
                HandlePlatformDetachment();
            }
        }
        
        void ProcessPlatformMovement()
        {
            // Получаем скорости платформы
            _platformVelocity = _currentPlatformMover.GetVelocity();
            _platformAngularVelocity = _currentPlatformMover.GetAngularVelocity();
            // Вычисляем скорость с учетом углового вращения
            CalculateRotationalVelocity();
        
            _wasOnPlatformLastFrame = true;
            
            // Применяем вращение платформы к персонажу
            ApplyPlatformRotation();
        }
        
        void CalculateRotationalVelocity()
        {
            if (_platformAngularVelocity.sqrMagnitude <= 0.0001f)
                return;
            
            Vector3 centerOfRotation = _currentPlatformMover.GetCenterOfMass();
            Vector3 characterPosition = transform.position + _characterController.center;
            Vector3 centerToCharacter = characterPosition - centerOfRotation;
            
            // Вычисляем скорость точки на вращающемся объекте
            Quaternion rotationFromPlatform = Quaternion.Euler(Mathf.Rad2Deg * _platformAngularVelocity * Time.deltaTime);
            Vector3 rotatedPoint = centerOfRotation + (rotationFromPlatform * centerToCharacter);
            Vector3 velocityFromRotation = (rotatedPoint - characterPosition) / Time.deltaTime;
            
            _platformVelocity += velocityFromRotation;
        }
        
        void ApplyPlatformRotation()
        {
            if (_platformAngularVelocity.sqrMagnitude <= 0.0001f)
                return;
            
            // Применяем вращение платформы к персонажу (только по Y оси)
            float yRotation = _platformAngularVelocity.y * Mathf.Rad2Deg * Time.deltaTime;
            transform.Rotate(0f, yRotation, 0f);
        }
        
        void HandlePlatformDetachment()
        {
            // Если мы были на платформе и теперь в воздухе - сохраняем импульс
            if (_wasOnPlatformLastFrame && !IsGrounded)
            {
                // Импульс сохраняется в _lastPlatformVelocity и будет применен в FinalizeMove
                // Не сбрасываем _wasOnPlatformLastFrame, чтобы импульс применялся пока не приземлимся
            }
            else if (IsGrounded)
            {
                // Приземлились - сбрасываем состояние платформы
                _lastPlatformVelocity = Vector3.zero;
                _wasOnPlatformLastFrame = false;
            }
            
            _currentPlatform = null;
            _currentPlatformMover = null;
            _platformVelocity = Vector3.zero;
            _platformAngularVelocity = Vector3.zero;
        }
        
        void ApplyGravity()
        {
            // Stop vertical velocity dropping when grounded
            if (IsGrounded && _moveVelocityVertical.y < 0f)
            {
                _moveVelocityVertical.y = Gravity * 0.5f;
                _moveVelocityHorizontalInAir = Vector3.zero;
            }

            // Applying gravity in flight
            if (!IsGrounded && _moveVelocityVertical.y > 0f)
            {
                _animator.SetTrigger("InAir");
                _moveVelocityVertical.y += Gravity * Time.deltaTime;
            }

            // Applying more gravity on landing
            // It makes jump less floaty and more controllable when landing
            if (!IsGrounded && _moveVelocityVertical.y <= 0f)
            {
                _animator.SetTrigger("Landing");
                _moveVelocityVertical.y += 2f * Gravity * Time.deltaTime;
            }
        }

        void CheckOverheadObstaсles()
        {
            // Checking for overhead obstacles
            Vector3 originInCrouchHeight = transform.position + new Vector3(0f, _defaultHeight * CrouchHeightMultiplier, 0f);
            float distanceToDefaultHeight = _defaultHeight - (_defaultHeight * CrouchHeightMultiplier);
            _canStandHere = !Physics.Raycast(originInCrouchHeight, Vector3.up, distanceToDefaultHeight);
        }
        void ApplyHeight()
        {
            if (!_canStandHere)
            {
                return;
            }

            // Accelerate or decelerate to target height
            float currentHeight = _characterController.height;
            Vector3 currentCenter = _characterController.center;
            Vector3 curentCameraPivotPosition = _cameraController.GetCameraPivotLocalPosition();
            float targetHeight;
            Vector3 targetCenter;
            Vector3 targetCameraPivotPosition;
            if (!IsCrouching)
            {
                targetHeight = _defaultHeight;
                targetCenter = _defaultCenter;
                targetCameraPivotPosition = _defaultCameraPivotPosition;
            }
            else
            {
                targetHeight = CrouchHeightMultiplier * _defaultHeight;
                targetCenter = _defaultCenter - new Vector3(0f, _defaultCenter.y * CrouchHeightMultiplier, 0f);
                targetCameraPivotPosition = _defaultCameraPivotPosition - new Vector3(0f, _defaultCameraPivotPosition.y * CrouchHeightMultiplier, 0f);
            }

            float offset = 0.01f;
            if (currentHeight < targetHeight - offset
                || currentHeight > targetHeight + offset)
            {
                _characterController.height = Mathf.Lerp(currentHeight, targetHeight, Time.deltaTime * HeightAcceleration);
                _characterController.center = Vector3.Lerp(currentCenter, targetCenter, Time.deltaTime * HeightAcceleration);
                _cameraController.SetCameraPivotLocalPosition(Vector3.Lerp(curentCameraPivotPosition,
                                                                          targetCameraPivotPosition,
                                                                          Time.deltaTime * HeightAcceleration));
            }
            else
            {
                _characterController.height = targetHeight;
                _characterController.center = targetCenter;
                _cameraController.SetCameraPivotLocalPosition(targetCameraPivotPosition);
            }
        }
        void ApplyJump()
        {
            if (IsGrounded)
            {
                if (_inputHandler.Player.CachedJumpValue)
                {
                    _animator.SetTrigger("Takeoff");
                    // Sqrt(-2 * g * h) = how much velocity needed to reach desired height
                    _moveVelocityVertical.y = Mathf.Sqrt(-2f * Gravity * JumpHeight);
                    _speedMultiplierInAir = _speedMultiplier;

                }
                else
                {
                    _speedMultiplierInAir = GetSpeedMultiplier();
                }
            }
        }
        float GetSpeedMultiplier()
        {
            if (IsCrouching)
                return CrouchSpeedMultiplier;

            if (IsSprinting)
                return SprintSpeedMultiplier;

            return 1f;
        }
        void ApplyMove()
        {
            Vector2 moveInput = _inputHandler.Player.CachedMoveValue;

            // Calculating target speed
            float targetSpeed;
            if (IsGrounded)
                targetSpeed = MoveSpeed * _speedMultiplier;
            else
                targetSpeed = MoveSpeed * _speedMultiplierInAir;

            if (moveInput == Vector2.zero)
                targetSpeed = 0f;

            // Accelerate or decelerate to target speed
            Vector3 horizontalPlatformVelocity = new Vector3(_platformVelocity.x, 0f, _platformVelocity.z);
            Vector3 horizontalCurrentVelocity = new Vector3(CurrentVelocity.x, 0f, CurrentVelocity.z);

            float currentHorizontalSpeed = (horizontalCurrentVelocity - horizontalPlatformVelocity).magnitude;
            float offset = 0.1f;
            if ((currentHorizontalSpeed < targetSpeed - offset
                || currentHorizontalSpeed > targetSpeed + offset) && _lastPlatformVelocity == _platformVelocity)
            {
                _speed = Mathf.Lerp(currentHorizontalSpeed, targetSpeed *  moveInput.magnitude, Time.deltaTime * MoveAcceleration);
            }
            else
            {
                _speed = targetSpeed;
            }

            // Applying movement
            if (moveInput != Vector2.zero)
            {
                _targetRotation = Mathf.Atan2(moveInput.x, moveInput.y) * Mathf.Rad2Deg + _cameraController.CameraYaw;
            }
            _targetDirection = Quaternion.Euler(0f, _targetRotation, 0f) * Vector3.forward;

            var input = moveInput;
            _animator.SetFloat("moveX", input.x * _speed);
            _animator.SetFloat("moveY", input.y * _speed);

            // Finalize horizontal velocity
            _moveVelocityHorizontal = _targetDirection * _speed;
        }
        void FinalizeMove()
        {
            // Keep horizonal velocity in air
            if (!CanMoveInAir && _moveVelocityHorizontalInAir != Vector3.zero)
                _moveVelocityHorizontal = _moveVelocityHorizontalInAir;
            
            // Check if player under the ceiling
            if (IsCeiling && _moveVelocityVertical.y > 0f)
                _moveVelocityVertical.y = 0f;

            // Добавляем скорость платформы, если мы на ней
            if (_currentPlatformMover != null && IsGrounded)
            {
                // Добавляем горизонтальную составляющую скорости платформы к горизонтальной скорости
                Vector3 horizontalPlatformVelocity = new Vector3(_platformVelocity.x, 0f, _platformVelocity.z);
                _moveVelocityHorizontal += horizontalPlatformVelocity;
            }
            // Сохраняем импульс при отрыве от платформы
            else if (_wasOnPlatformLastFrame && !IsGrounded && _lastPlatformVelocity.sqrMagnitude > 0.01f)
            {
                // Добавляем горизонтальную составляющую скорости платформы к горизонтальной скорости
                Vector3 horizontalPlatformVelocity = new Vector3(_lastPlatformVelocity.x, 0f, _lastPlatformVelocity.z);
                _moveVelocityHorizontal += horizontalPlatformVelocity;
                
                // Постепенно уменьшаем сохраненный импульс для более реалистичного поведения
                _lastPlatformVelocity *= 0.95f;
            }

            if (_currentPlatformMover != null && IsGrounded)
                _lastPlatformVelocity = _platformVelocity;

            _moveVelocity = _moveVelocityHorizontal + _moveVelocityVertical;
        }

        private void OnDialogueStarted() => _dialogueActive = true;
        private void OnDialogueCompleted() => _dialogueActive = false;

        private void OnDestroy()
        {
            if (_dialogueRunner == null) return;

            _dialogueRunner.onDialogueStart.RemoveListener(OnDialogueStarted);
            _dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueCompleted);
        }
    }
}
