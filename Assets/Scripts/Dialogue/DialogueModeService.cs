using System;
using TheNorth.Items;
using TheNorth.UI;
using UnityEngine;

namespace TheNorth.Dialogue
{
    public enum DialogueMode
    {
        Conversation = 0,
        Council = 1,
        Bark = 2,
        Map = 3
    }

    /// <summary>
    /// Режимы диалога из раздела 5.1 дизайн-дока и связанные с ними
    /// блокировки управления/камеры (5.2) и HUD (3.2, зона 7).
    /// </summary>
    public class DialogueModeService : MonoBehaviour
    {
        private DialogueWindowUI _window;
        private DialogueManager _dialogueManager;
        private PlayerController _playerController;
        private PlayerCameraController _cameraController;
        private PlayerInteractor _interactor;
        private InventoryMenu _inventoryMenu;
        private GameObject _hud;

        private bool _dialogueActive;
        private string _controlsOverride;

        /// <summary>Режим «Свободный» (Bark) не блокирует управление (раздел 5.1).</summary>
        public static bool NonBlocking { get; private set; }

        public DialogueMode Mode { get; private set; } = DialogueMode.Conversation;
        public bool DialogueActive => _dialogueActive;

        public void Initialize(DialogueWindowUI window, DialogueManager dialogueManager)
        {
            _window = window;
            _dialogueManager = dialogueManager;
            _playerController = FindFirstObjectByType<PlayerController>(FindObjectsInactive.Include);
            _cameraController = FindFirstObjectByType<PlayerCameraController>(FindObjectsInactive.Include);
            _interactor = FindFirstObjectByType<PlayerInteractor>(FindObjectsInactive.Include);
            _inventoryMenu = FindFirstObjectByType<InventoryMenu>(FindObjectsInactive.Include);
        }

        public void BeginDialogue()
        {
            if (_dialogueActive) return;

            _dialogueActive = true;
            _controlsOverride = null;
            NonBlocking = false;
            Mode = DialogueMode.Conversation;
            if (_window != null) _window.ApplyMode(Mode);
            SetHudVisible(false);
            ApplyControlState();
        }

        public void EndDialogue()
        {
            if (!_dialogueActive) return;

            _dialogueActive = false;
            _controlsOverride = null;
            NonBlocking = false;
            Mode = DialogueMode.Conversation;
            if (_window != null)
            {
                _window.ApplyMode(Mode);
                _window.HideAll();
            }
            SetHudVisible(true);
            ApplyControlState();
            if (_dialogueManager != null) _dialogueManager.ResetCamera();
        }

        public void SetModeFromString(string value)
        {
            if (!Enum.TryParse(value, true, out DialogueMode mode))
            {
                Debug.LogWarning($"[Dialogue] Неизвестный режим диалога '{value}'. Ожидается: conversation, council, bark, map.");
                return;
            }
            SetMode(mode);
        }

        public void SetMode(DialogueMode mode)
        {
            Mode = mode;
            if (_window != null) _window.ApplyMode(mode);
            SetHudVisible(mode == DialogueMode.Bark);
            if (mode != DialogueMode.Conversation && _dialogueManager != null)
            {
                // В этих режимах авто-камеры нет — возвращаем геймплейную камеру.
                _dialogueManager.ResetCamera();
            }
            ApplyControlState();
        }

        public void SetControlsFromString(string value)
        {
            _controlsOverride = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToLowerInvariant();
            ApplyControlState();
        }

        /// <summary>Авто-камера по говорящему: только в режиме «Диалог» и без ручной команды camera.</summary>
        public void ApplyAutoCamera(string cameraName)
        {
            if (Mode != DialogueMode.Conversation || _dialogueManager == null) return;
            _dialogueManager.ApplyAutoCamera(cameraName);
        }

        /// <summary>Камера эха выбранного варианта (ГГ) — только в режиме «Диалог».</summary>
        public void ApplyEchoCamera(string cameraName)
        {
            if (Mode != DialogueMode.Conversation || _dialogueManager == null) return;
            _dialogueManager.ApplyEchoCamera(cameraName);
        }

        public void EndEchoCamera()
        {
            if (_dialogueManager != null) _dialogueManager.EndEchoCamera();
        }

        private void ApplyControlState()
        {
            DialogueMode mode = Mode;
            bool lockMove = _dialogueActive && mode != DialogueMode.Bark;
            bool lockLook = _dialogueActive && (mode == DialogueMode.Conversation || mode == DialogueMode.Map);
            bool lockInteract = _dialogueActive && mode != DialogueMode.Bark;
            bool lockInventory = _dialogueActive && mode != DialogueMode.Bark;

            switch (_dialogueActive ? _controlsOverride : null)
            {
                case "full":
                    lockMove = lockLook = lockInteract = lockInventory = false;
                    break;
                case "look_only":
                    lockMove = true;
                    lockLook = false;
                    lockInteract = true;
                    lockInventory = true;
                    break;
                case "interact":
                    lockMove = true;
                    lockLook = true;
                    lockInteract = false;
                    lockInventory = true;
                    break;
                case "none":
                    lockMove = true;
                    lockLook = true;
                    lockInteract = true;
                    lockInventory = true;
                    break;
            }

            // Управление персонажем (движение/атака) разрешено, когда снята блокировка движения:
            // режим Bark или команда <<controls full>>.
            NonBlocking = _dialogueActive && !lockMove;

            if (_playerController != null)
            {
                _playerController.SetMovementEnabled(!lockMove);
                _playerController.SetJumpEnabled(!lockMove);
                _playerController.SetCrouchEnabled(!lockMove);
            }
            if (_cameraController != null) _cameraController.SetCanLook(!lockLook);
            if (_interactor != null) _interactor.enabled = !lockInteract;
            if (_inventoryMenu != null)
            {
                if (lockInventory && _inventoryMenu.IsMenuActive)
                    _inventoryMenu.ToggleMenuState(false);
                _inventoryMenu.enabled = !lockInventory;
            }

            bool cursorUnlocked = lockMove || lockLook || lockInteract || lockInventory;
            InputManager.ToggleCursorState(!cursorUnlocked);
        }

        private void SetHudVisible(bool visible)
        {
            if (_hud == null) _hud = GameObject.Find("Player HUD");
            if (_hud != null && _hud.activeSelf != visible) _hud.SetActive(visible);
        }
    }
}
