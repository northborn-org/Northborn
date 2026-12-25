#nullable enable

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Yarn.Unity;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Презентер вариантов ответа: раскладка и ввод из раздела 4,
    /// эхо выбранного варианта как реплика игрока.
    /// </summary>
    public class DialogueOptionsPresenter : DialoguePresenterBase
    {
        private const float InputGuardSeconds = 0.25f;

        private DialogueRunner _runner = null!;
        private DialogueWindowUI _window = null!;
        private DialogueModeService _service = null!;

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

        public override YarnTask RunLineAsync(LocalizedLine line, LineCancellationToken token)
        {
            return YarnTask.CompletedTask;
        }

        public override async YarnTask<DialogueOption?> RunOptionsAsync(DialogueOption[] dialogueOptions, LineCancellationToken token)
        {
            if (_service != null) _service.BeginDialogue();

            if (dialogueOptions == null || dialogueOptions.Length == 0)
                return await DialogueRunner.NoOptionSelected;

            if (_service != null && _service.Mode == DialogueMode.Map)
            {
                DialogueMapDatabase map = Resources.Load<DialogueMapDatabase>("DialogueMapDatabase");
                if (map != null)
                {
                    var markerOptionIndex = new List<int>();
                    List<DialogueMapMarkerData> markers =
                        BuildMapMarkers(dialogueOptions, map, _runner.VariableStorage, markerOptionIndex, out int exitIndex);
                    if (markers.Count > 0)
                        return await RunMapOptionsAsync(dialogueOptions, markers, markerOptionIndex, exitIndex, token);
                }
            }

            int count = Mathf.Min(dialogueOptions.Length, DialogueWindowUI.MaxOptions);
            var labels = new List<string>(count);
            for (int i = 0; i < count; i++)
                labels.Add(dialogueOptions[i].Line.TextWithoutCharacterName.Text);

            DialogueLineData last = _window.LastLine;
            _window.ShowOptions(labels, last.Name, last.Role, last.Text);

            int focus = 0;
            _window.SetOptionFocus(focus);
            DialogueOption? selected = null;
            float guardUntil = Time.unscaledTime + InputGuardSeconds;

            while (!token.IsNextContentRequested)
            {
                if (Time.unscaledTime >= guardUntil)
                {
                    Mouse mouse = Mouse.current;
                    Keyboard keyboard = Keyboard.current;
                    Vector2 mousePosition = mouse != null ? mouse.position.ReadValue() : Vector2.zero;

                    int hovered = _window.HitTestOption(mousePosition);
                    if (hovered >= 0 && hovered != focus)
                    {
                        focus = hovered;
                        _window.SetOptionFocus(focus);
                    }

                    if (keyboard != null)
                    {
                        if (keyboard.sKey.wasPressedThisFrame || keyboard.downArrowKey.wasPressedThisFrame)
                        {
                            focus = (focus + 1) % count;
                            _window.SetOptionFocus(focus);
                        }
                        if (keyboard.wKey.wasPressedThisFrame || keyboard.upArrowKey.wasPressedThisFrame)
                        {
                            focus = (focus - 1 + count) % count;
                            _window.SetOptionFocus(focus);
                        }
                    }

                    int picked = -1;
                    if (keyboard != null)
                    {
                        if (keyboard.digit1Key.wasPressedThisFrame) picked = 0;
                        else if (keyboard.digit2Key.wasPressedThisFrame) picked = 1;
                        else if (keyboard.digit3Key.wasPressedThisFrame) picked = 2;
                        else if (keyboard.digit4Key.wasPressedThisFrame) picked = 3;

                        if (keyboard.eKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame ||
                            keyboard.numpadEnterKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame)
                        {
                            picked = focus;
                        }
                    }

                    if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        int clicked = _window.HitTestOption(mousePosition);
                        if (clicked >= 0) picked = clicked;
                    }

                    if (picked >= 0 && picked < count)
                    {
                        selected = dialogueOptions[picked];
                        break;
                    }
                }

                await YarnTask.Yield();
            }

            _window.HideOptions();

            if (selected != null)
            {
                // Эхо выбранного варианта — реплика ГГ (раздел 4.2)
                string echoText = selected.Line.TextWithoutCharacterName.Text ?? string.Empty;
                string playerName = DialogueCharacterRegistry.GetPlayerName(_runner);
                if (_service != null) _service.ApplyEchoCamera("Player");
                _window.ShowLine(playerName, string.Empty, echoText);
                _window.SetLastLine(playerName, string.Empty, echoText);
                _window.SetTypedText(echoText);
                _window.ShowNextIndicator(false);

                float hold = Mathf.Max(2f, 1.5f + 0.04f * echoText.Length);
                float elapsed = 0f;
                while (elapsed < hold && !token.IsNextContentRequested)
                {
                    elapsed += Time.unscaledDeltaTime;
                    await YarnTask.Yield();
                }
                _window.HideLine();
                if (_service != null) _service.EndEchoCamera();
            }

            return selected;
        }

        private static List<DialogueMapMarkerData> BuildMapMarkers(
            DialogueOption[] dialogueOptions,
            DialogueMapDatabase map,
            VariableStorageBehaviour storage,
            List<int> markerOptionIndex,
            out int exitIndex)
        {
            var markers = new List<DialogueMapMarkerData>();
            exitIndex = -1;

            for (int i = 0; i < dialogueOptions.Length; i++)
            {
                string text = dialogueOptions[i].Line.TextWithoutCharacterName.Text ?? string.Empty;
                DialogueMapDatabase.Village village = map.FindByOptionText(text);
                if (village == null)
                {
                    // Вариант без деревни — выход с карты («Достаточно» / «Хватит вопросов»).
                    if (exitIndex < 0) exitIndex = i;
                    continue;
                }

                bool read = false;
                if (storage != null && !string.IsNullOrWhiteSpace(village.ReadVariable))
                    storage.TryGetValue<bool>(village.ReadVariable, out read);

                markers.Add(new DialogueMapMarkerData
                {
                    Id = village.Id,
                    Label = village.DisplayName,
                    Position = village.Position,
                    Read = read
                });
                markerOptionIndex.Add(i);
            }

            return markers;
        }

        private async YarnTask<DialogueOption?> RunMapOptionsAsync(
            DialogueOption[] dialogueOptions,
            List<DialogueMapMarkerData> markers,
            List<int> markerOptionIndex,
            int exitIndex,
            LineCancellationToken token)
        {
            _window.ShowMapOptions(markers, exitIndex >= 0 ? "Достаточно" : string.Empty);

            int focus = -1;
            bool exitFocused = false;
            DialogueOption? selected = null;
            float guardUntil = Time.unscaledTime + InputGuardSeconds;

            while (!token.IsNextContentRequested)
            {
                if (Time.unscaledTime >= guardUntil)
                {
                    Mouse mouse = Mouse.current;
                    Keyboard keyboard = Keyboard.current;
                    Vector2 mousePosition = mouse != null ? mouse.position.ReadValue() : Vector2.zero;

                    int hovered = _window.HitTestMapMarker(mousePosition);
                    bool hoverExit = hovered < 0 && exitIndex >= 0 && _window.HitTestMapExit(mousePosition);

                    if (hovered != focus || hoverExit != exitFocused)
                    {
                        focus = hovered;
                        exitFocused = hoverExit;
                        _window.SetMapFocus(focus, exitFocused);
                    }

                    int picked = -1;

                    if (mouse != null && mouse.leftButton.wasPressedThisFrame)
                    {
                        if (hovered >= 0 && hovered < markerOptionIndex.Count)
                            picked = markerOptionIndex[hovered];
                        else if (hoverExit)
                            picked = exitIndex;
                    }

                    if (keyboard != null && picked < 0)
                    {
                        if (keyboard.digit1Key.wasPressedThisFrame && markerOptionIndex.Count > 0) picked = markerOptionIndex[0];
                        else if (keyboard.digit2Key.wasPressedThisFrame && markerOptionIndex.Count > 1) picked = markerOptionIndex[1];
                        else if (keyboard.digit3Key.wasPressedThisFrame && markerOptionIndex.Count > 2) picked = markerOptionIndex[2];
                        else if (keyboard.digit4Key.wasPressedThisFrame && markerOptionIndex.Count > 3) picked = markerOptionIndex[3];
                        else if (keyboard.digit5Key.wasPressedThisFrame && markerOptionIndex.Count > 4) picked = markerOptionIndex[4];

                        if (keyboard.escapeKey.wasPressedThisFrame && exitIndex >= 0)
                            picked = exitIndex;
                    }

                    if (picked >= 0 && picked < dialogueOptions.Length)
                    {
                        selected = dialogueOptions[picked];
                        break;
                    }
                }

                await YarnTask.Yield();
            }

            _window.HideMapOptions();
            return selected;
        }
    }
}
