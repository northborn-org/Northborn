using TheNorth.Attributes;
using TheNorth.GameEntities;
using UnityEngine;

namespace TheNorth.Quest.Tasks
{
    [TaskInfo]
    public class TargetTask : Task
    {
        [SerializeField] private GameEntity[] _enemiesPrefab;
        [SerializeField] private Transform _transformPrefab;
        [SerializeField] private int _targetsKilled;

        public override void Init()
        {
            var transform = Instantiate(_transformPrefab);

            foreach (var enemyPrefab in _enemiesPrefab)
            {
                var enemy = Instantiate(enemyPrefab, transform);

                enemy.Died += OnTargetDied;
            }
        }

        private void OnTargetDied()
        {
            _targetsKilled++;

            if (_targetsKilled >= _enemiesPrefab.Length)
                TaskCompleted?.Invoke();

            Debug.Log("Quest completed!");
        }
    }
}