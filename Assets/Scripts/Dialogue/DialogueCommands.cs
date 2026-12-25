using System;
using System.Collections;
using TheNorth.GameEntities;
using TheNorth.Items;
using TheNorth.Quest;
using TheNorth.Quest.Tasks;
using TheNorth.UI;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Dialogue
{
    /// <summary>
    /// Yarn-команды диалоговой системы: give_item, anim, npc_state, hint,
    /// sit_player, open_map/close_map, start_training.
    /// </summary>
    public class DialogueCommands : MonoBehaviour
    {
        private const string ItemDatabaseResource = "DialogueItemDatabase";
        private const string HintCatalogResource = "DialogueHintCatalog";

        private DialogueRunner _runner;
        private DialogueModeService _service;
        private DialogueItemDatabase _itemDatabase;
        private DialogueHintCatalog _hintCatalog;
        private TutorialBridge _bridge;

        private bool _seated;
        private Vector3 _seatReturnPosition;
        private Quaternion _seatReturnRotation;
        private GameObject _ownHint;
        private string _shownHintId;

        public void Initialize(DialogueRunner runner, DialogueModeService service)
        {
            _runner = runner;
            _service = service;

            _itemDatabase = Resources.Load<DialogueItemDatabase>(ItemDatabaseResource);
            _hintCatalog = Resources.Load<DialogueHintCatalog>(HintCatalogResource);

            runner.AddCommandHandler<string, int>("give_item", GiveItem);
            runner.AddCommandHandler<string, string>("npc_state", NpcState);
            runner.AddCommandHandler<string, string>("hint", Hint);
            runner.AddCommandHandler<string, string, string>("anim", Anim);
            runner.AddCommandHandler<string>("sit_player", SitPlayer);
            runner.AddCommandHandler("open_map", OpenMap);
            runner.AddCommandHandler("close_map", CloseMap);
            runner.AddCommandHandler<string>("start_training", StartTraining);

            runner.onDialogueComplete.AddListener(OnDialogueComplete);
        }

        private void OnDestroy()
        {
            if (_runner != null) _runner.onDialogueComplete.RemoveListener(OnDialogueComplete);
            if (_ownHint != null) Destroy(_ownHint);
        }

        // ------------------------------------------------------------- give_item

        private void GiveItem(string itemId, int amount = 1)
        {
            PlayerEntity player = PlayerEntity.Instance;
            if (player == null)
            {
                Debug.LogError("[Dialogue] give_item: PlayerEntity.Instance == null.");
                return;
            }

            if (_itemDatabase == null) _itemDatabase = Resources.Load<DialogueItemDatabase>(ItemDatabaseResource);
            ItemData item = _itemDatabase != null ? _itemDatabase.Find(itemId) : null;
            if (item == null)
            {
                Debug.LogError($"[Dialogue] give_item: предмет '{itemId}' не найден. " +
                               "Добавьте его в Resources/DialogueItemDatabase (поиск по IdName, имени или имени ассета).");
                return;
            }

            int count = Mathf.Max(1, amount);
            player.Inventory.AddItem(item, count);

            string label = string.IsNullOrWhiteSpace(item.Name) ? item.name : item.Name;
            Debug.Log($"[Dialogue] give_item: выдан '{label}' x{count}.");
        }

        // ------------------------------------------------------------- npc_state

        private void NpcState(string id, string state)
        {
            TrainingOpponent opponent = FindOpponent(id);
            if (opponent == null)
            {
                Debug.LogWarning($"[Dialogue] npc_state: TrainingOpponent с id '{id}' не найден.");
                return;
            }

            switch ((state ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "hostile":
                    opponent.SetAggressive(true);
                    break;
                case "peaceful":
                    opponent.SetAggressive(false);
                    break;
                default:
                    Debug.LogWarning($"[Dialogue] npc_state: неизвестное состояние '{state}' (ожидается peaceful или hostile).");
                    return;
            }

            Debug.Log($"[Dialogue] npc_state: '{id}' -> {state.Trim().ToLowerInvariant()}.");
        }

        private static TrainingOpponent FindOpponent(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            string key = id.Trim().ToLowerInvariant();

            switch (key)
            {
                case "raven":
                case "рейвен":
                case "рейвнир":
                case "reivnir":
                    key = "reivnir";
                    break;
            }

            return TrainingOpponent.Get(key);
        }

        // ------------------------------------------------------------- anim

        private IEnumerator Anim(string id, string emote, string wait = null)
        {
            if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(emote))
                yield break;

            Animator animator = FindAnimator(id);
            if (animator == null)
            {
                Debug.LogWarning($"[Dialogue] anim: NPC '{id}' не найден (DialogueActor, TrainingOpponent, " +
                                 "NpcPathWalker, DialogueSpeaker или объект с именем id).");
                yield break;
            }

            emote = emote.Trim();
            int emoteHash = Animator.StringToHash(emote);
            bool started = false;

            foreach (AnimatorControllerParameter parameter in animator.parameters)
            {
                if (!string.Equals(parameter.name, emote, StringComparison.OrdinalIgnoreCase)) continue;
                if (parameter.type == AnimatorControllerParameterType.Trigger)
                {
                    animator.SetTrigger(emoteHash);
                    started = true;
                    break;
                }
            }

            if (!started && animator.HasState(0, emoteHash))
            {
                animator.CrossFadeInFixedTime(emoteHash, 0.1f, 0);
                started = true;
            }

            if (!started)
            {
                Debug.LogWarning($"[Dialogue] anim: у '{id}' нет триггера или состояния '{emote}' в Animator.");
                yield break;
            }

            Debug.Log($"[Dialogue] anim: '{id}' -> '{emote}'.");

            if (string.IsNullOrWhiteSpace(wait))
                yield break;

            // Ждём завершения жеста: пока текущее состояние не закончится или не сменится (с таймаутом).
            yield return null;
            AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
            int startedStateHash = info.shortNameHash;
            float deadline = Time.unscaledTime + 6f;

            while (animator != null && Time.unscaledTime < deadline)
            {
                info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.loop) break;
                if (info.shortNameHash != startedStateHash || info.normalizedTime >= 1f) break;
                yield return null;
            }
        }

        private static Animator FindAnimator(string id)
        {
            string key = id.Trim();

            DialogueActor actor = DialogueActor.Get(key);
            if (actor != null && actor.Animator != null) return actor.Animator;

            TrainingOpponent opponent = FindOpponent(key);
            if (opponent != null)
            {
                Animator animator = opponent.GetComponentInChildren<Animator>(true);
                if (animator != null) return animator;
            }

            NpcPathWalker walker = NpcPathWalker.Get(key.ToLowerInvariant());
            if (walker != null)
            {
                Animator animator = walker.GetComponentInChildren<Animator>(true);
                if (animator != null) return animator;
            }

            DialogueSpeaker[] speakers = FindObjectsByType<DialogueSpeaker>(
                FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (DialogueSpeaker speaker in speakers)
            {
                if (speaker == null) continue;
                if (!string.Equals(speaker.name, key, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(speaker.NodeName, key, StringComparison.OrdinalIgnoreCase))
                    continue;

                Animator animator = speaker.GetComponentInChildren<Animator>(true);
                if (animator != null) return animator;
            }

            GameObject named = GameObject.Find(key);
            return named != null ? named.GetComponentInChildren<Animator>(true) : null;
        }

        // ------------------------------------------------------------- hint

        private void Hint(string action, string id = null)
        {
            switch ((action ?? string.Empty).Trim().ToLowerInvariant())
            {
                case "show":
                    ShowHint(id);
                    break;
                case "hide":
                    HideHint(id);
                    break;
                default:
                    Debug.LogWarning($"[Dialogue] hint: неизвестное действие '{action}' (ожидается show или hide).");
                    break;
            }
        }

        private void ShowHint(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
            {
                Debug.LogWarning("[Dialogue] hint show: не указан id подсказки (например, bow_shoot).");
                return;
            }

            if (_hintCatalog == null) _hintCatalog = Resources.Load<DialogueHintCatalog>(HintCatalogResource);
            GameObject prefab = _hintCatalog != null ? _hintCatalog.Find(id) : null;
            if (prefab == null)
            {
                Debug.LogWarning($"[Dialogue] hint show: подсказка '{id}' не найдена в Resources/DialogueHintCatalog.");
                return;
            }

            _shownHintId = id.Trim();

            if (_bridge == null) _bridge = FindFirstObjectByType<TutorialBridge>(FindObjectsInactive.Include);
            if (_bridge != null)
            {
                _bridge.ShowHint(prefab);
                return;
            }

            if (HintHost.Instance == null)
            {
                Debug.LogWarning("[Dialogue] hint show: нет HintHost в сцене.");
                return;
            }

            DestroyOwnHint();
            _ownHint = Instantiate(prefab, HintHost.Instance.Root, false);
            if (_ownHint.transform is RectTransform rect)
            {
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one;
            }
        }

        private void HideHint(string id)
        {
            if (!string.IsNullOrWhiteSpace(id) &&
                !string.Equals(id.Trim(), _shownHintId, StringComparison.OrdinalIgnoreCase))
                return;

            if (_bridge != null)
            {
                _bridge.HideHint();
            }
            else
            {
                DestroyOwnHint();
            }

            _shownHintId = null;
        }

        private void DestroyOwnHint()
        {
            if (_ownHint == null) return;
            Destroy(_ownHint);
            _ownHint = null;
        }

        // ------------------------------------------------------------- sit_player

        private void SitPlayer(string seatId)
        {
            PlayerEntity player = PlayerEntity.Instance;
            if (player == null)
            {
                Debug.LogError("[Dialogue] sit_player: PlayerEntity.Instance == null.");
                return;
            }

            DialogueSeat seat = DialogueSeat.Get(seatId);
            if (seat == null)
            {
                Debug.LogWarning($"[Dialogue] sit_player: место '{seatId}' не найдено " +
                                 "(нужен объект с компонентом DialogueSeat и тем же id в сцене).");
                return;
            }

            if (_seated) return;

            _seatReturnPosition = player.transform.position;
            _seatReturnRotation = player.transform.rotation;
            _seated = true;

            TeleportPlayer(player, seat.transform.position, seat.transform.rotation);
            Debug.Log($"[Dialogue] sit_player: игрок посажен на '{seatId}'.");
        }

        private void OnDialogueComplete()
        {
            if (_seated)
            {
                PlayerEntity player = PlayerEntity.Instance;
                if (player != null) TeleportPlayer(player, _seatReturnPosition, _seatReturnRotation);
                _seated = false;
            }

            DestroyOwnHint();
            _shownHintId = null;
        }

        private static void TeleportPlayer(PlayerEntity player, Vector3 position, Quaternion rotation)
        {
            CharacterController controller = player.GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            player.transform.SetPositionAndRotation(position, rotation);
            if (controller != null) controller.enabled = true;
        }

        // ------------------------------------------------------------- map

        private void OpenMap()
        {
            if (_service != null) _service.SetMode(DialogueMode.Map);
            Debug.Log("[Dialogue] open_map: открыт экран карты.");
        }

        private void CloseMap()
        {
            if (_service != null) _service.SetMode(DialogueMode.Conversation);
        }

        // ------------------------------------------------------------- start_training

        private async YarnTask StartTraining(string kind)
        {
            string normalized = (kind ?? string.Empty).Trim().ToLowerInvariant();
            string expectedIntro = normalized switch
            {
                "bow" => "Bow_Intro",
                "sword" => "Sword_Intro",
                "axe_throw" => "Axe_Intro",
                "axe_duel" => "AxeDuel_Intro",
                _ => null
            };

            if (expectedIntro == null)
            {
                Debug.LogError($"[Dialogue] start_training: неизвестный вид '{kind}' " +
                               "(ожидается bow, sword, axe_throw или axe_duel).");
                return;
            }

            if (_bridge == null) _bridge = FindFirstObjectByType<TutorialBridge>(FindObjectsInactive.Include);
            TutorialStageTask stage = _bridge != null ? _bridge.CurrentStage : null;
            if (stage == null)
            {
                Debug.LogError("[Dialogue] start_training: активный этап туториала не найден.");
                return;
            }

            if (!string.Equals(stage.IntroNode, expectedIntro, StringComparison.OrdinalIgnoreCase))
            {
                Debug.LogError($"[Dialogue] start_training '{kind}': текущий этап — '{stage.IntroNode}', " +
                               $"ожидался '{expectedIntro}'. Команда может запускать только активный этап.");
                return;
            }

            bool finished = false;
            void OnRoundFinished(TutorialStageTask finishedStage, bool win)
            {
                if (finishedStage == stage) finished = true;
            }

            DialogueMode previousMode = _service != null ? _service.Mode : DialogueMode.Conversation;

            stage.RoundFinished += OnRoundFinished;
            _bridge.BeginInlineTraining();
            if (_service != null) _service.SetMode(DialogueMode.Bark);

            while (!finished && _runner != null && _runner.IsDialogueRunning)
                await YarnTask.Yield();

            stage.RoundFinished -= OnRoundFinished;
            _bridge.EndInlineTraining();
            if (_service != null) _service.SetMode(previousMode);

            if (!finished)
            {
                Debug.LogWarning("[Dialogue] start_training: диалог остановлен до завершения попытки.");
                return;
            }

            WriteTrainingResultVariables(normalized);
            Debug.Log($"[Dialogue] start_training '{normalized}': попытка завершена.");
        }

        private void WriteTrainingResultVariables(string kind)
        {
            if (_runner == null || _runner.VariableStorage == null) return;
            VariableStorageBehaviour storage = _runner.VariableStorage;

            switch (kind)
            {
                case "bow":
                    if (storage.TryGetValue<int>("$bowpoints", out int bowScore))
                        storage.SetValue("$bow_score", bowScore);
                    break;
                case "axe_throw":
                    if (storage.TryGetValue<int>("$axepoints", out int axeScore))
                        storage.SetValue("$axe_throw_score", axeScore);
                    break;
                case "axe_duel":
                    if (storage.TryGetValue<string>("$axe_result", out string axeResult))
                        storage.SetValue("$axe_duel_result", axeResult);
                    break;
            }
        }
    }
}
