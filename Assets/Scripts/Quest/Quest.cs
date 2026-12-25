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

        public event Action<Quest> QuestCompleted;
        public event Action<Task> TaskStarted;

        public IEnumerable<Task> Tasks => _tasks;
        public Task CurrentTask { get; private set; }
        public bool HasCompleted => _completedTasks >= _tasks.Count;
        public string Description => _description;
        public bool IsActive { get; set; }

        public void Init()
        {
            if (_tasks.Count == 0)
            {
                Debug.LogError($"Quest '{name}': РІ РєРІРµСЃС‚Рµ РЅРµС‚ Р·Р°РґР°С‡.", this);
                return;
            }

            Debug.Log($"[Quest] Init '{name}', РІС‹Р·С‹РІР°РµС‚: " +
              $"{new System.Diagnostics.StackTrace().GetFrame(1)?.GetMethod()?.DeclaringType?.Name}", this);

            IsActive = true;
            _completedTasks = 0;
            StartTask(_tasks[0]);
        }

        private void StartTask(Task task)
        {
            CurrentTask = task;

#if UNITY_EDITOR
            task.IsRunning = true;
#endif

            Debug.Log($"[Quest] РёРЅРёС†РёР°Р»РёР·Р°С†РёСЏ СЌС‚Р°РїР° '{task.GetType().Name}'", this);
            task.Init();
            Debug.Log($"[Quest] СЌС‚Р°Рї '{task.GetType().Name}' РёРЅРёС†РёР°Р»РёР·РёСЂРѕРІР°РЅ", this);

            task.TaskCompleted += OnTaskCompleted;

            // РЈРІРµРґРѕРјР»СЏРµРј РјРѕСЃС‚/UI СѓР¶Рµ РїРѕСЃР»Рµ С‚РѕРіРѕ, РєР°Рє СЌС‚Р°Рї РіРѕС‚РѕРІ Рє СЂР°Р±РѕС‚Рµ.
            // РСЃРєР»СЋС‡РµРЅРёРµ РІ РїРѕРґРїРёСЃС‡РёРєРµ РЅРµ РґРѕР»Р¶РЅРѕ РѕСЃС‚Р°РІР»СЏС‚СЊ СЌС‚Р°Рї РЅРµРёРЅРёС†РёР°Р»РёР·РёСЂРѕРІР°РЅРЅС‹Рј.
            try
            {
                TaskStarted?.Invoke(task);
            }
            catch (System.Exception exception)
            {
                Debug.LogException(exception, this);
            }

        }

        private void OnTaskCompleted()
        {
            var finished = CurrentTask;

            if (finished != null)
            {
                finished.TaskCompleted -= OnTaskCompleted;
                finished.Teardown();

#if UNITY_EDITOR
                finished.IsRunning = false;
#endif
            }

            _completedTasks++;

            if (HasCompleted)
            {
                CurrentTask = null;
                IsActive = false;

                QuestCompleted?.Invoke(this);
                QuestCompleted = null;
                return;
            }

            StartTask(_tasks[_completedTasks]);
        }

        public void AddTask(Task task) => _tasks.Add(task);
        public void RemoveTask(Task task) => _tasks.Remove(task);

        /// <summary>Привести квест в исходное состояние (защита от состояния, пережившего перезапуск Play Mode).</summary>
        public void ResetQuest()
        {
            if (CurrentTask != null)
            {
                CurrentTask.TaskCompleted -= OnTaskCompleted;
                CurrentTask.Teardown();
                CurrentTask = null;
            }

            _completedTasks = 0;
            IsActive = false;
        }
    }
}