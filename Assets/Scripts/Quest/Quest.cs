using System;
using System.Collections.Generic;
using TheNorth.Quest.Tasks;
using UnityEngine;

namespace TheNorth.Quest
{
    [CreateAssetMenu(fileName = "new_quest", menuName = "The North/Quest")]
    public sealed class Quest : ScriptableObject
    {
        [SerializeField] private string _description;
        [SerializeField] private List<Task> _tasks = new();

        private int _completedTasks;

        // TODO: Выдача денег или опыта за выполнение квеста?
        public event Action<Quest> QuestCompleted;
        public IEnumerable<Task> Tasks => _tasks;
        public bool HasCompleted => _completedTasks >= _tasks.Count;
        public string Description => _description;
        public bool IsActive { get; set; }

        public void Init()
        {
            IsActive = true;
            _completedTasks = 0;
            var task = _tasks.Front();

#if UNITY_EDITOR
            task.IsRunning = true;
#endif
            task.Init();

            task.TaskCompleted += OnTaskCompleted;
        }

        private void OnTaskCompleted()
        {
#if UNITY_EDITOR
            _tasks[_completedTasks].IsRunning = false;
#endif
            _completedTasks++;

            if (HasCompleted)
            {
                IsActive = false;
                QuestCompleted?.Invoke(this);
                QuestCompleted = null;
            }
            else
            {
                var task = _tasks[_completedTasks];
#if UNITY_EDITOR
                task.IsRunning = true;
#endif
                task.Init();
            }
        }

        public void AddTask(Task task) => _tasks.Add(task);
        public void RemoveTask(Task task) => _tasks.Remove(task);
    }
}
