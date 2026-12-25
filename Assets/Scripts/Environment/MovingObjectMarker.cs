using UnityEngine;

namespace TheNorth
{
    /// <summary>
    /// Компонент-маркер для объектов, которые могут двигать игрока
    /// Автоматически вычисляет скорость на основе изменения позиции и вращения
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class MovingObjectMarker : MonoBehaviour, IMovingObject
    {
        private Rigidbody _rigidbody;
        private Vector3 _lastPosition;
        private Quaternion _lastRotation;
        private Vector3 _velocity;
        private Vector3 _angularVelocity;
        
        void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.isKinematic = true;
            _lastPosition = transform.position;
            _lastRotation = transform.rotation;
        }
        
        void FixedUpdate()
        {
            // Вычисляем скорость на основе изменения позиции
            if (Time.fixedDeltaTime > 0f)
            {
                _velocity = (transform.position - _lastPosition) / Time.fixedDeltaTime;
                
                // Вычисляем угловую скорость на основе изменения вращения
                Quaternion rotationDelta = transform.rotation * Quaternion.Inverse(_lastRotation);
                Vector3 eulerDelta = rotationDelta.eulerAngles;
                
                // Нормализуем углы в диапазон -180 до 180
                if (eulerDelta.x > 180f) eulerDelta.x -= 360f;
                if (eulerDelta.y > 180f) eulerDelta.y -= 360f;
                if (eulerDelta.z > 180f) eulerDelta.z -= 360f;
                
                _angularVelocity = (Mathf.Deg2Rad * eulerDelta) / Time.fixedDeltaTime;
            }
            
            _lastPosition = transform.position;
            _lastRotation = transform.rotation;
        }
        
        public Vector3 GetVelocity() => _velocity;
        
        public Vector3 GetAngularVelocity() => _angularVelocity;
        
        public Vector3 GetCenterOfMass() => _rigidbody != null ? transform.TransformPoint(_rigidbody.centerOfMass) : transform.position;
    }
}



