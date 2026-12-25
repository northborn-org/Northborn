using UnityEngine;
using NaughtyAttributes;

namespace TheNorth
{
    /// <summary>
    /// Скрипт для движущейся платформы, которая перемещается между заданными точками
    /// </summary>
    [SelectionBase]
    [RequireComponent(typeof(Rigidbody))]
    [RequireComponent(typeof(MovingObjectMarker))]
    public class MovingPlatform : MonoBehaviour
    {
        [field: Header("Movement Settings")]
        [field: SerializeField, Tooltip("Точки, между которыми будет двигаться платформа")] 
        public Transform[] Waypoints { get; private set; }
        
        [field: SerializeField, Range(0.1f, 20f), Tooltip("Скорость движения платформы")]
        public float MoveSpeed { get; private set; } = 2f;
        
        [field: SerializeField, Tooltip("Задержка на каждой точке (в секундах)")]
        public float WaitTime { get; private set; } = 1f;
        
        [field: SerializeField, Tooltip("Движение по кругу (true) или туда-обратно (false)")]
        public bool Loop { get; private set; } = true;
        
        [field: SerializeField, Tooltip("Плавное ускорение и замедление")]
        public bool SmoothMovement { get; private set; } = true;
        
        [field: SerializeField, ShowIf(nameof(SmoothMovement)), Range(0.1f, 10f), Tooltip("Скорость ускорения/замедления")]
        public float SmoothSpeed { get; private set; } = 5f;

        [field: Header("Rotation Settings")]
        [field: SerializeField, Tooltip("Вращать платформу во время движения")]
        public bool EnableRotation { get; private set; } = false;
        
        [field: SerializeField, ShowIf(nameof(EnableRotation)), Tooltip("Ось вращения (нормализованный вектор)")]
        public Vector3 RotationAxis { get; private set; } = Vector3.up;
        
        [field: SerializeField, ShowIf(nameof(EnableRotation)), Range(-360f, 360f), Tooltip("Скорость вращения (градусов в секунду)")]
        public float RotationSpeed { get; private set; } = 30f;


        [field: Header("Debug")]
        [field: SerializeField, ReadOnly] public int CurrentWaypointIndex { get; private set; }
        [field: SerializeField, ReadOnly] public bool IsMoving { get; private set; }
        [field: SerializeField, ReadOnly] public bool IsWaiting { get; private set; }

        Rigidbody _rigidbody;
        MovingObjectMarker _marker;
        int _currentIndex = 0;
        int _direction = 1; // 1 для движения вперед, -1 для движения назад
        float _waitTimer = 0f;

        void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.isKinematic = true; // Платформа должна быть кинематической
            _rigidbody.interpolation = RigidbodyInterpolation.Interpolate;
            
            _marker = GetComponent<MovingObjectMarker>();
            if (_marker == null)
            {
                Debug.LogError($"MovingPlatform на {gameObject.name}: MovingObjectMarker не найден! Добавьте компонент MovingObjectMarker.", this);
            }
        }

        void Start()
        {
            // Проверяем наличие точек
            if (Waypoints == null || Waypoints.Length < 2)
            {
                Debug.LogError($"MovingPlatform на {gameObject.name}: Необходимо минимум 2 точки для движения!", this);
                enabled = false;
                return;
            }

            // Проверяем, что все точки назначены
            for (int i = 0; i < Waypoints.Length; i++)
            {
                if (Waypoints[i] == null)
                {
                    Debug.LogError($"MovingPlatform на {gameObject.name}: Точка {i} не назначена!", this);
                    enabled = false;
                    return;
                }
            }

            // Устанавливаем начальную позицию на первую точку
            transform.position = Waypoints[0].position;
            CurrentWaypointIndex = 0;
        }

        void FixedUpdate()
        {
            if (Waypoints == null || Waypoints.Length < 2)
                return;

            // Применяем вращение платформы, если включено
            if (EnableRotation)
            {
                ApplyRotation();
            }

            // Ожидание на точке
            if (IsWaiting)
            {
                _waitTimer -= Time.fixedDeltaTime;
                if (_waitTimer <= 0f)
                {
                    IsWaiting = false;
                    IsMoving = true;
                }
                return;
            }

            // Движение к следующей точке
            Vector3 targetPosition = Waypoints[_currentIndex].position;
            Vector3 currentPosition = transform.position;
            float distance = Vector3.Distance(currentPosition, targetPosition);

            // Проверяем, достигли ли мы точки
            if (distance < 0.1f)
            {
                // Достигли точки - начинаем ожидание
                transform.position = targetPosition;
                IsMoving = false;
                IsWaiting = true;
                _waitTimer = WaitTime;

                // Переходим к следующей точке
                MoveToNextWaypoint();
            }
            else
            {
                // Движемся к точке
                IsMoving = true;
                Vector3 direction = (targetPosition - currentPosition).normalized;
                
                float speed = MoveSpeed;
                if (SmoothMovement)
                {
                    // Плавное ускорение и замедление
                    float distanceToTarget = distance;
                    float maxDistance = Vector3.Distance(Waypoints[GetPreviousIndex()].position, targetPosition);
                    float normalizedDistance = 1f - (distanceToTarget / maxDistance);
                    
                    // Кривая ускорения/замедления (smooth step)
                    float smoothFactor = normalizedDistance * normalizedDistance * (3f - 2f * normalizedDistance);
                    speed = Mathf.Lerp(0.1f, MoveSpeed, smoothFactor);
                }

                Vector3 movement = direction * speed * Time.fixedDeltaTime;
                _rigidbody.MovePosition(currentPosition + movement);
            }
        }
        
        void ApplyRotation()
        {
            // вычисляем дополнительный угол поворота
            Vector3 axis = RotationAxis.normalized;
            float angle = RotationSpeed * Time.fixedDeltaTime;
            Quaternion additionalRotation = Quaternion.AngleAxis(angle, axis);
            // копируем текущие rotation
            Quaternion currentRotation = _rigidbody.rotation;
            // итоговый rotation (композиция)
            Quaternion newRotation = currentRotation * additionalRotation;
            // сразу применяем на rigidbody
            _rigidbody.MoveRotation(newRotation);
        }

        void MoveToNextWaypoint()
        {
            if (Loop)
            {
                // Движение по кругу
                _currentIndex = (_currentIndex + 1) % Waypoints.Length;
            }
            else
            {
                // Движение туда-обратно
                _currentIndex += _direction;
                
                if (_currentIndex >= Waypoints.Length - 1)
                {
                    _currentIndex = Waypoints.Length - 1;
                    _direction = -1;
                }
                else if (_currentIndex <= 0)
                {
                    _currentIndex = 0;
                    _direction = 1;
                }
            }
            
            CurrentWaypointIndex = _currentIndex;
        }

        int GetPreviousIndex()
        {
            if (Loop)
            {
                return (_currentIndex - 1 + Waypoints.Length) % Waypoints.Length;
            }
            else
            {
                int prev = _currentIndex - _direction;
                return Mathf.Clamp(prev, 0, Waypoints.Length - 1);
            }
        }


        #if UNITY_EDITOR
        void OnDrawGizmos()
        {
            if (Waypoints == null || Waypoints.Length < 2)
                return;

            // Рисуем линии между точками
            Gizmos.color = Color.yellow;
            for (int i = 0; i < Waypoints.Length; i++)
            {
                if (Waypoints[i] == null)
                    continue;

                // Точка
                Gizmos.DrawWireSphere(Waypoints[i].position, 0.3f);

                // Линия к следующей точке
                int nextIndex = Loop ? (i + 1) % Waypoints.Length : i + 1;
                if (nextIndex < Waypoints.Length && Waypoints[nextIndex] != null)
                {
                    Gizmos.DrawLine(Waypoints[i].position, Waypoints[nextIndex].position);
                }
            }

            // Рисуем стрелку направления движения
            if (Application.isPlaying && IsMoving && Waypoints != null && _currentIndex < Waypoints.Length)
            {
                Gizmos.color = Color.green;
                Vector3 direction = (Waypoints[_currentIndex].position - transform.position).normalized;
                Gizmos.DrawRay(transform.position, direction * 1f);
            }
        }

        void OnDrawGizmosSelected()
        {
            if (Waypoints == null || Waypoints.Length < 2)
                return;

            // Подсвечиваем текущую цель
            if (Application.isPlaying && _currentIndex < Waypoints.Length && Waypoints[_currentIndex] != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(Waypoints[_currentIndex].position, 0.5f);
            }
        }
        #endif
    }
}

