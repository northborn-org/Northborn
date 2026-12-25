using TheNorth;
using TheNorth.GameEntities;
using TheNorth.Quest;
using Unity.Cinemachine;
using UnityEngine;
using Yarn;
using Yarn.Unity;

public class DialogueManager : MonoBehaviour
{
    [System.Serializable]
    public class CharacterCamera {
        public string cameraName;
        public CinemachineCamera virtualCamera;
    }
    public CharacterCamera[] _cameras;
    private CinemachineCamera _active;
    private bool _manualCamera;
    private string _lastAutoCamera = "NPC";
    private string _activeCameraName;
    private string _echoReturnCameraName;
    public PlayerController playerController;
    public DialogueRunner runner;
    private void Awake() {
        if (playerController == null)
            playerController = FindFirstObjectByType<PlayerController>();

        runner.onDialogueStart.AddListener(OnDialogueStarted);
        runner.onDialogueComplete.AddListener(OnDialogueFinished);
        runner.AddCommandHandler<string>("camera", SwitchCamera);
        runner.AddCommandHandler("camera_reset", ResetCamera);
        runner.AddCommandHandler<string>("quest_start", StartQuest);
        runner.AddCommandHandler<string>("set_next_node", SetNextNode);
    }

    private void StartQuest(string questName) 
    {
        QuestSystem.Instantiate(questName);
    }

    private void SetNextNode(string node)
    {
        PlayerEntity.Speaker.NodeName = node;
    }

    public void SwitchCamera(string cameraName) {
        if (string.Equals(cameraName, "auto", System.StringComparison.OrdinalIgnoreCase))
        {
            _manualCamera = false;
            SwitchCameraInternal(_lastAutoCamera);
            return;
        }

        _manualCamera = true;
        SwitchCameraInternal(cameraName);
    }

    /// <summary>Авто-камера диалога по говорящему; игнорируется после ручной команды camera до camera auto.</summary>
    public void ApplyAutoCamera(string cameraName) {
        if (_manualCamera) return;
        _lastAutoCamera = string.IsNullOrWhiteSpace(cameraName) ? "NPC" : cameraName;
        SwitchCameraInternal(_lastAutoCamera);
    }

    private void SwitchCameraInternal(string cameraName) {
        Cursor.lockState = CursorLockMode.None;

        if (_active != null) _active.Priority = 0;
        foreach (var camera in _cameras) {
            if (camera.cameraName == cameraName) {
                camera.virtualCamera.Priority = 10000;
                _active = camera.virtualCamera;
                _activeCameraName = cameraName;
                return;
            }
        }
        Debug.LogWarning($"Camera '{cameraName}' not found");
    }

    /// <summary>Камера эха выбранного варианта: показывает героя, не меняя режим ручной/авто-камеры.</summary>
    public void ApplyEchoCamera(string cameraName) {
        if (string.IsNullOrEmpty(cameraName)) return;
        if (_active != null && string.IsNullOrEmpty(_echoReturnCameraName))
            _echoReturnCameraName = _activeCameraName;
        SwitchCameraInternal(cameraName);
    }

    /// <summary>После эха возвращает камеру, заданную ручной командой camera (если она активна).</summary>
    public void EndEchoCamera() {
        if (_manualCamera && !string.IsNullOrEmpty(_echoReturnCameraName))
            SwitchCameraInternal(_echoReturnCameraName);
        _echoReturnCameraName = null;
    }

    private void OnDialogueStarted() {
        _manualCamera = false;
        _echoReturnCameraName = null;
        playerController.SetMovementEnabled(false);
        playerController.SetJumpEnabled(false);
        playerController.SetCrouchEnabled(false);
        InputManager.ToggleCursorState(false);
    }

    private void OnDialogueFinished() {
        playerController.SetMovementEnabled(true);
        playerController.SetJumpEnabled(true);
        playerController.SetCrouchEnabled(true);
        InputManager.ToggleCursorState(true);
    }

    public void ResetCamera() {
        _manualCamera = false;
        _echoReturnCameraName = null;
        _activeCameraName = null;
        if (_active != null) {
            _active.Priority = 0;
        }
        Cursor.lockState = CursorLockMode.Locked;
    }
}
