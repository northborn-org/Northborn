using UnityEngine;

namespace TheNorth.UI
{
    /// <summary>Точка, под которой создаются подсказки. Живёт в сцене, доступна статически.</summary>
    public class HintHost : MonoBehaviour
    {
        public static HintHost Instance { get; private set; }

        public RectTransform Root => (RectTransform)transform;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}