using UnityEditor;

namespace TheNorth.Assets.Editor
{
    internal class QuestAssetProcessor : AssetPostprocessor
    {
        private static void OnPostprocessAllAssets(string[] importedAssets, string[] deletedAssets, string[] movedAssets, string[] movedFromAssetPaths)
        {
            return;

            var shouldRefresh = false;

            foreach (var assetPath in importedAssets)
            {
                if (assetPath.EndsWith(".asset") && assetPath.Contains("/Quest/"))
                {
                    shouldRefresh = true;
                    break;
                }
            }

            if (!shouldRefresh)
            {
                foreach (var assetPath in deletedAssets)
                {
                    if (assetPath.Contains("/Quest/"))
                    {
                        shouldRefresh = true;
                        break;
                    }
                }
            }

            if (shouldRefresh && QuestEditor.Instance != null)
                QuestEditor.Instance.RefreshQuestList();
        }
    }
}
