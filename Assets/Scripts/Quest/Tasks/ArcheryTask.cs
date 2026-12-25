using TheNorth.Attributes;
using TheNorth.GameEntities;
using TheNorth.Items;
using TheNorth.UI;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Quest.Tasks
{
    [TaskInfo]
    public class ArcheryCompetitionTask : TutorialStageTask
    {
        [Header("Сцена")]
        [SerializeField] private string _targetGroupId = "archery";

        [Header("Правила раунда")]
        [SerializeField] private string _variableName = "$bowpoints";
        [SerializeField, Min(1)] private int _shots = 3;
        [SerializeField] private int _winThreshold = 17;
        [SerializeField, Min(0f)] private float _roundEndDelay = 1.5f;

        [SerializeField] private ItemData _roundAmmo;
        [SerializeField, Min(1)] private int _minimumAmmo = 12;

        private TrainingTargets _targets;
        private VariableStorageBehaviour _storage;
        private PlayerEntity _player;
        private DialogueRunner _dialogueRunner;
        private TrainingScoreHUD _scoreHUD;

        private int _score;
        private int _shotsFired;
        private float _timeSinceShot;
        private bool _roundEnded;
        private int _scoredHits;

        protected override void Bind()
        {
            _score = 0;
            _shotsFired = 0;
            _timeSinceShot = 0f;
            _roundEnded = false;
            _scoredHits = 0;

            _targets = TrainingTargets.Get(_targetGroupId);
            if (_targets == null)
            {
                Debug.LogError($"ArcheryCompetitionTask: группа мишеней '{_targetGroupId}' не найдена.");
                return;
            }

            if (_targets.Count == 0)
            {
                Debug.LogWarning(
                    $"ArcheryCompetitionTask: в группе '{_targetGroupId}' нет ни одной TargetBoard — " +
                    "очки начисляться не будут. Добавьте TargetBoard на мишени.");
            }

            _storage = FindFirstObjectByType<VariableStorageBehaviour>();
            if (_storage == null)
                Debug.LogWarning("ArcheryCompetitionTask: хранилище переменных Yarn не найдено.");

            _player = PlayerEntity.Instance;
            if (_player == null)
            {
                Debug.LogError("ArcheryCompetitionTask: PlayerEntity.Instance == null.");
                return;
            }

            if (_roundAmmo != null)
            {
                var inventory = _player.Inventory;
                var amount = inventory.TryGetItem(_roundAmmo, out var stack) ? stack.Amount : 0;
                if (amount < _minimumAmmo)
                    inventory.AddItem(_roundAmmo, _minimumAmmo - amount);
            }

            _dialogueRunner = FindFirstObjectByType<DialogueRunner>();

            _targets.Scored += OnScored;
            _player.Attacked += OnPlayerAttacked;

            SetScoreVariable(0);

            _scoreHUD = FindFirstObjectByType<TrainingScoreHUD>();
            UpdateScoreHUD();
        }

        protected override void Unbind()
        {
            _scoreHUD?.Hide();

            if (_targets != null)
                _targets.Scored -= OnScored;

            if (_player != null)
                _player.Attacked -= OnPlayerAttacked;
        }

        public override void Tick(float deltaTime)
        {
            if (_roundEnded) return;

            // Раунд заканчивается, когда отстреляны все стрелы и последняя успела долететь.
            if (_shotsFired < _shots) return;

            _timeSinceShot += deltaTime;

            if (_timeSinceShot >= _roundEndDelay)
                EndRound();
        }

        private void OnPlayerAttacked()
        {
            if (_roundEnded) return;

            if (_dialogueRunner != null && _dialogueRunner.IsDialogueRunning) return;

            // Считаем только выстрелы из лука: на этапе у игрока может оказаться и меч.
            if (_player == null || _player.Weapon == null || _player.Weapon.WeaponData is not RangedData)
                return;

            _shotsFired++;
            _timeSinceShot = 0f;

            UpdateScoreHUD();
        }

        private void OnScored(int points)
        {
            if (_roundEnded) return;

            // Засчитываем ровно столько попаданий, сколько выстрелов/бросков в раунде.
            if (_scoredHits >= _shots) return;

            _scoredHits++;
            _score += points;
            SetScoreVariable(_score);

            UpdateScoreHUD();
        }

        private void EndRound()
        {
            if (_roundEnded) return;

            _scoreHUD?.Hide();

            _roundEnded = true;

            Debug.Log($"Лук: {_score} очков. Проходной балл: {_winThreshold}.");
            FinishRound(_score >= _winThreshold);
        }

        private void SetScoreVariable(int value)
        {
            _storage?.SetValue(_variableName, value);
        }

        private void UpdateScoreHUD()
        {
            _scoreHUD?.Show(
                "ТРЕНИРОВКА",
                _shotsFired,
                _shots,
                _scoredHits,
                _score,
                _winThreshold
            );
        }
    }
}