using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheNorth.Quest
{
    public class QuestSystem : MonoBehaviour
    {
        private Dictionary<string, Quest> _quests;

        public static QuestSystem Instance { get; private set; }

        public Action<Quest> QuestAdded;
        public Action<Quest> QuestCompleted;

        private void Awake()
        {
            Instance = this;
            _quests = new Dictionary<string, Quest>();
        }

        public static QuestRunner Instantiate(string name)
        {
            if (Instance == null)
            {
                Debug.LogError("QuestSystem instance is not initialized.");
                return null;
            }

            if (Instance._quests.TryGetValue(name, out var existing))
            {
                if (existing != null && existing.IsActive)
                {
                    Debug.LogWarning($"Quest '{name}' already exists.");
                    return null;
                }

                // Квест уже завершён — разрешаем запустить заново (ретрай, повторное прохождение).
                Instance._quests.Remove(name);
            }

            return Instance.InstantiateInternal(name);
        }

        private QuestRunner InstantiateInternal(string name)
        {
            var questPrefab = Resources.Load<QuestRunner>($"Runners/{name}");
            if (questPrefab == null)
            {
                Debug.LogError($"QuestRunner 'Resources/Runners/{name}' не найден.");
                return null;
            }

            var questRunner = Instantiate(questPrefab);
            var quest = questRunner.Quest;

            if (quest == null)
            {
                Debug.LogError($"У раннера '{name}' не назначен Quest.");
                Destroy(questRunner.gameObject);
                return null;
            }

            quest.QuestCompleted += OnQuestCompleted;
            _quests[name] = quest;
            QuestAdded?.Invoke(quest);

            return questRunner;
        }

        private void OnQuestCompleted(Quest quest)
        {
            QuestCompleted?.Invoke(quest);

            string keyToRemove = null;
            foreach (var pair in _quests)
            {
                if (pair.Value == quest)
                {
                    keyToRemove = pair.Key;
                    break;
                }
            }

            if (keyToRemove != null)
                _quests.Remove(keyToRemove);
        }

        public Quest Find(string name)
        {
            _quests.TryGetValue(name, out var result);
            return result;
        }
    }
}