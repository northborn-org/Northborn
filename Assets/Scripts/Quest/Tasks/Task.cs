using System;
using UnityEngine;

namespace TheNorth.Quest.Tasks
{
    public abstract class Task : ScriptableObject
    {
        protected static readonly QuestSystem _questSystem = QuestSystem.Instance;

#if UNITY_EDITOR
        public bool IsRunning { get; set; }
#endif
        public string Description { get; set; }
        public Action TaskCompleted { get; set; }

        public abstract void Init();
    }
}
