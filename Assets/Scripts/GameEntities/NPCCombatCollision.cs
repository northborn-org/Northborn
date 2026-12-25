using UnityEngine;
using UnityEngine.AI;
using TheNorth.Quest;

namespace TheNorth.GameEntities
{
    [DefaultExecutionOrder(500)]
    [RequireComponent(typeof(CharacterController))]
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(TrainingOpponent))]
    public class NPCCombatCollision : MonoBehaviour
    {
        [Header("Настройки столкновений")]

        [SerializeField, Min(0.1f)]
        private float _minimumDistance = 1.3f;

        [Header("Диагностика")]

        [SerializeField]
        private float _currentDistance;

        [SerializeField]
        private bool _collisionControlActive;

        private CharacterController _controller;
        private NavMeshAgent _agent;
        private TrainingOpponent _opponent;

        private bool _previousUpdatePosition;

        private void Awake()
        {
            _controller =
                GetComponent<CharacterController>();

            _agent =
                GetComponent<NavMeshAgent>();

            _opponent =
                GetComponent<TrainingOpponent>();
        }

        private void Update()
        {
            if (_agent == null ||
                !_agent.isActiveAndEnabled ||
                !_agent.isOnNavMesh ||
                _controller == null ||
                !_controller.enabled)
            {
                DisableCollisionControl();
                return;
            }

            bool inCombat =
                _opponent.State !=
                TrainingOpponent.CombatState.Idle;

            if (inCombat && !_collisionControlActive)
            {
                EnableCollisionControl();
            }
            else if (!inCombat && _collisionControlActive)
            {
                DisableCollisionControl();
            }
        }

        private void EnableCollisionControl()
        {
            _previousUpdatePosition = _agent.updatePosition;

            // Агент продолжает рассчитывать маршрут.
            // Перемещение выполняем через CharacterController.
            _agent.updatePosition = false;

            _agent.nextPosition = transform.position;

            _collisionControlActive = true;
        }

        private void LateUpdate()
        {
            if (!_collisionControlActive)
                return;

            if (_agent == null ||
                !_agent.isActiveAndEnabled ||
                !_agent.isOnNavMesh ||
                !_controller.enabled)
                return;

            Vector3 movement =
                _agent.nextPosition - transform.position;

            Vector3 horizontalMovement =
                new Vector3(
                    movement.x,
                    0f,
                    movement.z);

            var player = PlayerEntity.Instance;

            if (player != null)
            {
                Vector3 playerOffset =
                    player.transform.position -
                    transform.position;

                playerOffset.y = 0f;

                _currentDistance = playerOffset.magnitude;

                if (horizontalMovement.sqrMagnitude > 0.000001f)
                {
                    Vector3 direction =
                        horizontalMovement.normalized;

                    float requestedDistance =
                        horizontalMovement.magnitude;

                    float allowedDistance =
                        CombatDistance.LimitMovement(
                            transform.position,
                            direction,
                            requestedDistance,
                            player.transform.position,
                            _minimumDistance);

                    horizontalMovement =
                        direction * allowedDistance;
                }
            }

            movement.x = horizontalMovement.x;
            movement.z = horizontalMovement.z;

            // Перемещение с учётом физических столкновений.
            if (movement.sqrMagnitude > 0.000001f)
            {
                _controller.Move(movement);
            }

            // Синхронизация агента с фактической позицией.
            _agent.nextPosition = transform.position;
        }

        private void DisableCollisionControl()
        {
            if (!_collisionControlActive)
                return;

            if (_agent != null)
            {
                if (_agent.isActiveAndEnabled &&
                    _agent.isOnNavMesh)
                {
                    _agent.nextPosition = transform.position;
                }

                _agent.updatePosition =
                    _previousUpdatePosition;
            }

            _collisionControlActive = false;
        }

        private void OnDisable()
        {
            DisableCollisionControl();
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;

            UnityEditor.Handles.color = Color.red;

            UnityEditor.Handles.DrawWireDisc(
                transform.position + Vector3.up * 0.1f,
                Vector3.up,
                _minimumDistance);
        }
#endif
    }
}