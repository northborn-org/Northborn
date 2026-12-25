using System;
using System.Collections.Generic;
using Yarn.Unity;

namespace TheNorth.Dialogue
{
    public class DialogueCharacterInfo
    {
        public string Id;
        public string DisplayName;
        public string Role;
        public string CameraName;
    }

    /// <summary>
    /// Реестр персонажей для таблички имени (раздел 3.4):
    /// в Yarn говорящий может быть записан кириллицей, на экран выводится имя из реестра.
    /// </summary>
    public static class DialogueCharacterRegistry
    {
        private static readonly Dictionary<string, DialogueCharacterInfo> s_characters =
            new Dictionary<string, DialogueCharacterInfo>(StringComparer.OrdinalIgnoreCase);

        static DialogueCharacterRegistry()
        {
            Add("reivnir", "Рейвнир", "", "Reivnir", "РЕЙВНИР", "Рейвнир", "Рейвнир");
            Add("soren", "Сорен", "правая рука", "NPC", "СОРЕН", "Сорен");
            Add("thorgnir", "Торгнир", "войско", "NPC", "ТОРГНИР", "Торгнир");
            Add("gutrun", "Гутрун", "мудрец", "NPC", "ГУТРУН", "Гутрун");
            Add("karita", "Кэрита", "провизия", "NPC", "КЭРИТА", "Кэрита");
            Add("raven", "Рейвен", "", "Reivnir", "РЕЙВЕН", "Рейвен");
            Add("alsvart", "Альсварт", "", "NPC", "АЛЬСВАРТ", "Альсварт");
            Add("player", "Игрок", "", "Player", "ИГРОК", "Игрок");
        }

        private static void Add(string id, string displayName, string role, string cameraName, params string[] aliases)
        {
            var info = new DialogueCharacterInfo
            {
                Id = id,
                DisplayName = displayName,
                Role = role,
                CameraName = cameraName
            };
            s_characters[id] = info;
            s_characters[displayName] = info;
            foreach (string alias in aliases) s_characters[alias] = info;
        }

        public static DialogueCharacterInfo Find(string speaker)
        {
            if (string.IsNullOrWhiteSpace(speaker)) return null;
            return s_characters.TryGetValue(speaker.Trim(), out DialogueCharacterInfo info) ? info : null;
        }

        public static string GetPlayerName(DialogueRunner runner)
        {
            if (runner != null && runner.VariableStorage != null)
            {
                if (runner.VariableStorage.TryGetValue<string>("$playerName", out string value) &&
                    !string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }
            return "Игрок";
        }

        public static bool WasMet(DialogueRunner runner, string id)
        {
            if (runner == null || runner.VariableStorage == null) return false;
            return runner.VariableStorage.TryGetValue<bool>("$met_" + id, out bool met) && met;
        }

        public static void MarkMet(DialogueRunner runner, string id)
        {
            if (runner == null || runner.VariableStorage == null) return;
            runner.VariableStorage.SetValue("$met_" + id, true);
        }
    }
}
