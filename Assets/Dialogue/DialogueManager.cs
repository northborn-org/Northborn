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
        if (_active != null) _active.Priority = 0;
        foreach (var camera in _cameras) {
            if (camera.cameraName == cameraName) {
                camera.virtualCamera.Priority = 10000;
                _active = camera.virtualCamera;
                return;
            }
        }
        Debug.LogWarning($"Camera '{cameraName}' not found");
    }

    private void OnDialogueStarted() {
        playerController.SetMovementEnabled(false);
        playerController.SetJumpEnabled(false);
        playerController.SetCrouchEnabled(false);
        InputManager.ToggleCursorState(false);
    }

    private void OnDialogueFinished() {
        ResetCamera();
        playerController.SetMovementEnabled(true);
        playerController.SetJumpEnabled(true);
        playerController.SetCrouchEnabled(true);
        InputManager.ToggleCursorState(true);
    }

    public void ResetCamera() {
        if (_active != null) {
            _active.Priority = 0;
            _active = null;
        }
    }
}
