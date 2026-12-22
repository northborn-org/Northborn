using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheNorth.UI
{
    public sealed class NorthbornMainMenu : MonoBehaviour
    {
        private const string WidthKey = "Northborn.Display.Width";
        private const string HeightKey = "Northborn.Display.Height";
        private const string FullscreenKey = "Northborn.Display.Fullscreen";

#if UNITY_EDITOR
        [SerializeField] private UnityEditor.SceneAsset newGameScene;
        internal string NewGameScenePath => UnityEditor.AssetDatabase.GetAssetPath(newGameScene);
#else
        private string NewGameScenePath => builtScenePath;
#endif
        [SerializeField, HideInInspector] private string builtScenePath;
        [SerializeField] private GameAudioSettings audioSettings;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioSource ambiencePreview;
        [SerializeField] private AudioSource sfxPreview;
        [SerializeField] private Slider master;
        [SerializeField] private Slider music;
        [SerializeField] private Slider ambience;
        [SerializeField] private Slider sfx;
        [SerializeField] private Toggle fullscreen;
        [SerializeField] private Text resolutionLabel;
        [SerializeField] private Text loadError;
        [SerializeField] private CanvasGroup menu;
        [SerializeField] private CanvasGroup settings;
        [SerializeField] private CanvasGroup curtain;
        [SerializeField] private Button newGameButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private RectTransform illustration;
        [SerializeField, Min(5f)] private float backgroundPeriod = 32f;
        [SerializeField, Min(0f)] private float loadFadeSeconds = 0.65f;

        private List<Vector2Int> resolutions;
        private int resolutionIndex;
        private Coroutine panelTransition;
        private Coroutine startupFade;
        private bool settingsOpen;
        private bool loading;
        private float ambiencePreviewUntil;
        private float sfxPreviewUntil;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            LoadDisplayOptions();
            BindVolume(master, GameAudioSettings.Channel.Master);
            BindVolume(music, GameAudioSettings.Channel.Music);
            BindVolume(ambience, GameAudioSettings.Channel.Ambience);
            BindVolume(sfx, GameAudioSettings.Channel.Sfx);
            ambience.onValueChanged.AddListener(_ => Preview(ambiencePreview, ref ambiencePreviewUntil));
            sfx.onValueChanged.AddListener(_ => Preview(sfxPreview, ref sfxPreviewUntil));
            if (musicSource != null && musicSource.clip != null && !musicSource.isPlaying)
                musicSource.Play();
            newGameButton.Select();
            curtain.alpha = 1f;
            startupFade = StartCoroutine(FadeCurtain(0f, 0.85f));
        }

        private void Update()
        {
            StopExpiredPreview(ambiencePreview, ambiencePreviewUntil);
            StopExpiredPreview(sfxPreview, sfxPreviewUntil);

            float phase = Time.unscaledTime * 2f * Mathf.PI / backgroundPeriod;
            float zoom = 1.04f + 0.018f * Mathf.Sin(phase);
            illustration.localScale = new Vector3(zoom, zoom, 1f);
            illustration.anchoredPosition = new Vector2(
                Mathf.Cos(phase) * illustration.rect.width * 0.004f,
                Mathf.Sin(phase) * illustration.rect.height * 0.004f);

            if (!loading && settingsOpen && (Keyboard.current?.escapeKey.wasPressedThisFrame == true ||
                                            Gamepad.current?.buttonEast.wasPressedThisFrame == true))
                CloseSettings();
        }

        public void OpenSettings()
        {
            RefreshDisplaySelection();
            ShowSettings(true);
        }

        public void CloseSettings()
        {
            PlayerPrefs.Save();
            ShowSettings(false);
        }

        public void ChangeResolution(int direction)
        {
            resolutionIndex = (resolutionIndex + direction + resolutions.Count) % resolutions.Count;
            UpdateResolutionLabel();
        }

        public void ApplyDisplay()
        {
            Vector2Int resolution = resolutions[resolutionIndex];
            PlayerPrefs.SetInt(WidthKey, resolution.x);
            PlayerPrefs.SetInt(HeightKey, resolution.y);
            PlayerPrefs.SetInt(FullscreenKey, fullscreen.isOn ? 1 : 0);
            PlayerPrefs.Save();
            SetDisplay(resolution, fullscreen.isOn);
        }

        public void NewGame()
        {
            if (loading)
                return;

            string scenePath = NewGameScenePath;
            int buildIndex = string.IsNullOrEmpty(scenePath) ? -1 : SceneUtility.GetBuildIndexByScenePath(scenePath);
            if (buildIndex < 0)
            {
                loadError.gameObject.SetActive(true);
                Debug.LogError($"Assign an enabled build scene to New Game. Current scene: {scenePath}", this);
                return;
            }

            loading = true;
            if (startupFade != null)
                StopCoroutine(startupFade);
            menu.interactable = false;
            menu.blocksRaycasts = false;
            if (EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(null);
            curtain.blocksRaycasts = true;
            PlayerPrefs.Save();
            StartCoroutine(LoadTraining(buildIndex));
        }

        public void Exit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.ExitPlaymode();
#else
            Application.Quit();
#endif
        }

        private void LoadDisplayOptions()
        {
            var desktop = new Vector2Int(Screen.currentResolution.width, Screen.currentResolution.height);
            var current = new Vector2Int(Screen.width, Screen.height);
            resolutions = Screen.resolutions
                .Where(mode => mode.width >= 800 && mode.height >= 600)
                .Select(mode => new Vector2Int(mode.width, mode.height))
                .Concat(new[] { desktop, current })
                .Where(mode => mode.x > 0 && mode.y > 0)
                .Distinct()
                .OrderBy(mode => mode.x)
                .ThenBy(mode => mode.y)
                .ToList();
            RefreshDisplaySelection();
            if (Application.isEditor || !PlayerPrefs.HasKey(WidthKey))
                return;

            Vector2Int preferred = resolutions[resolutionIndex];
            if (preferred != current || fullscreen.isOn != Screen.fullScreen)
                SetDisplay(preferred, fullscreen.isOn);
        }

        private void RefreshDisplaySelection()
        {
            var preferred = new Vector2Int(PlayerPrefs.GetInt(WidthKey, Screen.width),
                PlayerPrefs.GetInt(HeightKey, Screen.height));
            resolutionIndex = resolutions.IndexOf(preferred);
            if (resolutionIndex < 0)
                resolutionIndex = Mathf.Max(0, resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height)));

            fullscreen.SetIsOnWithoutNotify(PlayerPrefs.GetInt(FullscreenKey, Screen.fullScreen ? 1 : 0) != 0);
            UpdateResolutionLabel();
        }

        private static void SetDisplay(Vector2Int resolution, bool useFullscreen)
        {
            Screen.SetResolution(resolution.x, resolution.y,
                useFullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        private void UpdateResolutionLabel()
        {
            Vector2Int size = resolutions[resolutionIndex];
            resolutionLabel.text = $"{size.x} × {size.y}";
        }

        private void BindVolume(Slider control, GameAudioSettings.Channel channel)
        {
            control.SetValueWithoutNotify(audioSettings.GetVolume(channel));
            control.onValueChanged.AddListener(value => audioSettings.SetVolume(channel, value));
        }

        private void Preview(AudioSource source, ref float playUntil)
        {
            if (!settingsOpen || loading || source == null || source.clip == null)
                return;

            playUntil = Time.unscaledTime + 0.65f;
            if (!source.isPlaying)
                source.Play();
        }

        private static void StopExpiredPreview(AudioSource source, float playUntil)
        {
            if (source != null && source.isPlaying && Time.unscaledTime >= playUntil)
                source.Stop();
        }

        private void ShowSettings(bool show)
        {
            if (loading || settingsOpen == show)
                return;

            settingsOpen = show;
            if (!show)
            {
                if (ambiencePreview != null)
                    ambiencePreview.Stop();
                if (sfxPreview != null)
                    sfxPreview.Stop();
            }
            settings.interactable = show;
            settings.blocksRaycasts = show;
            menu.interactable = !show;
            menu.blocksRaycasts = !show;
            (show ? (Selectable)master : settingsButton).Select();
            if (panelTransition != null)
                StopCoroutine(panelTransition);
            panelTransition = StartCoroutine(FadePanels(show ? 1f : 0f));
        }

        private IEnumerator FadePanels(float target)
        {
            float initial = settings.alpha;
            for (float elapsed = 0f; elapsed < 0.22f; elapsed += Time.unscaledDeltaTime)
            {
                settings.alpha = Mathf.SmoothStep(initial, target, elapsed / 0.22f);
                menu.alpha = 1f - settings.alpha;
                yield return null;
            }
            settings.alpha = target;
            menu.alpha = 1f - target;
            panelTransition = null;
        }

        private IEnumerator FadeCurtain(float target, float duration, AudioSource fadeMusic = null)
        {
            float initial = curtain.alpha;
            float initialVolume = fadeMusic != null ? fadeMusic.volume : 0f;
            for (float elapsed = 0f; elapsed < duration; elapsed += Time.unscaledDeltaTime)
            {
                float progress = Mathf.SmoothStep(0f, 1f, elapsed / duration);
                curtain.alpha = Mathf.Lerp(initial, target, progress);
                if (fadeMusic != null)
                    fadeMusic.volume = Mathf.Lerp(initialVolume, 0f, progress);
                yield return null;
            }
            curtain.alpha = target;
            if (fadeMusic != null)
                fadeMusic.Stop();
        }

        private IEnumerator LoadTraining(int buildIndex)
        {
            yield return FadeCurtain(1f, loadFadeSeconds, musicSource);
            // Render the fully covered frame before starting scene activation.
            yield return null;
            yield return SceneManager.LoadSceneAsync(buildIndex);
        }
    }

#if UNITY_EDITOR
    public sealed class NorthbornMainMenuSceneBuild : UnityEditor.Build.IProcessSceneWithReport
    {
        public int callbackOrder => 0;

        public void OnProcessScene(Scene scene, UnityEditor.Build.Reporting.BuildReport report)
        {
            if (report == null)
                return;

            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (var menuController in root.GetComponentsInChildren<NorthbornMainMenu>(true))
                {
                    var serialized = new UnityEditor.SerializedObject(menuController);
                    serialized.FindProperty("builtScenePath").stringValue = menuController.NewGameScenePath;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                }
            }
        }
    }
#endif
}
