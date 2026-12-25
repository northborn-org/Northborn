using UnityEngine;
using UnityEngine.InputSystem;
using Yarn.Unity;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Презентер реплик: раскладка и печать (раздел 3), режимы и авто-камера (раздел 5).
    /// </summary>
    public class DialogueLinePresenter : DialoguePresenterBase
    {
        private const float CharsPerSecond = 45f;

        private DialogueRunner _runner;
        private DialogueWindowUI _window;
        private DialogueModeService _service;

        public void Initialize(DialogueRunner runner, DialogueWindowUI window, DialogueModeService service)
        {
            _runner = runner;
            _window = window;
            _service = service;
        }

        public override YarnTask OnDialogueStartedAsync()
        {
            if (_service != null) _service.BeginDialogue();
            return YarnTask.CompletedTask;
        }

        public override YarnTask OnDialogueCompleteAsync()
        {
            if (_service != null) _service.EndDialogue();
            if (_window != null) _window.HideAll();
            return YarnTask.CompletedTask;
        }

        public override async YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            if (_service != null) _service.BeginDialogue();

            string rawSpeaker = line.CharacterName;
            string displayName = string.Empty;
            string role = string.Empty;
            string cameraName = null;

            if (!string.IsNullOrWhiteSpace(rawSpeaker))
            {
                DialogueCharacterInfo info = DialogueCharacterRegistry.Find(rawSpeaker);
                if (info != null)
                {
                    displayName = info.Id == "player"
                        ? DialogueCharacterRegistry.GetPlayerName(_runner)
                        : info.DisplayName;
                    cameraName = info.CameraName;

                    if (info.Id != "player" && !string.IsNullOrWhiteSpace(info.Role) &&
                        !DialogueCharacterRegistry.WasMet(_runner, info.Id))
                    {
                        role = info.Role;
                        DialogueCharacterRegistry.MarkMet(_runner, info.Id);
                    }
                }
                else
                {
                    displayName = rawSpeaker;
                    cameraName = "NPC";
                }

                if (string.IsNullOrWhiteSpace(cameraName)) cameraName = "NPC";
            }

            if (cameraName != null && _service != null)
                _service.ApplyAutoCamera(cameraName);

            string text = line.TextWithoutCharacterName.Text ?? string.Empty;

            _window.ShowLine(displayName, role, text);
            _window.SetLastLine(displayName, role, text);
            _window.ShowNextIndicator(false);

            if (_service != null && _service.Mode == DialogueMode.Bark)
            {
                _window.SetTypedText(text);
                float hold = Mathf.Max(2f, 1.5f + 0.04f * text.Length);
                float elapsed = 0f;
                while (elapsed < hold && !token.IsNextContentRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    await YarnTask.Yield();
                }
                _window.HideLine();
                return;
            }

            _window.SetTypedText(string.Empty);
            int total = text.Length;
            int shown = 0;
            int lastShown = -1;
            float reveal = 0f;
            float pause = 0f;
            bool finished = total == 0;

            while (!token.IsNextContentRequested)
            {
                bool advance = AdvancePressed();

                if (!finished)
                {
                    if (token.IsHurryUpRequested || advance)
                    {
                        shown = total;
                        lastShown = shown;
                        _window.SetTypedText(text);
                        finished = true;
                    }
                    else if (pause > 0f)
                    {
                        pause -= Time.unscaledDeltaTime;
                    }
                    else
                    {
                        reveal += Time.unscaledDeltaTime * CharsPerSecond;
                        while (shown < total && reveal >= 1f)
                        {
                            char c = text[shown];
                            shown++;
                            reveal -= 1f;
                            float p = PauseAfter(c);
                            if (p > 0f)
                            {
                                pause = p;
                                break;
                            }
                        }
                        if (shown >= total) finished = true;
                        if (shown != lastShown)
                        {
                            lastShown = shown;
                            _window.SetTypedText(shown >= total ? text : text.Substring(0, shown));
                        }
                    }

                    _window.ShowNextIndicator(finished);
                }
                else
                {
                    _window.ShowNextIndicator(true);
                    if (advance) break;
                }

                await YarnTask.Yield();
            }

            _window.ShowNextIndicator(false);
            _window.HideLine();
        }

        private static float PauseAfter(char c)
        {
            switch (c)
            {
                case '…': return 0.4f;
                case '.': case '?': case '!': return 0.2f;
                case ',': case ';': case ':': return 0.1f;
                default: return 0f;
            }
        }

        private static bool AdvancePressed()
        {
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame) return true;

            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return false;
            return keyboard.spaceKey.wasPressedThisFrame
                || keyboard.enterKey.wasPressedThisFrame
                || keyboard.numpadEnterKey.wasPressedThisFrame;
        }
    }
}
