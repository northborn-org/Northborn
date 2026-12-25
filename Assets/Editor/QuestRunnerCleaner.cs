using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace TheNorth.Assets.Editor
{
#if UNITY_EDITOR
    [InitializeOnLoad]
    internal class QuestRunnerCleaner
    {
        static QuestRunnerCleaner()
        {
#pragma warning disable UDR0005 // Domain Reload Analyzer
            EditorApplication.playModeStateChanged += (state) => {
                if (SceneManager.GetActiveScene().name != "MainScene")
                    return;

                var scene = SceneManager.GetSceneByName("MainSceneQuest");
                if (state == PlayModeStateChange.ExitingEditMode && scene.isLoaded)
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
                else if (state == PlayModeStateChange.EnteredEditMode && !scene.isLoaded)
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/main-develop/MainSceneQuest.unity", OpenSceneMode.Additive);
                }
            };
#pragma warning restore UDR0005 // Domain Reload Analyzer
        }
    }
#endif
}
