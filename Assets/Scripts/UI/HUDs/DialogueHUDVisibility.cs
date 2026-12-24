using UnityEngine;
using Yarn.Unity;

namespace TheNorth.UI
{
    public class DialogueHUDVisibility : MonoBehaviour
    {
        [SerializeField] private DialogueRunner _dialogueRunner;
        [SerializeField] private CanvasGroup _hud;

        private void OnEnable()
        {
            _dialogueRunner.onDialogueStart.AddListener(HideHUD);
            _dialogueRunner.onDialogueComplete.AddListener(ShowHUD);

            SetVisibility(!_dialogueRunner.IsDialogueRunning);
        }

        private void OnDisable()
        {
            _dialogueRunner.onDialogueStart.RemoveListener(HideHUD);
            _dialogueRunner.onDialogueComplete.RemoveListener(ShowHUD);
        }

        private void HideHUD()
        {
            SetVisibility(false);
        }

        private void ShowHUD()
        {
            SetVisibility(true);
        }

        private void SetVisibility(bool visible)
        {
            _hud.alpha = visible ? 1f : 0f;
            _hud.interactable = visible;
            _hud.blocksRaycasts = visible;
        }
    }
}