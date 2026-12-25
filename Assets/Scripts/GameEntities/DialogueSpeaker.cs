using UnityEngine;
using TheNorth.Items;
using TheNorth.GameEntities;
using Yarn.Unity;

namespace TheNorth.Dialogue
{
    public class DialogueSpeaker : Interactable
    {
        [Header("DialogueSpeaker Settings")]
        private NPC _npc;
        private DialogueRunner _dialogueRunner;
        
        public string NodeName = "Start";

        protected override void Awake()
        {
            base.Awake();
            _npc = GetComponent<NPC>(); // Кэшируем ссылку на соседний скрипт NPC
            _dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        }

        public override void Interact(Interactor interactor)
        {
            PlayerEntity.Speaker = this; // Устанавливаем текущего спикера для игрока
            _dialogueRunner.StartDialogue(NodeName);
        }

        public override void ShowInfo()
        {
            return;
        }
    }
}