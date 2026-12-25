using NaughtyAttributes;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using Zenject;

namespace TheNorth.UI
{
    public class PauseMenu : Menu, IPauseMenu
    {
        [Header("Settings")]
        [Scene] public int MainMenuScene = 0;

        [Inject] readonly InputActions _input;
        [Inject] readonly GameFlowManager _gameFlowManager;

        void Update()
        {
            if (_input.Global.Pause.WasReleasedThisFrame())
            {
                ToggleMenuState(!IsMenuActive);
            }
        }

        public override void ToggleMenuState(bool isActive)
        {
            base.ToggleMenuState(isActive);
            InputManager.ToggleCursorState(!isActive);
            TogglePauseState(isActive);
        }
        public void TogglePauseState(bool isPause)
        {
            if (isPause)
                _gameFlowManager.PauseGame();
            else
                _gameFlowManager.ResumeGame();
        }

        public void Button_Continue()
        {
            ToggleMenuState(false);
        }
        public void Button_Settings()
        {

        }
        public void Button_Menu()
        {
            SceneManager.LoadScene(MainMenuScene);
        }
        public void Button_Exit()
        {
#if UNITY_EDITOR
            EditorApplication.ExitPlaymode();
#endif
            Application.Quit();
        }
    }
}