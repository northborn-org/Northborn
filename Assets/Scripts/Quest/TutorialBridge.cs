using TheNorth.GameEntities;
using TheNorth.Items;
using TheNorth.Quest.Tasks;
using TheNorth.UI;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Quest
{
    public class TutorialBridge : MonoBehaviour
    {
        [Header("Ссылки")]
        [SerializeField] private Quest _tutorial;
        [SerializeField] private DialogueRunner _dialogueRunner;
        [SerializeField] private WeaponData[] _weapons;

        [Header("Подсказки")]
        [SerializeField] private RectTransform _hintHost;   // необязательно, если есть HintHost в сцене

        private QuestRunner _runner;
        private GameObject _hintInstance;
        private string _pendingNode;
        private bool _commandsRegistered;
        private bool _inlineTraining;
        private static bool s_inlineTraining;

        /// <summary>Сейчас идёт попытка, запущенная из Yarn командой start_training.</summary>
        public static bool InlineTrainingActive => s_inlineTraining;

        /// <summary>Текущий этап туториала (null, если квест не активен или задача не этап).</summary>
        public TutorialStageTask CurrentStage => _tutorial != null ? _tutorial.CurrentTask as TutorialStageTask : null;

        private void Awake()
        {
            _runner = GetComponent<QuestRunner>();

            if (_runner != null && _runner.Quest != null)
                _tutorial = _runner.Quest;

            if (_dialogueRunner == null)
                _dialogueRunner = FindFirstObjectByType<DialogueRunner>();

            if (_tutorial == null)
            {
                Debug.LogError("[Tutorial] не найден Quest: ни на QuestRunner, ни в инспекторе", this);
                return;
            }

            if (_tutorial.IsActive)
            {
                Debug.LogWarning($"[Tutorial] сбрасываю незавершённый квест (этап: {_tutorial.CurrentTask?.GetType().Name})", this);
                _tutorial.ResetQuest();
            }

            // Подписка до Start раннера: иначе Init() пройдёт мимо нас.
            _tutorial.TaskStarted += OnTaskStarted;
            _tutorial.QuestCompleted += OnTutorialCompleted;

            Debug.Log($"[Tutorial] Awake: quest={_tutorial.name}, runner={(_dialogueRunner != null ? _dialogueRunner.name : "NULL")}", this);
        }

        private void OnEnable()
        {
            if (_dialogueRunner == null) return;

            _dialogueRunner.onDialogueComplete.AddListener(OnDialogueComplete);
        }

        private void OnDisable()
        {
            _inlineTraining = false;
            s_inlineTraining = false;

            if (_dialogueRunner == null) return;

            _dialogueRunner.onDialogueComplete.RemoveListener(OnDialogueComplete);

            DestroyHint();

            if (!_commandsRegistered)
                return;

            _dialogueRunner.RemoveCommandHandler("stage_result");
            _dialogueRunner.RemoveCommandHandler("give_weapon");

            _commandsRegistered = false;
        }

        private void Start()
        {
            if (_tutorial == null || _dialogueRunner == null)
            {
                Debug.LogError("[Tutorial] не хватает ссылок — мост остаётся выключенным", this);
                enabled = false;
                return;
            }

            RegisterCommands();
        }

        private void OnDestroy()
        {
            if (_tutorial == null) return;

            _tutorial.TaskStarted -= OnTaskStarted;
            _tutorial.QuestCompleted -= OnTutorialCompleted;

            if (_tutorial.CurrentTask is TutorialStageTask stage)
                stage.RoundFinished -= OnRoundFinished;
        }

        private void Update()
        {
            bool dialogueRunning = _dialogueRunner != null && _dialogueRunner.IsDialogueRunning;
            if (dialogueRunning && !_inlineTraining) return;
            if (!_inlineTraining && !string.IsNullOrEmpty(_pendingNode)) return;

            _tutorial?.CurrentTask?.Tick(Time.deltaTime);
        }

        private void RegisterCommands()
        {
            if (_commandsRegistered) return;

            _dialogueRunner.AddCommandHandler<string>("stage_result", StageResult);
            _dialogueRunner.AddCommandHandler<string>("give_weapon", GiveWeapon);

            _commandsRegistered = true;
            Debug.Log("[Tutorial] команды зарегистрированы: stage_result, give_weapon", this);
        }

        private void OnTaskStarted(Task task)
        {
            if (task is not TutorialStageTask stage)
            {
                Debug.LogWarning($"[Tutorial] задача '{task?.name}' не является TutorialStageTask", this);
                return;
            }

            Debug.Log($"[Tutorial] старт этапа: {stage.GetType().Name}", this);

            stage.RoundFinished -= OnRoundFinished;
            stage.RoundFinished += OnRoundFinished;

            ShowHintFor(stage);

            Play(stage.IntroNode);
        }

        private void OnRoundFinished(TutorialStageTask stage, bool isWin)
        {
            Debug.Log($"[Tutorial] раунд '{stage.GetType().Name}': {(isWin ? "победа" : "поражение")}", this);

            if (_inlineTraining)
            {
                // Результат этого раунда обрабатывает Yarn-узел, вызвавший start_training.
                Debug.Log($"[Tutorial] раунд '{stage.GetType().Name}': результат обрабатывает Yarn (start_training).", this);
                return;
            }

            if (isWin)
            {
                if (string.IsNullOrEmpty(stage.WinNode))
                {
                    stage.CompleteTask();
                    return;
                }

                Play(stage.WinNode);
                return;
            }

            if (string.IsNullOrEmpty(stage.FailNode))
            {
                Debug.LogError($"[Tutorial] этап '{stage.GetType().Name}': раунд проигран, но не задан узел провала", this);
                return;
            }

            Play(stage.FailNode);
        }

        private void OnTutorialCompleted(Quest quest)
        {
            DestroyHint();

            _tutorial.TaskStarted -= OnTaskStarted;
            _tutorial.QuestCompleted -= OnTutorialCompleted;

            Debug.Log($"Туториал '{quest.name}' завершён.", this);
        }

        private void Play(string node)
        {
            if (string.IsNullOrEmpty(node)) return;

            if (_dialogueRunner.IsDialogueRunning)
            {
                _pendingNode = node;
                return;
            }

            _ = _dialogueRunner.StartDialogue(node);
        }

        private void OnDialogueComplete()
        {
            if (string.IsNullOrEmpty(_pendingNode)) return;

            var node = _pendingNode;
            _pendingNode = null;

            StartCoroutine(StartNextFrame(node));
        }

        private System.Collections.IEnumerator StartNextFrame(string node)
        {
            yield return null;

            if (!_dialogueRunner.IsDialogueRunning)
                _ = _dialogueRunner.StartDialogue(node);
        }

        // ------------------------------------------------------------- команды

        public void StageResult(string result)
        {
            Debug.Log($"[Tutorial] stage_result: {result}", this);

            if (_tutorial?.CurrentTask is not TutorialStageTask stage)
            {
                Debug.LogWarning("[Tutorial] stage_result: текущая задача — не этап туториала", this);
                return;
            }

            switch (result.ToLowerInvariant())
            {
                case "win":
                    stage.CompleteTask();
                    break;
                case "retry":
                    stage.Restart();
                    break;
                default:
                    Debug.LogWarning($"[Tutorial] stage_result: неизвестный результат '{result}'", this);
                    break;
            }
        }

        public void GiveWeapon(string kind)
        {
            var player = PlayerEntity.Instance;
            if (player == null)
            {
                Debug.LogError("[Tutorial] give_weapon: PlayerEntity не найден", this);
                return;
            }

            WeaponData weapon = null;
            foreach (var candidate in _weapons)
            {
                if (candidate != null &&
                    string.Equals(candidate.name, kind, System.StringComparison.OrdinalIgnoreCase))
                {
                    weapon = candidate;
                    break;
                }
            }

            if (weapon == null)
            {
                Debug.LogError($"[Tutorial] give_weapon: оружие '{kind}' не найдено в _weapons", this);
                return;
            }

            Debug.Log($"[Tutorial] give_weapon: выдаём '{weapon.name}' ({weapon.GetType().Name})", this);

            if (!player.Inventory.TryGetItem(weapon, out _))
                player.Inventory.AddItem(weapon);
        }

        private void ShowHintFor(TutorialStageTask stage)
        {
            ShowHint(stage != null ? stage.HintPrefab : null);
        }

        /// <summary>Показать подсказку через общий HintHost; предыдущая подсказка заменяется.</summary>
        public void ShowHint(GameObject hintPrefab)
        {
            DestroyHint();

            if (hintPrefab == null)
                return;

            var host = _hintHost != null
                ? _hintHost
                : HintHost.Instance != null ? HintHost.Instance.Root : null;

            if (host == null)
            {
                Debug.LogWarning("[Tutorial] нет HintHost в сцене — подсказка не показана", this);
                return;
            }

            _hintInstance = Instantiate(hintPrefab, host, false);

            if (_hintInstance.transform is RectTransform rect)
            {
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
            }
        }

        /// <summary>Скрыть текущую подсказку.</summary>
        public void HideHint() => DestroyHint();

        /// <summary>Начать попытку из Yarn: обычные result-узлы этапа не запускаются.</summary>
        public void BeginInlineTraining()
        {
            _inlineTraining = true;
            s_inlineTraining = true;
        }

        public void EndInlineTraining()
        {
            _inlineTraining = false;
            s_inlineTraining = false;
        }

        private void DestroyHint()
        {
            if (_hintInstance != null)
                Destroy(_hintInstance);

            _hintInstance = null;
        }
    }
}
