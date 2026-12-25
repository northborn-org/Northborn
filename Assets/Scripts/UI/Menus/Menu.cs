using UnityEngine;

namespace TheNorth.UI
{
    /// <summary>
    /// Абстрактный класс для всех UI меню
    /// </summary>
    public abstract class Menu : MonoBehaviour, IMenu
    {
        [Header("Menu Settings")]
        [SerializeField] private bool _showOnStart;
        [SerializeField] private RectTransform _targetMenu;

        private bool _isMenuActive;

        public RectTransform TargetMenu => _targetMenu;
        public bool IsMenuActive => _isMenuActive;

        protected virtual void Start()
        {
            ToggleMenuState(_showOnStart);
        }

        public virtual void ToggleMenuState(bool isActive)
        {
            _isMenuActive = isActive;
            _targetMenu.gameObject.SetActive(isActive);
        }
    }

    /// <summary>
    /// Интерфейс для создания всплывающих менюшек
    /// </summary>
    public interface IMenu
    {
        RectTransform TargetMenu { get; }
        bool IsMenuActive { get; }

        void ToggleMenuState(bool isActive);
    }

    /// <summary>
    /// Интерфейс для создания всплывающих менюшек, приостанавливающих игру
    /// </summary>
    public interface IPauseMenu : IMenu
    {
        void TogglePauseState(bool isPause);
    }
}