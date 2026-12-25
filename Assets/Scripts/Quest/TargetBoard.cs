using System;
using UnityEngine;

namespace TheNorth.Quest
{
    /// <summary>Щит-мишень: очки по кольцам от центра. Не умирает и не разрушается.</summary>
    public class TargetBoard : MonoBehaviour
    {
        [Header("Щит")]
        [Tooltip("Пустышка в центре яблочка. Обязательна, если коллайдер/пивот покрывают всю стойку.")]
        [SerializeField] private Transform _center;

        [Tooltip("Радиус круглого щита в метрах (мировых единицах).")]
        [SerializeField, Min(0.01f)] private float _radius = 0.5f;

        [Tooltip("Локальная ось центра, вдоль которой смотрит стрелок.")]
        [SerializeField] private Vector3 _boardNormal = Vector3.forward;

        [Header("Кольца (доли радиуса)")]
        [SerializeField, Range(0.01f, 1f)] private float _bullseyeFraction = 0.30f;
        [SerializeField, Range(0.01f, 1f)] private float _innerFraction = 0.65f;

        [Header("Очки")]
        [SerializeField] private int _bullseyePoints = 11;
        [SerializeField] private int _innerPoints = 5;
        [SerializeField] private int _outerPoints = 1;

        public event Action<TargetBoard, int> Scored;

        private void Awake()
        {
            if (_center == null)
                Debug.LogWarning($"TargetBoard '{name}': не задан центр щита — кольца будут считаться от пивота объекта.");
        }

        public void Hit(Vector3 worldPoint)
        {
            Vector3 center = _center != null ? _center.position : transform.position;

            Transform planeSource = _center != null ? _center : transform;
            Vector3 normal = planeSource.TransformDirection(_boardNormal).normalized;

            // Проекция точки попадания в плоскость щита: угол втыкания стрелы не влияет.
            Vector3 offset = worldPoint - center;
            offset -= Vector3.Dot(offset, normal) * normal;

            float normalized = offset.magnitude / _radius;

            // Ножки, стойка, промах за щитом — очков не дают.
            if (normalized > 1f)
            {
                Debug.Log($"[TargetBoard] {name}: вне щита ({normalized:F2} радиуса) — очков нет.");
                return;
            }

            int points = normalized <= _bullseyeFraction ? _bullseyePoints
                       : normalized <= _innerFraction ? _innerPoints
                       : _outerPoints;

            Debug.Log($"[TargetBoard] {name}: {normalized:F2} радиуса → {points} очков");
            Scored?.Invoke(this, points);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Vector3 center = _center != null ? _center.position : transform.position;

            Transform planeSource = _center != null ? _center : transform;
            Vector3 normal = planeSource.TransformDirection(_boardNormal).normalized;

            UnityEditor.Handles.color = Color.yellow;
            UnityEditor.Handles.DrawWireDisc(center, normal, _radius);
            UnityEditor.Handles.color = Color.green;
            UnityEditor.Handles.DrawWireDisc(center, normal, _radius * _innerFraction);
            UnityEditor.Handles.color = Color.red;
            UnityEditor.Handles.DrawWireDisc(center, normal, _radius * _bullseyeFraction);
        }
#endif
    }
}