using System;
using System.Collections.Generic;
using TheNorth.GameEntities;
using UnityEngine;
using UnityEngine.AI;

namespace TheNorth.Quest
{
    /// <summary>Ведёт NPC по точкам через NavMesh. Реестр по id, как у TrainingOpponent.</summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public class NpcPathWalker : MonoBehaviour
    {
        [SerializeField] private string _id = "reivnir";

        [Header("Движение")]
        [SerializeField] private NavMeshAgent _agent;
        [SerializeField] private Transform[] _waypoints;
        [SerializeField] private float _arriveDistance = 0.3f;

        [Header("После прибытия")]
        [SerializeField] private bool _facePlayerOnArrival = true;
        [SerializeField] private float _turnSpeed = 5f;

        [Header("Анимации (необязательно)")]
        [SerializeField] private Animator _animator;
        [SerializeField] private string _speedParameter = "Speed";

        private static readonly Dictionary<string, NpcPathWalker> s_all = new();

        private int _index;
        private bool _walking;

        public event Action<NpcPathWalker> Arrived;

        public bool HasArrived { get; private set; }
        public bool IsWalking => _walking;

        public static NpcPathWalker Get(string id) => s_all.TryGetValue(id, out var walker) ? walker : null;

        private void Awake()
        {
            if (_agent == null)
                _agent = GetComponent<NavMeshAgent>();

            s_all[_id] = this;
        }

        private void OnDestroy()
        {
            if (s_all.TryGetValue(_id, out var walker) && walker == this)
                s_all.Remove(_id);
        }

        public void Walk()
        {
            if (_waypoints == null || _waypoints.Length == 0)
            {
                Debug.LogWarning($"NpcPathWalker '{name}': не заданы точки маршрута", this);
                return;
            }

            if (!_agent.isOnNavMesh)
            {
                Debug.LogError($"NpcPathWalker '{name}': агент не на NavMesh — запеките NavMesh в сцене", this);
                return;
            }

            _index = 0;
            _walking = true;
            HasArrived = false;
            _agent.isStopped = false;
            _agent.SetDestination(_waypoints[0].position);

            Debug.Log($"[Walker] {name}: пошёл по {_waypoints.Length} точкам", this);
        }

        public void Stop()
        {
            _walking = false;
            _agent.ResetPath();
            SetAnimatorSpeed(0f);
        }

        private void Update()
        {
            SetAnimatorSpeed(_agent.velocity.magnitude);

            if (_walking)
            {
                if (_agent.pathPending) return;
                if (_agent.remainingDistance > Mathf.Max(_agent.stoppingDistance, _arriveDistance)) return;

                _index++;

                if (_index >= _waypoints.Length)
                {
                    Arrive();
                    return;
                }

                _agent.SetDestination(_waypoints[_index].position);
                return;
            }

            if (HasArrived && _facePlayerOnArrival)
                FacePlayer();
        }

        private void Arrive()
        {
            _walking = false;
            HasArrived = true;

            _agent.ResetPath();
            SetAnimatorSpeed(0f);

            Debug.Log($"[Walker] {name}: прибыл на место", this);
            Arrived?.Invoke(this);
        }

        private void FacePlayer()
        {
            var player = PlayerEntity.Instance;
            if (player == null) return;

            Vector3 direction = player.transform.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f) return;

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                Quaternion.LookRotation(direction),
                Time.deltaTime * _turnSpeed);
        }

        private void SetAnimatorSpeed(float value)
        {
            if (_animator != null && !string.IsNullOrEmpty(_speedParameter))
                _animator.SetFloat(_speedParameter, value);
        }
    }
}