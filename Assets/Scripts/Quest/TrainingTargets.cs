using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Quest
{
    /// <summary>Группа мишеней на сцене: задачи находят её по строковому id.</summary>
    public class TrainingTargets : MonoBehaviour
    {
        [SerializeField] private string _id = "archery";

        private static readonly Dictionary<string, TrainingTargets> s_groups = new();
        private readonly List<TargetBoard> _boards = new();

        /// <summary>Сколько очков принесло попадание (по всем мишеням группы).</summary>
        public event Action<int> Scored;

        public string Id => _id;
        public int Count => _boards.Count;

        public static TrainingTargets Get(string id)
        {
            if (s_groups.TryGetValue(id, out var cached) && cached != null)
                return cached;

            // Подстраховка: компонент мог быть на выключенном объекте (тогда Awake не вызывался)
            // или добавлен в сцену позже.
            var groups = FindObjectsByType<TrainingTargets>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);

            foreach (var group in groups)
            {
                if (group.Id != id) continue;

                s_groups[id] = group;
                return group;
            }

            Debug.LogError(
                $"TrainingTargets: группа '{id}' не найдена. " +
                $"Зарегистрированы: [{string.Join(", ", s_groups.Keys)}]; " +
                $"компонентов в сцене: {groups.Length}.");
            return null;
        }

        private void Awake()
        {
            s_groups[_id] = this;

            GetComponentsInChildren(true, _boards);

            foreach (var board in _boards)
                board.Scored += OnBoardScored;
        }

        private void OnDestroy()
        {
            foreach (var board in _boards)
            {
                if (board != null)
                    board.Scored -= OnBoardScored;
            }

            if (s_groups.TryGetValue(_id, out var group) && group == this)
                s_groups.Remove(_id);
        }

        private void OnBoardScored(TargetBoard board, int points) => Scored?.Invoke(points);
    }
}