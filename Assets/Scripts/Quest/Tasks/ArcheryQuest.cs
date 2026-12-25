using TheNorth.Dialogue;
using TheNorth.GameEntities;
using TheNorth.Items;
using UnityEngine;
using Yarn.Unity;

public class ArcheryQuest : MonoBehaviour
{
    public DialogueRunner dialogueRunner;
    public InMemoryVariableStorage variableStorage;

    private int _hits;

    public void UpdateYarnStats(int currentHits)
    {
        var storage = FindObjectOfType<InMemoryVariableStorage>();
        if (storage != null)
        {
            storage.SetValue("$playerHits", currentHits);
            storage.SetValue("$playerName", "Игрок");
        }
    }
    public void RegisterHit()
    {
        _hits++;
        variableStorage.SetValue("$playerHits", _hits);
    }

    [YarnCommand("start_archery_event")]
    public void StartArchery()
    {
        _hits = 0;
        variableStorage.SetValue("$playerHits", 0);
        Debug.Log("Мини-игра началась!");
    }

    [YarnCommand("give_bow")]
    public void GiveBow()
    {
        PlayerEntity player = PlayerEntity.Instance;
        if (player == null)
        {
            Debug.LogError("[ArcheryQuest] give_bow: PlayerEntity не найден.", this);
            return;
        }

        DialogueItemDatabase itemDatabase = Resources.Load<DialogueItemDatabase>("DialogueItemDatabase");
        if (itemDatabase == null)
        {
            Debug.LogError("[ArcheryQuest] give_bow: DialogueItemDatabase не найден в Resources.", this);
            return;
        }

        if (itemDatabase.Find("item_weapon_bowfix") is not WeaponData bow)
        {
            Debug.LogError("[ArcheryQuest] give_bow: лук не найден в DialogueItemDatabase.", this);
            return;
        }

        if (!player.Inventory.TryGetItem(bow, out _))
            player.Inventory.AddItem(bow);

        player.Inventory.EquipPrimary(bow);
        player.ArmWeapon(true);
    }

    [YarnCommand("move_to_targets")]
    public void MoveToTargets()
    {
    }
}