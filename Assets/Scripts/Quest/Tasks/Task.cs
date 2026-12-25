using System;
using UnityEngine;

namespace TheNorth.Quest.Tasks
{
    public abstract class Task : ScriptableObject
    {
        protected static readonly QuestSystem _questSystem = QuestSystem.Instance;
        public string Description { get; set; }

        /// <summary>Этап пройден — квест перейдёт к следующей задаче.</summary>
        public Action TaskCompleted { get; set; }

#if UNITY_EDITOR
        public bool IsRunning { get; set; }
#endif

        /// <summary>Запуск этапа: подписки, спавн, сброс значений.</summary>
        public abstract void Init();

        /// <summary>Повтор этапа без пересоздания квеста (ретрай из Yarn).</summary>
        public virtual void Restart()
        {
            Teardown();
            Init();
        }

        /// <summary>Снятие подписок. Вызывается перед Restart и при завершении этапа.</summary>
        public virtual void Teardown() { }

        /// <summary>Тик от TutorialBridge. Используйте deltaTime, а не Time.deltaTime.</summary>
        public virtual void Tick(float deltaTime) { }
    }
}
