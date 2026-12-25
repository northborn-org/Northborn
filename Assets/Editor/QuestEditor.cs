using TheNorth.Assets.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

public sealed class QuestEditor : EditorWindow
{
    [SerializeField] private VisualTreeAsset _visualAsset;
    [SerializeField] private StyleSheet _styleSheet;

    private QuestGraphView _graphView;   
    private InspectorView _inspectorView;
    private ResourceView _resourceView;

    public static QuestEditor Instance { get; private set; }

    [MenuItem("Window/QuestEditor")]
    public static void OpenWindow()
    {
        var window = GetWindow<QuestEditor>();
        window.titleContent = new GUIContent("QuestEditor");
    }

    public void CreateGUI()
    {
        if (_visualAsset == null)
            _visualAsset = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/Editor/QuestEditor.uxml");

        if (_styleSheet == null)
            _styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Editor/QuestEditor.uss");

        Instance = this;
        var root = rootVisualElement;

        _visualAsset.CloneTree(root);

        root.styleSheets.Add(_styleSheet);

        var treeView = root.Q<TreeView>("ResourceView");
        _graphView = root.Q<QuestGraphView>();
        _inspectorView = root.Q<InspectorView>();
        _resourceView = new ResourceView(_graphView, _inspectorView, treeView);

        _graphView.Init(treeView, _inspectorView);
        _inspectorView.Init();
        _resourceView.LoadQuestsTreeView(root);

#if UNITY_EDITOR
        EditorApplication.update += _graphView.OnEditorUpdate;
        EditorApplication.playModeStateChanged += _graphView.OnPlayModeStateChanged;
#endif
    }

    public void Inspect(Object gameObject) => _inspectorView.Inspect(gameObject);

    //public void OnSelectionChange()
    //{
    //    var quest = Selection.activeObject as Quest;

    //    if (quest != null)
    //    {
    //        _inspectorView.ClearInspector();
    //        _graphView.OpenQuest(quest);
    //    }
    //}

    public void RefreshQuestList()
    {
        _resourceView.RefreshQuestList();
    }

    private void OnDestroy()
    {
        Instance = null;
#if UNITY_EDITOR
        EditorApplication.update -= _graphView.OnEditorUpdate;
        EditorApplication.playModeStateChanged -= _graphView.OnPlayModeStateChanged;
#endif
    }
}
