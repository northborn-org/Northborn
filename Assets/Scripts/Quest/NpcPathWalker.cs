using System;
using System.Collections.Generic;
using TheNorth.GameEntities;
using UnityEngine;
using UnityEngine.AI;

namespace TheNorth.Quest
{
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcPathWalker : MonoBehaviour
    {
        [SerializeField] private string _id = "reivnir";

        [Header("Движение")]
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private Transform[] _waypoints;
        [SerializeField] private float _arriveDistance = 0.3f;

        [Header("Поворот при ходьбе")]
        [SerializeField, Min(0f)]
        private float _walkTurnSpeed = 360f;

        [Header("После прибытия")]
        [SerializeField] private bool _facePlayerOnArrival = true;
        [SerializeField] private float _turnSpeed = 5f;

        [Header("Анимации (необязательно)")]
        [SerializeField] private Animator _animator;
        [SerializeField] private string _speedParameter = "Speed";

        private static readonly Dictionary<string, NpcPathWalker>
            s_all = new();

        private int _index;
        private bool _walking;
        private bool _previousUpdateRotation;

        public event Action<NpcPathWalker> Arrived;

        public bool HasArrived { get; private set; }
        public bool IsWalking => _walking;

        public static NpcPathWalker Get(string id)
        {
            return s_all.TryGetValue(id, out var walker)
                ? walker
                : null;
        }

        private void Awake()
        {
            if (_agent == null)
                _agent = GetComponent<NavMeshAgent>();

            s_all[_id] = this;
        }

        private void OnDestroy()
        {
            if (s_all.TryGetValue(_id, out var walker)
                && walker == this)
            {
                s_all.Remove(_id);
            }
        }

        private void OnDisable()
        {
            if (_walking)
                Stop();
        }

        public void Walk()
        {
            if (_waypoints == null || _waypoints.Length == 0)
            {
                Debug.LogWarning(
                    $"NpcPathWalker '{name}': не заданы точки маршрута",
                    this);
                return;
            }

            if (!_agent.isActiveAndEnabled || !_agent.isOnNavMesh)
            {
                Debug.LogError(
                    $"NpcPathWalker '{name}': агент не на NavMesh",
                    this);
                return;
            }

            if (!_walking)
                _previousUpdateRotation = _agent.updateRotation;

            // Управляем поворотом самостоятельно.
            _agent.updateRotation = false;

            _index = 0;
            _walking = true;
            HasArrived = false;

            _agent.isStopped = false;
            if (!TrySetWaypoint())
                return;

            Debug.Log(
                $"[Walker] {name}: пошёл по {_waypoints.Length} точкам",
                this);
        }

        public void Stop()
        {
            if (_walking && _agent != null)
                _agent.updateRotation = _previousUpdateRotation;

            _walking = false;

            if (_agent != null &&
                _agent.isActiveAndEnabled &&
                _agent.isOnNavMesh)
            {
                _agent.ResetPath();
            }

            SetAnimatorSpeed(0f);
        }

        private void Update()
        {
            if (_agent == null || !_agent.isActiveAndEnabled)
            {
                if (_walking)
                    Stop();
                return;
            }

            SetAnimatorSpeed(_agent.velocity.magnitude);

            if (_walking)
            {
                if (!_agent.isOnNavMesh)
                {
                    Stop();
                    return;
                }

                RotateTowardsMovement();

                if (_agent.pathPending)
                    return;
                if (_agent.pathStatus == NavMeshPathStatus.PathInvalid)
                {
                    Stop();
                    return;
                }

                if (_agent.remainingDistance >
                    Mathf.Max(_agent.stoppingDistance, _arriveDistance))
                    return;

                _index++;

                if (_index >= _waypoints.Length)
                {
                    Arrive();
                    return;
                }

                TrySetWaypoint();
                return;
            }

            if (HasArrived && _facePlayerOnArrival)
            {
                var opponent = GetComponent<TrainingOpponent>();

                if (opponent == null ||
                    opponent.State == TrainingOpponent.CombatState.Idle)
                {
                    FacePlayer();
                }
            }
        }

        private bool TrySetWaypoint()
        {
            var waypoint = _waypoints[_index];
            if (waypoint != null && _agent.SetDestination(waypoint.position))
                return true;

            Debug.LogWarning($"NpcPathWalker '{name}': не удалось начать движение к точке {_index}.", this);
            Stop();
            return false;
        }

        private void RotateTowardsMovement()
        {
            Vector3 direction = _agent.velocity;
            direction.y = 0f;

            // Если NPC только начинает движение.
            if (direction.sqrMagnitude < 0.001f)
            {
                direction = _agent.desiredVelocity;
                direction.y = 0f;
            }

            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                _walkTurnSpeed * Time.deltaTime);
        }

        private void Arrive()
        {
            _walking = false;
            HasArrived = true;

            _agent.ResetPath();
            _agent.updateRotation = _previousUpdateRotation;

            SetAnimatorSpeed(0f);

            Debug.Log($"[Walker] {name}: прибыл на место", this);

            Arrived?.Invoke(this);
        }

        private void FacePlayer()
        {
            var player = PlayerEntity.Instance;

            if (player == null)
                return;

            Vector3 direction =
                player.transform.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                Time.deltaTime * _turnSpeed);
        }

        private void SetAnimatorSpeed(float value)
        {
            if (_animator != null &&
                !string.IsNullOrEmpty(_speedParameter))
            {
                _animator.SetFloat(_speedParameter, value);
            }
        }
    }
}