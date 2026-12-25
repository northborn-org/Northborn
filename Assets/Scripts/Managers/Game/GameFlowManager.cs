using TheNorth.Events;
using UnityEngine;

namespace TheNorth
{
    /// <summary>
    /// Класс для манипуляций над игровым процессом
    /// </summary>
    public class GameFlowManager
    {
        private bool _isPaused;
        private float _timeScaleBeforePause;

        GameFlowManager()
        {
            _timeScaleBeforePause = TimeScale;
        }

        public bool IsPaused => _isPaused;
        public float TimeScale
        {
            get => Time.timeScale;
            set
            {
                Time.timeScale = value >= 0 ? value : Time.timeScale;
                EventBus.Events.GameFlowTimeScaleChanged?.Invoke(Time.timeScale);
            }
        }
        public int TargetFPS { get => Application.targetFrameRate; set => Application.targetFrameRate = value; }

        public void PauseGame()
        {
            _timeScaleBeforePause = TimeScale;
            TimeScale = 0f;
            _isPaused = true;
            EventBus.Events.GamePaused?.Invoke();
        }
        public void ResumeGame()
        {
            TimeScale = _timeScaleBeforePause != 0f ? _timeScaleBeforePause : 1f;
            _isPaused = false;
            EventBus.Events.GameResumed?.Invoke();
        }
        public void ResetTimeScale()
        {
            TimeScale = 1f;
        }
        public void ResetTargetFPS()
        {
            TargetFPS = 0;
        }
    }
}