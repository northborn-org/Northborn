using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TheNorth.Dialogue
{
    public struct DialogueLineData
    {
        public string Name;
        public string Role;
        public string Text;
    }

    public struct DialogueMapMarkerData
    {
        public string Id;
        public string Label;
        public Vector2 Position;
        public bool Read;
    }

    /// <summary>
    /// Окно диалога. Строит раскладку из разделов 3 и 4 дизайн-дока
    /// (референс 1920x1080, CanvasScaler по высоте).
    /// </summary>
    public class DialogueWindowUI : MonoBehaviour
    {
        public const float PlateWidth = 1200f;
        public const float PlateHeight = 240f;
        public const float PlateBottom = 70f;
        public const float BarkPlateHeight = 120f;
        public const float NamePlateHeight = 84f;
        public const float NamePlateMinWidth = 300f;
        public const float PortraitSize = 230f;
        public const int MaxOptions = 4;

        private const float TextPaddingX = 36f;
        private const float TextPaddingY = 28f;
        private const string DefaultHintsText = "Пробел — далее     ЛКМ — показать весь текст";
        private const string MapHintsText = "ЛКМ — выбрать деревню     Esc — Достаточно";

        private static readonly Color PlateColor = new Color32(0x16, 0x12, 0x0F, 230);
        private static readonly Color NamePlateColor = new Color32(0x16, 0x12, 0x0F, 245);
        private static readonly Color TextColor = new Color32(0xEF, 0xE6, 0xD3, 255);
        private static readonly Color NameColor = new Color32(0xE9, 0xD6, 0xAE, 255);
        private static readonly Color RoleColor = new Color32(0xB9, 0xA9, 0x8A, 255);
        private static readonly Color DimColor = new Color32(0xB9, 0xB2, 0xA2, 255);
        private static readonly Color AccentColor = new Color32(0xB0, 0x8D, 0x57, 255);
        private static readonly Color FocusColor = new Color32(0xE9, 0xB8, 0x66, 255);
        private static readonly Color OptionColor = new Color32(0x22, 0x1C, 0x17, 240);
        private static readonly Color OptionFocusColor = new Color32(0x3A, 0x2E, 0x20, 255);
        private static readonly Color PortraitColor = new Color32(0x2A, 0x24, 0x20, 255);
        private static readonly Color InkColor = new Color32(0x2B, 0x1E, 0x12, 255);
        private static readonly Color MarkerColor = new Color32(0x6E, 0x2D, 0x1F, 255);
        private static readonly Color MarkerReadColor = new Color32(0x8C, 0x7A, 0x63, 255);
        private static readonly Color MarkerFocusColor = new Color32(0x9A, 0x6B, 0x25, 255);
        private static readonly Color CheckColor = new Color32(0x3F, 0x5A, 0x32, 255);

        private class OptionEntry
        {
            public RectTransform Root;
            public Image Background;
            public Image NumberBackground;
            public TextMeshProUGUI Label;
        }

        private class MapMarkerEntry
        {
            public RectTransform Root;
            public Image Diamond;
            public TextMeshProUGUI Label;
            public Image Check;
        }

        private readonly List<OptionEntry> _options = new List<OptionEntry>();
        private readonly List<MapMarkerEntry> _mapMarkers = new List<MapMarkerEntry>();

        private RectTransform _root;
        private RectTransform _plate;
        private RectTransform _namePlate;
        private TextMeshProUGUI _nameText;
        private TextMeshProUGUI _roleText;
        private RectTransform _textRect;
        private TextMeshProUGUI _text;
        private TextMeshProUGUI _nextIndicator;
        private TextMeshProUGUI _hints;
        private RectTransform _portrait;
        private RectTransform _optionsRoot;
        private RectTransform _optionsColumn;
        private RectTransform _lastLineRect;
        private LayoutElement _lastLineLayout;
        private TextMeshProUGUI _lastLineName;
        private TextMeshProUGUI _lastLineText;
        private RectTransform _optionsContainer;
        private TextMeshProUGUI _choiceHints;

        private RectTransform _mapRoot;
        private TextMeshProUGUI _mapTitle;
        private RectTransform _mapMarkersRoot;
        private RectTransform _mapExitButton;
        private Image _mapExitImage;
        private TextMeshProUGUI _mapExitLabel;
        private TextMeshProUGUI _portraitInitial;
        private TextMeshProUGUI _portraitName;
        private DialogueMapDatabase _mapDatabase;
        private Sprite _checkSprite;

        private DialogueMode _mode = DialogueMode.Conversation;
        private float _basePlateHeight = PlateHeight;
        private bool _built;
        private string _fullText = string.Empty;
        private DialogueLineData _lastLine;

        public DialogueMode Mode => _mode;
        public DialogueLineData LastLine => _lastLine;

        private void Awake()
        {
            Build();
        }

        public void SetLastLine(string name, string role, string text)
        {
            _lastLine = new DialogueLineData
            {
                Name = name,
                Role = role,
                Text = text
            };
        }

        public void ApplyMode(DialogueMode mode)
        {
            if (!_built) Build();

            _mode = mode;
            _basePlateHeight = mode == DialogueMode.Bark ? BarkPlateHeight : PlateHeight;

            _nextIndicator.gameObject.SetActive(mode != DialogueMode.Bark);
            _hints.gameObject.SetActive(mode != DialogueMode.Bark);
            _portrait.gameObject.SetActive(mode == DialogueMode.Map);
            _text.fontSize = mode == DialogueMode.Bark ? 28f : 32f;
            _hints.text = DefaultHintsText;
            _hints.color = mode == DialogueMode.Map ? InkColor : DimColor;

            bool mapMode = mode == DialogueMode.Map;
            if (_mapRoot != null) _mapRoot.gameObject.SetActive(mapMode);
            if (!mapMode)
            {
                ClearMapMarkers();
                if (_mapExitButton != null) _mapExitButton.gameObject.SetActive(false);
            }

            _plate.anchoredPosition = new Vector2(0f, PlateBottom);
            _plate.sizeDelta = new Vector2(PlateWidth, _basePlateHeight);
            if (_plate.gameObject.activeSelf) MeasurePlateHeight(_fullText);
        }

        public void ShowLine(string name, string role, string fullText)
        {
            if (!_built) Build();

            _optionsRoot.gameObject.SetActive(false);
            _plate.gameObject.SetActive(true);

            _fullText = fullText ?? string.Empty;
            _hints.text = DefaultHintsText;
            SetName(name, role);
            _text.text = _fullText;
            MeasurePlateHeight(_fullText);
            ShowNextIndicator(false);
        }

        public void SetTypedText(string visibleText)
        {
            if (!_built) return;
            _text.text = visibleText ?? string.Empty;
        }

        public void ShowNextIndicator(bool visible)
        {
            if (!_built) return;
            _nextIndicator.gameObject.SetActive(visible && _mode != DialogueMode.Bark);
        }

        public void HideLine()
        {
            if (_built) _plate.gameObject.SetActive(false);
        }

        public void ShowOptions(IReadOnlyList<string> labels, string lastName, string lastRole, string lastText)
        {
            if (!_built) Build();

            _plate.gameObject.SetActive(false);
            _optionsRoot.gameObject.SetActive(true);

            bool hasName = !string.IsNullOrWhiteSpace(lastName);
            _lastLineName.gameObject.SetActive(hasName);
            if (hasName)
            {
                _lastLineName.text = string.IsNullOrWhiteSpace(lastRole)
                    ? lastName
                    : lastName + " — " + lastRole;
            }
            _lastLineText.text = lastText ?? string.Empty;

            float textWidth = PlateWidth - 44f;
            _lastLineText.rectTransform.sizeDelta = new Vector2(textWidth, 40f);
            _lastLineText.ForceMeshUpdate();
            float textHeight = _lastLineText.preferredHeight;

            float top = 10f;
            float nameHeight = 0f;
            if (hasName)
            {
                nameHeight = 30f;
                _lastLineName.rectTransform.anchoredPosition = new Vector2(22f, -top);
                _lastLineName.rectTransform.sizeDelta = new Vector2(textWidth, nameHeight);
                top += nameHeight + 4f;
            }
            _lastLineText.rectTransform.anchoredPosition = new Vector2(22f, -top);
            _lastLineText.rectTransform.sizeDelta = new Vector2(textWidth, textHeight);
            _lastLineLayout.preferredHeight = top + textHeight + 12f;
            _lastLineLayout.minHeight = _lastLineLayout.preferredHeight;

            ClearOptions();
            int count = Mathf.Min(labels.Count, MaxOptions);
            for (int i = 0; i < count; i++) AddOption(i, labels[i]);

            _choiceHints.gameObject.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(_optionsColumn);
        }

        public void HideOptions()
        {
            if (!_built) return;
            ClearOptions();
            _optionsRoot.gameObject.SetActive(false);
        }

        public void HideAll()
        {
            if (!_built) return;
            HideOptions();
            _plate.gameObject.SetActive(false);
        }

        public void SetOptionFocus(int index)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                bool focused = i == index;
                _options[i].Background.color = focused ? OptionFocusColor : OptionColor;
                _options[i].Label.color = focused ? FocusColor : TextColor;
                _options[i].NumberBackground.color = focused ? FocusColor : AccentColor;
            }
        }

        public int HitTestOption(Vector2 screenPosition)
        {
            for (int i = 0; i < _options.Count; i++)
            {
                OptionEntry option = _options[i];
                if (option.Root != null && option.Root.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(option.Root, screenPosition, null))
                {
                    return i;
                }
            }
            return -1;
        }

        // ------------------------------------------------------------- карта

        /// <summary>Показать маркеры деревень на карте; внизу остаётся плашка с последней репликой NPC.</summary>
        public void ShowMapOptions(IReadOnlyList<DialogueMapMarkerData> markers, string exitLabel)
        {
            if (!_built) Build();

            ClearMapMarkers();
            if (markers != null)
            {
                for (int i = 0; i < markers.Count; i++) CreateMapMarker(i, markers[i]);
            }

            bool hasExit = !string.IsNullOrEmpty(exitLabel);
            if (_mapExitButton != null)
            {
                _mapExitButton.gameObject.SetActive(hasExit);
                if (hasExit && _mapExitLabel != null) _mapExitLabel.text = exitLabel;
            }

            _plate.gameObject.SetActive(false);
            _hints.text = MapHintsText;
            SetMapFocus(-1, false);
        }

        public void HideMapOptions()
        {
            if (!_built) return;

            ClearMapMarkers();
            if (_mapExitButton != null) _mapExitButton.gameObject.SetActive(false);
            _plate.gameObject.SetActive(false);
            _hints.text = DefaultHintsText;
        }

        public void SetMapFocus(int markerIndex, bool exitFocused)
        {
            if (!_built) return;

            for (int i = 0; i < _mapMarkers.Count; i++)
            {
                MapMarkerEntry entry = _mapMarkers[i];
                bool focused = i == markerIndex;
                bool read = entry.Check != null;
                entry.Diamond.color = focused ? MarkerFocusColor : (read ? MarkerReadColor : MarkerColor);
                entry.Diamond.rectTransform.localScale = Vector3.one * (focused ? 1.3f : 1f);
                entry.Label.color = focused ? MarkerFocusColor : InkColor;
            }

            if (_mapExitImage != null) _mapExitImage.color = exitFocused ? OptionFocusColor : OptionColor;
            if (_mapExitLabel != null) _mapExitLabel.color = exitFocused ? FocusColor : TextColor;
        }

        public int HitTestMapMarker(Vector2 screenPosition)
        {
            for (int i = 0; i < _mapMarkers.Count; i++)
            {
                MapMarkerEntry entry = _mapMarkers[i];
                if (entry.Root != null && entry.Root.gameObject.activeInHierarchy &&
                    RectTransformUtility.RectangleContainsScreenPoint(entry.Root, screenPosition, null))
                    return i;
            }
            return -1;
        }

        public bool HitTestMapExit(Vector2 screenPosition)
        {
            return _mapExitButton != null && _mapExitButton.gameObject.activeInHierarchy &&
                   RectTransformUtility.RectangleContainsScreenPoint(_mapExitButton, screenPosition, null);
        }

        private void CreateMapMarker(int index, DialogueMapMarkerData data)
        {
            RectTransform root = CreateRect("Marker_" + data.Id, _mapMarkersRoot);
            root.anchorMin = root.anchorMax = data.Position;
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = Vector2.zero;
            root.sizeDelta = new Vector2(280f, 140f);

            Image diamond = CreateImage("Diamond", root, data.Read ? MarkerReadColor : MarkerColor);
            RectTransform dr = diamond.rectTransform;
            dr.anchorMin = dr.anchorMax = new Vector2(0.5f, 0.5f);
            dr.pivot = new Vector2(0.5f, 0.5f);
            dr.anchoredPosition = new Vector2(0f, 16f);
            dr.sizeDelta = new Vector2(34f, 34f);
            dr.localRotation = Quaternion.Euler(0f, 0f, 45f);

            Image check = null;
            if (data.Read)
            {
                check = CreateImage("ReadMark", root, CheckColor);
                check.sprite = GetCheckSprite();
                RectTransform cr = check.rectTransform;
                cr.anchorMin = cr.anchorMax = new Vector2(0.5f, 0.5f);
                cr.pivot = new Vector2(0f, 0f);
                cr.anchoredPosition = new Vector2(18f, 24f);
                cr.sizeDelta = new Vector2(26f, 26f);
            }

            TextMeshProUGUI label = CreateText("Label", root, 24f, InkColor, TextAlignmentOptions.Top);
            label.fontStyle = FontStyles.Bold;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.text = string.IsNullOrWhiteSpace(data.Label) ? data.Id : data.Label;
            label.ForceMeshUpdate();

            float width = Mathf.Min(270f, Mathf.Ceil(label.preferredWidth) + 12f);
            RectTransform lr = label.rectTransform;
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.anchoredPosition = new Vector2(0f, -26f);
            lr.sizeDelta = new Vector2(width, 32f);

            _mapMarkers.Add(new MapMarkerEntry
            {
                Root = root,
                Diamond = diamond,
                Label = label,
                Check = check
            });
        }

        private void ClearMapMarkers()
        {
            for (int i = 0; i < _mapMarkers.Count; i++)
            {
                RectTransform root = _mapMarkers[i].Root;
                if (root == null) continue;
                root.gameObject.SetActive(false);
                Destroy(root.gameObject);
            }
            _mapMarkers.Clear();
        }

        private Sprite GetCheckSprite()
        {
            if (_checkSprite != null) return _checkSprite;

            const int size = 32;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color32[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 0);

            Vector2[] points =
            {
                new Vector2(7f, 17f),
                new Vector2(13f, 10f),
                new Vector2(25f, 23f)
            };

            for (int i = 0; i < points.Length - 1; i++)
            {
                Vector2 a = points[i];
                Vector2 b = points[i + 1];
                int steps = Mathf.CeilToInt(Vector2.Distance(a, b));
                for (int s = 0; s <= steps; s++)
                {
                    Vector2 p = Vector2.Lerp(a, b, steps == 0 ? 0f : (float)s / steps);
                    for (int ox = -2; ox <= 2; ox++)
                    {
                        for (int oy = -2; oy <= 2; oy++)
                        {
                            int x = Mathf.RoundToInt(p.x) + ox;
                            int y = Mathf.RoundToInt(p.y) + oy;
                            if (x < 0 || x >= size || y < 0 || y >= size) continue;
                            pixels[y * size + x] = new Color32(255, 255, 255, 255);
                        }
                    }
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            texture.filterMode = FilterMode.Bilinear;
            _checkSprite = Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
            return _checkSprite;
        }

        private void Build()
        {
            if (_built) return;
            _built = true;

            var canvasGo = new GameObject("DialogueCanvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            Canvas canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;

            _root = CreateRect("DialogueRoot", canvasGo.transform);
            Stretch(_root);

            // --- Плашка (зона 3) ---
            Image plateImage = CreateImage("DialoguePlate", _root, PlateColor);
            _plate = plateImage.rectTransform;
            _plate.anchorMin = _plate.anchorMax = new Vector2(0.5f, 0f);
            _plate.pivot = new Vector2(0.5f, 0f);
            _plate.anchoredPosition = new Vector2(0f, PlateBottom);
            _plate.sizeDelta = new Vector2(PlateWidth, PlateHeight);

            // --- Текст реплики ---
            _text = CreateText("DialogueText", _plate, 32f, TextColor, TextAlignmentOptions.TopLeft);
            _textRect = _text.rectTransform;
            _textRect.anchorMin = _textRect.anchorMax = new Vector2(0f, 1f);
            _textRect.pivot = new Vector2(0f, 1f);
            _textRect.anchoredPosition = new Vector2(TextPaddingX, -TextPaddingY);
            _textRect.sizeDelta = new Vector2(PlateWidth - TextPaddingX * 2f, 160f);
            _text.textWrappingMode = TextWrappingModes.Normal;

            // --- Индикатор «далее» (зона 4) ---
            _nextIndicator = CreateText("NextIndicator", _plate, 34f, AccentColor, TextAlignmentOptions.Center);
            RectTransform nextRect = _nextIndicator.rectTransform;
            nextRect.anchorMin = nextRect.anchorMax = new Vector2(1f, 0f);
            nextRect.pivot = new Vector2(1f, 0f);
            nextRect.anchoredPosition = new Vector2(-26f, 14f);
            nextRect.sizeDelta = new Vector2(44f, 44f);
            _nextIndicator.text = "→";

            // --- Подсказки клавиш под плашкой справа (зона 5) ---
            _hints = CreateText("KeyHints", _plate, 20f, DimColor, TextAlignmentOptions.BottomRight);
            RectTransform hintsRect = _hints.rectTransform;
            hintsRect.anchorMin = hintsRect.anchorMax = new Vector2(1f, 0f);
            hintsRect.pivot = new Vector2(1f, 1f);
            hintsRect.anchoredPosition = new Vector2(0f, -6f);
            hintsRect.sizeDelta = new Vector2(560f, 28f);
            _hints.textWrappingMode = TextWrappingModes.NoWrap;
            _hints.text = DefaultHintsText;

            // --- Табличка имени (зона 2) ---
            _namePlate = CreateRect("NamePlate", _plate);
            Image namePlateImage = _namePlate.gameObject.AddComponent<Image>();
            namePlateImage.color = NamePlateColor;
            namePlateImage.raycastTarget = false;
            _namePlate.anchorMin = _namePlate.anchorMax = new Vector2(0f, 1f);
            _namePlate.pivot = new Vector2(0f, 0f);
            _namePlate.anchoredPosition = new Vector2(0f, 0f);
            _namePlate.sizeDelta = new Vector2(NamePlateMinWidth, NamePlateHeight);

            _nameText = CreateText("Name", _namePlate, 34f, NameColor, TextAlignmentOptions.MidlineLeft);
            _nameText.fontStyle = FontStyles.Bold;
            _nameText.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform nameRect = _nameText.rectTransform;
            nameRect.anchorMin = nameRect.anchorMax = new Vector2(0f, 1f);
            nameRect.pivot = new Vector2(0f, 1f);
            nameRect.anchoredPosition = new Vector2(16f, -8f);
            nameRect.sizeDelta = new Vector2(NamePlateMinWidth - 32f, 40f);

            _roleText = CreateText("Role", _namePlate, 20f, RoleColor, TextAlignmentOptions.MidlineLeft);
            _roleText.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform roleRect = _roleText.rectTransform;
            roleRect.anchorMin = roleRect.anchorMax = new Vector2(0f, 1f);
            roleRect.pivot = new Vector2(0f, 1f);
            roleRect.anchoredPosition = new Vector2(16f, -50f);
            roleRect.sizeDelta = new Vector2(NamePlateMinWidth - 32f, 26f);
            _namePlate.gameObject.SetActive(false);

            // --- Слот портрета (зона 6), выключен по умолчанию ---
            Image portraitImage = CreateImage("PortraitSlot", _root, PortraitColor);
            _portrait = portraitImage.rectTransform;
            _portrait.anchorMin = _portrait.anchorMax = new Vector2(0.5f, 0f);
            _portrait.pivot = new Vector2(1f, 0f);
            _portrait.anchoredPosition = new Vector2(-(PlateWidth * 0.5f + 16f), PlateBottom);
            _portrait.sizeDelta = new Vector2(PortraitSize, PortraitSize);

            _portraitInitial = CreateText("PortraitInitial", _portrait, 104f, RoleColor, TextAlignmentOptions.Center);
            _portraitInitial.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform initialRect = _portraitInitial.rectTransform;
            initialRect.anchorMin = initialRect.anchorMax = new Vector2(0.5f, 0.60f);
            initialRect.pivot = new Vector2(0.5f, 0.5f);
            initialRect.anchoredPosition = Vector2.zero;
            initialRect.sizeDelta = new Vector2(PortraitSize, 120f);

            _portraitName = CreateText("PortraitName", _portrait, 20f, RoleColor, TextAlignmentOptions.Center);
            _portraitName.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform portraitNameRect = _portraitName.rectTransform;
            portraitNameRect.anchorMin = portraitNameRect.anchorMax = new Vector2(0.5f, 0.16f);
            portraitNameRect.pivot = new Vector2(0.5f, 0.5f);
            portraitNameRect.anchoredPosition = Vector2.zero;
            portraitNameRect.sizeDelta = new Vector2(PortraitSize - 12f, 32f);

            _portrait.gameObject.SetActive(false);

            // --- Экран выбора (раздел 4) ---
            _optionsRoot = CreateRect("OptionsRoot", _root);
            Stretch(_optionsRoot);
            _optionsRoot.gameObject.SetActive(false);

            _optionsColumn = CreateRect("OptionsColumn", _optionsRoot);
            _optionsColumn.anchorMin = _optionsColumn.anchorMax = new Vector2(0.5f, 0f);
            _optionsColumn.pivot = new Vector2(0.5f, 0f);
            _optionsColumn.anchoredPosition = new Vector2(0f, PlateBottom);
            _optionsColumn.sizeDelta = new Vector2(PlateWidth, 0f);
            VerticalLayoutGroup columnLayout = _optionsColumn.gameObject.AddComponent<VerticalLayoutGroup>();
            columnLayout.childAlignment = TextAnchor.LowerCenter;
            columnLayout.spacing = 14f;
            columnLayout.childControlWidth = true;
            columnLayout.childControlHeight = true;
            columnLayout.childForceExpandWidth = true;
            columnLayout.childForceExpandHeight = false;
            ContentSizeFitter columnFitter = _optionsColumn.gameObject.AddComponent<ContentSizeFitter>();
            columnFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
            columnFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Последняя реплика NPC — над вариантами
            Image lastLineImage = CreateImage("LastLinePanel", _optionsColumn, OptionColor);
            _lastLineRect = lastLineImage.rectTransform;
            _lastLineLayout = lastLineImage.gameObject.AddComponent<LayoutElement>();
            _lastLineLayout.preferredHeight = 120f;
            _lastLineLayout.minHeight = 120f;

            _lastLineName = CreateText("LastLineName", _lastLineRect, 24f, NameColor, TextAlignmentOptions.MidlineLeft);
            _lastLineName.textWrappingMode = TextWrappingModes.NoWrap;
            _lastLineName.rectTransform.anchorMin = _lastLineName.rectTransform.anchorMax = new Vector2(0f, 1f);
            _lastLineName.rectTransform.pivot = new Vector2(0f, 1f);
            _lastLineName.rectTransform.anchoredPosition = new Vector2(22f, -10f);
            _lastLineName.rectTransform.sizeDelta = new Vector2(PlateWidth - 44f, 30f);

            _lastLineText = CreateText("LastLineText", _lastLineRect, 30f, DimColor, TextAlignmentOptions.TopLeft);
            _lastLineText.textWrappingMode = TextWrappingModes.Normal;
            _lastLineText.rectTransform.anchorMin = _lastLineText.rectTransform.anchorMax = new Vector2(0f, 1f);
            _lastLineText.rectTransform.pivot = new Vector2(0f, 1f);
            _lastLineText.rectTransform.anchoredPosition = new Vector2(22f, -44f);
            _lastLineText.rectTransform.sizeDelta = new Vector2(PlateWidth - 44f, 40f);

            // Контейнер вариантов
            _optionsContainer = CreateRect("OptionsContainer", _optionsColumn);
            VerticalLayoutGroup optionsLayout = _optionsContainer.gameObject.AddComponent<VerticalLayoutGroup>();
            optionsLayout.childAlignment = TextAnchor.UpperCenter;
            optionsLayout.spacing = 14f;
            optionsLayout.childControlWidth = true;
            optionsLayout.childControlHeight = true;
            optionsLayout.childForceExpandWidth = true;
            optionsLayout.childForceExpandHeight = false;

            // Подсказки под списком
            _choiceHints = CreateText("ChoiceHints", _optionsColumn, 20f, DimColor, TextAlignmentOptions.Center);
            _choiceHints.textWrappingMode = TextWrappingModes.NoWrap;
            LayoutElement hintsLayout = _choiceHints.gameObject.AddComponent<LayoutElement>();
            hintsLayout.preferredHeight = 26f;
            hintsLayout.minHeight = 26f;
            _choiceHints.text = "W/S или мышь — выбор     E / Enter / ЛКМ — подтвердить     1–4 — быстро";

            // --- Экран карты (раздел 4.3) ---
            _mapRoot = CreateRect("MapScreen", _root);
            Stretch(_mapRoot);
            _mapRoot.SetAsFirstSibling();

            Image mapBackground = _mapRoot.gameObject.AddComponent<Image>();
            mapBackground.raycastTarget = false;
            Texture2D mapTexture = Resources.Load<Texture2D>("map");
            if (mapTexture != null)
            {
                mapBackground.sprite = Sprite.Create(mapTexture, new Rect(0f, 0f, mapTexture.width, mapTexture.height),
                    new Vector2(0.5f, 0.5f), 100f);
                mapBackground.color = Color.white;
            }
            else
            {
                mapBackground.color = new Color32(0xD6, 0xC6, 0xA2, 255);
            }

            _mapDatabase = Resources.Load<DialogueMapDatabase>("DialogueMapDatabase");
            _mapTitle = CreateText("MapTitle", _mapRoot, 42f, InkColor, TextAlignmentOptions.TopLeft);
            _mapTitle.fontStyle = FontStyles.Bold;
            _mapTitle.textWrappingMode = TextWrappingModes.NoWrap;
            RectTransform titleRect = _mapTitle.rectTransform;
            titleRect.anchorMin = titleRect.anchorMax = new Vector2(0f, 1f);
            titleRect.pivot = new Vector2(0f, 1f);
            titleRect.anchoredPosition = new Vector2(52f, -40f);
            titleRect.sizeDelta = new Vector2(1100f, 56f);
            _mapTitle.text = _mapDatabase != null && !string.IsNullOrWhiteSpace(_mapDatabase.Title)
                ? _mapDatabase.Title
                : "Карта окрестностей";

            _mapMarkersRoot = CreateRect("Markers", _mapRoot);
            Stretch(_mapMarkersRoot);

            _mapExitImage = CreateImage("MapExit", _mapRoot, OptionColor);
            _mapExitButton = _mapExitImage.rectTransform;
            _mapExitButton.anchorMin = _mapExitButton.anchorMax = new Vector2(1f, 1f);
            _mapExitButton.pivot = new Vector2(1f, 1f);
            _mapExitButton.anchoredPosition = new Vector2(-46f, -34f);
            _mapExitButton.sizeDelta = new Vector2(300f, 72f);

            _mapExitLabel = CreateText("Label", _mapExitButton, 28f, TextColor, TextAlignmentOptions.Center);
            _mapExitLabel.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(_mapExitLabel.rectTransform);
            _mapExitLabel.text = "Достаточно";
            _mapExitButton.gameObject.SetActive(false);

            _mapRoot.gameObject.SetActive(false);

            _plate.gameObject.SetActive(false);
        }

        private void SetName(string name, string role)
        {
            bool hasName = !string.IsNullOrWhiteSpace(name);
            _namePlate.gameObject.SetActive(hasName);
            if (!hasName)
            {
                if (_portraitInitial != null) _portraitInitial.text = string.Empty;
                if (_portraitName != null) _portraitName.text = string.Empty;
                return;
            }

            _nameText.text = name;
            _roleText.text = role ?? string.Empty;
            bool hasRole = !string.IsNullOrWhiteSpace(role);
            _roleText.gameObject.SetActive(hasRole);

            _nameText.ForceMeshUpdate();
            float nameWidth = _nameText.preferredWidth;
            float roleWidth = 0f;
            if (hasRole)
            {
                _roleText.ForceMeshUpdate();
                roleWidth = _roleText.preferredWidth;
            }

            float width = Mathf.Max(NamePlateMinWidth, Mathf.Max(nameWidth, roleWidth) + 32f);
            _namePlate.sizeDelta = new Vector2(width, NamePlateHeight);
            _nameText.rectTransform.sizeDelta = new Vector2(width - 32f, hasRole ? 40f : NamePlateHeight - 16f);
            _roleText.rectTransform.sizeDelta = new Vector2(width - 32f, 26f);

            if (_portraitInitial != null)
                _portraitInitial.text = name.Trim().Substring(0, 1).ToUpperInvariant();
            if (_portraitName != null)
                _portraitName.text = name;
        }

        private void MeasurePlateHeight(string fullText)
        {
            float textWidth = PlateWidth - TextPaddingX * 2f;
            _textRect.sizeDelta = new Vector2(textWidth, _textRect.sizeDelta.y);
            _text.text = fullText ?? string.Empty;
            _text.ForceMeshUpdate();
            float textHeight = _text.preferredHeight;
            _textRect.sizeDelta = new Vector2(textWidth, textHeight);

            float height = Mathf.Max(_basePlateHeight, textHeight + TextPaddingY * 2f + 12f);
            _plate.sizeDelta = new Vector2(PlateWidth, height);
        }

        private void AddOption(int index, string label)
        {
            var optionGo = new GameObject("Option" + (index + 1), typeof(RectTransform));
            optionGo.transform.SetParent(_optionsContainer, false);

            Image background = optionGo.AddComponent<Image>();
            background.color = OptionColor;
            background.raycastTarget = false;
            LayoutElement layout = optionGo.AddComponent<LayoutElement>();
            layout.preferredHeight = 68f;
            layout.minHeight = 68f;

            Image numberBackground = CreateImage("Number", optionGo.transform, AccentColor);
            RectTransform numberRect = numberBackground.rectTransform;
            numberRect.anchorMin = numberRect.anchorMax = new Vector2(0f, 0.5f);
            numberRect.pivot = new Vector2(0f, 0.5f);
            numberRect.anchoredPosition = new Vector2(16f, 0f);
            numberRect.sizeDelta = new Vector2(44f, 44f);

            TextMeshProUGUI numberText = CreateText("NumberText", numberBackground.transform, 24f,
                new Color(0.09f, 0.07f, 0.06f, 1f), TextAlignmentOptions.Center);
            numberText.textWrappingMode = TextWrappingModes.NoWrap;
            Stretch(numberText.rectTransform);
            numberText.text = (index + 1).ToString();

            TextMeshProUGUI labelText = CreateText("Label", optionGo.transform, 30f, TextColor, TextAlignmentOptions.MidlineLeft);
            labelText.textWrappingMode = TextWrappingModes.Normal;
            RectTransform labelRect = labelText.rectTransform;
            labelRect.anchorMin = labelRect.anchorMax = new Vector2(0f, 0.5f);
            labelRect.pivot = new Vector2(0f, 0.5f);
            labelRect.anchoredPosition = new Vector2(76f, 0f);
            float labelWidth = PlateWidth - 76f - 20f;
            labelRect.sizeDelta = new Vector2(labelWidth, 40f);
            labelText.text = label ?? string.Empty;
            labelText.ForceMeshUpdate();
            float labelHeight = labelText.preferredHeight;
            labelRect.sizeDelta = new Vector2(labelWidth, labelHeight);

            float height = Mathf.Max(68f, labelHeight + 16f);
            layout.preferredHeight = height;
            layout.minHeight = height;

            _options.Add(new OptionEntry
            {
                Root = optionGo.GetComponent<RectTransform>(),
                Background = background,
                NumberBackground = numberBackground,
                Label = labelText
            });
        }

        private void ClearOptions()
        {
            for (int i = 0; i < _options.Count; i++)
            {
                if (_options[i].Root == null) continue;
                _options[i].Root.gameObject.SetActive(false);
                Destroy(_options[i].Root.gameObject);
            }
            _options.Clear();
        }

        private static RectTransform CreateRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = go.GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            return rect;
        }

        private static Image CreateImage(string name, Transform parent, Color color)
        {
            RectTransform rect = CreateRect(name, parent);
            Image image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static TextMeshProUGUI CreateText(string name, Transform parent, float fontSize, Color color, TextAlignmentOptions alignment)
        {
            RectTransform rect = CreateRect(name, parent);
            TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
            if (TMP_Settings.defaultFontAsset != null) text.font = TMP_Settings.defaultFontAsset;
            text.fontSize = fontSize;
            text.color = color;
            text.alignment = alignment;
            text.raycastTarget = false;
            text.richText = true;
            text.textWrappingMode = TextWrappingModes.Normal;
            return text;
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
        }
    }
}
