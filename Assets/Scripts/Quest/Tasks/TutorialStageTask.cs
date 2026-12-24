using System;
using UnityEngine;

namespace TheNorth.Quest.Tasks
{
    /// <summary>
    /// Этап туториала: узлы Yarn на вход/победу/провал и UI-подсказка с клавишами.
    /// </summary>
    public abstract class TutorialStageTask : Task
    {
        [Header("Узлы Yarn")]
        [SerializeField] private string _introNode;
        [SerializeField] private string _winNode;
        [SerializeField] private string _failNode;

        [Header("Подсказка управления")]
        [Tooltip("UI-префаб с клавишами. Показывается, пока активен этап.")]
        [SerializeField] private GameObject _hintPrefab;

        /// <summary>(этап, победа?) — раунд закончился, этап ещё не пройден.</summary>
        public event Action<TutorialStageTask, bool> RoundFinished;

        public string IntroNode => _introNode;
        public string WinNode => _winNode;
        public string FailNode => _failNode;
        public GameObject HintPrefab => _hintPrefab;

        private bool _roundFinished;

        public sealed override void Init()
        {
            _roundFinished = false;
            Bind();
        }

        public sealed override void Teardown() => Unbind();

        protected abstract void Bind();
        protected abstract void Unbind();

        protected void FinishRound(bool isWin)
        {
            if (_roundFinished) return;

            _roundFinished = true;
            RoundFinished?.Invoke(this, isWin);
        }

        public void CompleteTask() => TaskCompleted?.Invoke();
    }
}