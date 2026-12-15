using TheNorth.Assets.Scripts.GameEntities;
using TheNorth.Attributes;
using TheNorth.GameEntities;
using TheNorth.Quest.Tasks;
using UnityEngine;
using Yarn.Unity;

namespace TheNorth.Assets.Scripts.Quest.Tasks
{
    [TaskInfo]
    public class ArcheryCompetitionTask : Task
    {
        [Header("Yarn Integration")]
        [SerializeField] private string _variableName;

        [SerializeField] private int _targetsCount;

        private int _currentHits;
        private VariableStorageBehaviour _variableStorage;

        public override void Init()
        {
            _variableStorage = FindAnyObjectByType<VariableStorageBehaviour>();
            _currentHits = 0;
            UpdateYarnVariable(0);

            var targets = FindObjectsByType<AimEntity>(FindObjectsSortMode.None);
            _targetsCount = targets.Length * 11;

            foreach (var target in targets)
                target.Died += OnTargetHit;
        }

        private void OnTargetHit()
        {
            _currentHits += 11;
            UpdateYarnVariable(_currentHits);

            Debug.Log($"Текущие очки за попадание: {_currentHits}");

            if (_currentHits >= _targetsCount)
                TaskCompleted?.Invoke();
        }

        private void UpdateYarnVariable(float value)
        {
            _variableStorage?.SetValue(_variableName, value);
        }
    }
}