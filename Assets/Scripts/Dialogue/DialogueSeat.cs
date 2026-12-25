using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Место для Yarn-команды sit_player.
    /// Реестр ищет места по id без учёта регистра.
    /// Позиция и поворот игрока берутся из transform этого объекта.
    /// </summary>
    public class DialogueSeat : MonoBehaviour
    {
        [SerializeField] private string _id = "seat";

        private static readonly Dictionary<string, DialogueSeat> s_all =
            new Dictionary<string, DialogueSeat>(StringComparer.OrdinalIgnoreCase);

        public string Id => _id;

        public static DialogueSeat Get(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;

            string key = id.Trim();

            if (s_all.TryGetValue(key, out DialogueSeat cached) && cached != null)
                return cached;

            // Подстраховка, если объект выключен (Awake/OnEnable ещё не сработали)
            // или был добавлен в сцену позже.
            DialogueSeat[] all = FindObjectsByType<DialogueSeat>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (DialogueSeat seat in all)
            {
                if (seat == null) continue;
                if (!string.Equals(seat._id, key, StringComparison.OrdinalIgnoreCase)) continue;

                s_all[key] = seat;
                return seat;
            }

            Debug.LogWarning($"[DialogueSeat] место '{id}' не найдено.");
            return null;
        }

        private void OnEnable()
        {
            if (!string.IsNullOrWhiteSpace(_id))
                s_all[_id.Trim()] = this;
        }

        private void OnDisable()
        {
            if (string.IsNullOrWhiteSpace(_id)) return;

            string key = _id.Trim();
            if (s_all.TryGetValue(key, out DialogueSeat seat) && seat == this)
                s_all.Remove(key);
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(transform.position, 0.2f);
            Gizmos.DrawRay(transform.position, transform.forward * 0.7f);
        }
#endif
    }
}