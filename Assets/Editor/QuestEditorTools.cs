using System.IO;
using UnityEditor;
using UnityEngine;

namespace TheNorth.Assets.Editor
{
    internal class QuestEditorTools
    {
        private const string DEFAULT_FOLDER = "Assets/Resources/Runners";

        [MenuItem("GameObject/Create Quest Runner", false, 0)]
        private static void CreateQuestRunner(MenuCommand menuCommand)
        {
            if (!AssetDatabase.IsValidFolder(DEFAULT_FOLDER))
            {
                Directory.CreateDirectory(DEFAULT_FOLDER);
                AssetDatabase.Refresh();
            }

            var path = EditorUtility.SaveFilePanelInProject(
                "Create Quest Runner",
                "NewQuestRunner",
                "prefab",
                "Хер те, пиши название",
                DEFAULT_FOLDER
            );

            if (string.IsNullOrEmpty(path)) 
                return;

            // 2. Проверяем, существует ли уже префаб по этому пути (вдруг выбрали существующий файл для перезаписи)
            var existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject instance;

            if (existingPrefab != null)
            {
                // Если префаб уже есть, просто вытягиваем его копию на сцену
                instance = (GameObject)PrefabUtility.InstantiatePrefab(existingPrefab);
                Debug.Log($"<color=yellow>Создан экземпляр существующего префаба: {path}</color>");
            }
            else
            {
                var objectName = Path.GetFileNameWithoutExtension(path);
                var tempGo = new GameObject(objectName);
                GameObjectUtility.SetParentAndAlign(tempGo, menuCommand.context as GameObject);

                tempGo.AddComponent<Quest.QuestRunner>();
                instance = PrefabUtility.SaveAsPrefabAssetAndConnect(tempGo, path, InteractionMode.AutomatedAction);

                Debug.Log($"<color=green>Новый префаб создан и сохранен: {path}</color>");
            }

            if (instance != null)
            {
                Undo.RegisterCreatedObjectUndo(instance, "Create " + instance.name);
                Selection.activeObject = instance;
            }
        }
    }
}
