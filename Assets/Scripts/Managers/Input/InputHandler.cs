using UnityEngine;
using UnityEngine.InputSystem;
using TheNorth;
using Zenject;

namespace TheNorth
{
    /// <summary>
    /// Считывает пользовательский ввод, связанный с <see cref="InputActions"/>
    /// </summary>
    /// <remarks>
    /// <c>После изменений в файле проекта типа InputActions обязательно скорректируйте этот класс</c>
    /// </remarks>
    /// <seealso cref="https://docs.unity3d.com/Packages/com.unity.inputsystem@1.14/manual/index.html"/>
    [RequireComponent(typeof(PlayerActionsReader))]
    public class InputHandler : MonoBehaviour
    {
        PlayerActionsReader _player;

        public PlayerActionsReader Player 
        { 
            get 
            {
                if (_player == null)
                    _player = GetComponent<PlayerActionsReader>();
                return _player;
            }
        }
        void Awake()
        {
            // Гарантируем инициализацию
            if (_player == null)
                _player = GetComponent<PlayerActionsReader>();
                
            Debug.Log($"InputHandler: Player assigned - {_player != null}");
        }
    }
}
