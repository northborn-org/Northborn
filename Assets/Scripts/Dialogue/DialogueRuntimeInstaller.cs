using System.Collections.Generic;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Автоматически подменяет штатные презентеры Yarn Spinner на наше окно диалога
    /// после загрузки сцены. Scene-файлы трогать не нужно.
    /// </summary>
    public static class DialogueRuntimeInstaller
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoInstall()
        {
            Install();
        }

        public static void Install()
        {
            DialogueRunner runner = Object.FindFirstObjectByType<DialogueRunner>();
            if (runner == null) return;
            if (Object.FindFirstObjectByType<DialogueWindowUI>() != null) return;

            var root = new GameObject("DialogueRuntime");
            DialogueWindowUI window = root.AddComponent<DialogueWindowUI>();
            DialogueManager dialogueManager = Object.FindFirstObjectByType<DialogueManager>();

            DialogueModeService service = root.AddComponent<DialogueModeService>();
            service.Initialize(window, dialogueManager);

            DialogueLinePresenter linePresenter = root.AddComponent<DialogueLinePresenter>();
            linePresenter.Initialize(runner, window, service);

            DialogueOptionsPresenter optionsPresenter = root.AddComponent<DialogueOptionsPresenter>();
            optionsPresenter.Initialize(runner, window, service);

            // Отключаем штатные презентеры Yarn Spinner (их UI и обработчик ввода).
            DialoguePresenterBase[] presenters = runner.GetComponentsInChildren<DialoguePresenterBase>(true);
            foreach (DialoguePresenterBase presenter in presenters)
            {
                if (presenter == null) continue;
                if (presenter is DialogueLinePresenter || presenter is DialogueOptionsPresenter) continue;
                if (presenter.gameObject == runner.gameObject) continue;
                presenter.gameObject.SetActive(false);
            }

            runner.DialoguePresenters = new List<DialoguePresenterBase> { linePresenter, optionsPresenter };

            DialogueCommands commands = root.AddComponent<DialogueCommands>();
            commands.Initialize(runner, service);

            runner.AddCommandHandler<string>("dialogue_mode", service.SetModeFromString);
            runner.AddCommandHandler<string>("controls", service.SetControlsFromString);

            Debug.Log("[Dialogue] Установлено Runtime-окно диалога (кастомные презентеры и раскладка).");
        }
    }
}
