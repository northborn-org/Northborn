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

        private QuestRunner InstantiateInternal(string name)
        {
            var questPrefab = Resources.Load<QuestRunner>($"Runners/{name}");
            var questRunner = Instantiate(questPrefab);

            questRunner.Quest.QuestCompleted += QuestCompleted;
            _quests.Add(name, questRunner.Quest);
            QuestAdded?.Invoke(questRunner.Quest);

            return questRunner;
        }

        public static QuestRunner Instantiate(string name)
        {
            if (Instance == null)
            {
                Debug.LogError("QuestSystem instance is not initialized.");
                return null;
            }
            if (Instance._quests.ContainsKey(name))
            {
                Debug.LogWarning($"Quest '{name}' already exists.");
                return null;
            }
            return Instance.InstantiateInternal(name);
        }

        private void Awake()
        {
            // TODO: Zenject
            Instance = this;

            _quests = new Dictionary<string, Quest>();
        }

        public Quest Find(string name)
        {
            _quests.TryGetValue(name, out var result); 
            return result;
        }

        private void OnQuestCompleted(Quest quest)
        {
            QuestCompleted?.Invoke(quest);

            QuestCompleted -= OnQuestCompleted;
            _quests.Remove(quest.name);
        }
    }
}
