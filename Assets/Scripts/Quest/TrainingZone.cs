using System;
using System.Collections.Generic;
using TheNorth.GameEntities;
using UnityEngine;

namespace TheNorth.Quest
{
    /// <summary>Триггер-зона с текстовым id: задачи находят её из ассета по строке.</summary>
    [RequireComponent(typeof(Collider))]
    public class TrainingZone : MonoBehaviour
    {
        [SerializeField] private string _id = "training_field";

        private static readonly Dictionary<string, TrainingZone> s_zones = new();

        public event Action<PlayerEntity> Entered;

        public static TrainingZone Get(string id) =>
            s_zones.TryGetValue(id, out var zone) ? zone : null;

        private void Awake()
        {
            var zoneCollider = GetComponent<Collider>();
            zoneCollider.isTrigger = true;
            s_zones[_id] = this;
        }

        private void OnDestroy()
        {
            if (s_zones.TryGetValue(_id, out var zone) && zone == this)
                s_zones.Remove(_id);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out PlayerEntity player))
                Entered?.Invoke(player);
        }
    }
}