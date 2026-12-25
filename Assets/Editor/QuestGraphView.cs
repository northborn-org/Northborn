using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TheNorth.Assets.Editor;
using TheNorth.Quest;
using TheNorth.Quest.Tasks;
using Unity.AppUI.UI;
using UnityEditor;
using UnityEditor.Experimental.GraphView;
using UnityEditor.PackageManager.UI;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class QuestGraphView : GraphView
{
    [Serializable]
    public class GraphSaveData
    {
        public Dictionary<int, Vector2> NodePositions = new Dictionary<int, Vector2>();
        public List<EdgeSaveData> Edges = new List<EdgeSaveData>();
    }

    [Serializable]
    public class EdgeSaveData
    {
        public int OutputNodeId;
        public string OutputPortName;
        public int InputNodeId;
        public string InputPortName;
    }

    internal struct QuestGraphLoader
    {
        private GraphSaveData _saveData;
        private UQueryState<GraphElement> _graphElements;

        public QuestGraphLoader(UQueryState<GraphElement> elements, string name)
        {
            _graphElements = elements;
            var path = $"Assets/Editor/Saves/{name}.dat";

            if (File.Exists(path))
            {
                var json = File.ReadAllText(path);

                try
                {
                    _saveData = JsonConvert.DeserializeObject<GraphSaveData>(json, new JsonSerializerSettings()
                    {
                        ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
                    }) ?? new GraphSaveData();
                }
                catch
                {
                    _saveData = new GraphSaveData();
                    var oldFormat = JsonConvert.DeserializeObject<Dictionary<int, Vector2>>(json);
                    if (oldFormat != null) 
                        _saveData.NodePositions = oldFormat;
                }
            }
            else
            {
                var directoryPath = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(directoryPath) && !Directory.Exists(directoryPath))
                    Directory.CreateDirectory(directoryPath);

                _saveData = new GraphSaveData();
            }
        }

        public void LoadPosition(NodeView nodeView)
        {
            if (_saveData.NodePositions.TryGetValue(nodeView.InstanceID, out var position))
            {
                SetOrigin(nodeView, position);
            }
        }

        public void ConnectEdges(GraphView graphView, Dictionary<int, NodeView> loadedNodes)
        {
            foreach (var edgeData in _saveData.Edges)
            {
                if (loadedNodes.TryGetValue(edgeData.OutputNodeId, out var outNode) &&
                    loadedNodes.TryGetValue(edgeData.InputNodeId, out var inNode))
                {
                    // Ищем порты по имени. Если имя не сохранено или порт один, берем первый попавшийся.
                    var outPort = outNode.outputContainer.Children().OfType<Port>().FirstOrDefault(p => p.portName == edgeData.OutputPortName)
                               ?? outNode.outputContainer.Children().OfType<Port>().FirstOrDefault();

                    var inPort = inNode.inputContainer.Children().OfType<Port>().FirstOrDefault(p => p.portName == edgeData.InputPortName)
                               ?? inNode.inputContainer.Children().OfType<Port>().FirstOrDefault();

                    if (outPort != null && inPort != null)
                    {
                        // Создаем линк и добавляем на граф
                        var edge = outPort.ConnectTo(inPort);
                        graphView.AddElement(edge);
                    }
                }
            }
        }

        private void SetOrigin(NodeView node, Vector2 origin)
        {
            node.style.left = origin.x;
            node.style.top = origin.y;
        }
    }

    private QuestSearchWindow _searchWindow;
    private Label _warningLabel;
    private InspectorView _inspectorView;
    private QuestView _questView;
    private ScrollView _scrollView;
    private Label _currentQuestLabel;
    private string _previousQuestPath;
    private IVisualElementScheduledItem _warningLabelSchedule;

    public Quest CurrentQuest => _questView.Quest;

    public QuestGraphView()
    {
        Insert(0, new GridBackground());

        this.AddManipulator(new ContentZoomer());
        this.AddManipulator(new ContentDragger());
        this.AddManipulator(new SelectionDragger());
        this.AddManipulator(new RectangleSelector());

        var helpLabel = new Label();
        helpLabel.text = "(Ctrl+S) Сохранить текущий квест";
        _currentQuestLabel = new Label();

        RegisterCallback<KeyDownEvent>(OnKeyDown);

        Add(helpLabel);
        Add(_currentQuestLabel);

        var styleSheet = AssetDatabase.LoadAssetAtPath<StyleSheet>("Assets/Editor/QuestEditor.uss");
        styleSheets.Add(styleSheet);

        _searchWindow = ScriptableObject.CreateInstance<QuestSearchWindow>();
        _searchWindow.Init(this);

        nodeCreationRequest = context =>
        {
            SearchWindow.Open(new SearchWindowContext(context.screenMousePosition), _searchWindow);
        };
    }

    public void Init(TreeView view, InspectorView inspectorView)
    {
        _inspectorView = inspectorView;
        _scrollView = view.Q<ScrollView>();
    }

    public void OpenQuest(Quest quest, string path)
    {
        if (_questView == null)
        {
            _questView = new QuestView();
            AddElement(_questView);
        }
        else
        {
            SaveGraphView(_previousQuestPath);
        }

        _previousQuestPath = path;
        _currentQuestLabel.text = $"Текущий квест: {quest.name}";

        graphViewChanged -= OnGraphViewChanged;
        DeleteElements(graphElements);

        _questView.SetInstance(quest);
        graphViewChanged += OnGraphViewChanged;

        var loader = new QuestGraphLoader(graphElements, path);
        var loadedNodes = new Dictionary<int, NodeView>();

        loader.LoadPosition(_questView);
        loadedNodes[_questView.InstanceID] = _questView;

        if (quest.Tasks != null)
        {
            foreach (var task in quest.Tasks)
            {
                var view = CreateTaskView(task);
                loader.LoadPosition(view);
                loadedNodes[view.InstanceID] = view;
            }
        }

        AddElement(_questView);

        loader.ConnectEdges(this, loadedNodes);
    }

    public override List<Port> GetCompatiblePorts(Port startPort, NodeAdapter nodeAdapter)
    {
        return ports.Where(endPort => 
            endPort.direction != startPort.direction &&
            endPort.node != startPort.node).ToList();
    }

    public override void BuildContextualMenu(ContextualMenuPopulateEvent populateEvent)
    {
        if (_questView == null)
        {
            ShowQuestRequiredWarning();
            return;
        }

        base.BuildContextualMenu(populateEvent);
    }

    private void ShowQuestRequiredWarning()
    {
        CreateWarningLabel();

        if (_warningLabelSchedule != null && _warningLabelSchedule.isActive)
            return;

        _warningLabel.style.visibility = Visibility.Visible;

        _scrollView.style.borderBottomColor = Color.red;
        _scrollView.style.borderRightColor = Color.red;
        _scrollView.style.borderTopColor = Color.red;
        _scrollView.style.borderLeftColor = Color.red;

        _scrollView.style.borderBottomWidth = 3;
        _scrollView.style.borderTopWidth = 3;
        _scrollView.style.borderRightWidth = 3;
        _scrollView.style.borderLeftWidth = 3;

        _warningLabelSchedule = _warningLabel.schedule.Execute(() => {
            _warningLabel.style.visibility = Visibility.Hidden;
            _scrollView.style.borderBottomColor = StyleKeyword.Null;
            _scrollView.style.borderRightColor = StyleKeyword.Null;
            _scrollView.style.borderTopColor = StyleKeyword.Null;
            _scrollView.style.borderLeftColor = StyleKeyword.Null;

            _scrollView.style.borderBottomWidth = StyleKeyword.Null;
            _scrollView.style.borderTopWidth = StyleKeyword.Null;
            _scrollView.style.borderRightWidth = StyleKeyword.Null;
            _scrollView.style.borderLeftWidth = StyleKeyword.Null;
            _warningLabelSchedule = null;
        }).StartingIn(2000);
    }

    private void CreateWarningLabel()
    {
        if (_warningLabel != null) 
            return;

        _warningLabel = new Label("Сначала выберите или создайте квест!")
        {
            style =
            {
                position = Position.Relative,
                alignSelf = Align.Center,
                alignContent = Align.Center,
                backgroundColor = new Color(0.1f, 0.1f, 0.1f, 0.8f),
                color = Color.red,
                fontSize = 20,
                paddingBottom = 10, paddingTop = 10, paddingLeft = 20, paddingRight = 20,
                borderBottomLeftRadius = 5, borderBottomRightRadius = 5,
                borderTopLeftRadius = 5, borderTopRightRadius = 5,
                visibility = Visibility.Hidden,
            }
        };
        Add(_warningLabel);
    }

    public void CreateTask(Type type, Vector2 position)
    {
        var task = ScriptableObject.CreateInstance(type) as Task;

        _questView.AddTask(task);
        EditorUtility.SetDirty(task);

        var view = CreateTaskView(task);
        view.SetPosition(new Rect(position, Vector2.zero));
    }

    private TaskView CreateTaskView(Task task)
    {
        var taskView = new TaskView(task);
        AddElement(taskView);

        return taskView;
    }

    private GraphViewChange OnGraphViewChanged(GraphViewChange changes)
    {
        if (changes.elementsToRemove != null)
        {
            foreach (var element in changes.elementsToRemove)
            {
                if (element is TaskView view)
                {
                    _inspectorView.ClearIfCurrentObjectEquals(view.Task);
                    _questView.RemoveTask(view);
                }
            }
        }

        return changes;
    }

    private void OnKeyDown(KeyDownEvent keydownEvent)
    {
        if (keydownEvent.actionKey && keydownEvent.keyCode == KeyCode.S)
        {
            if (!string.IsNullOrEmpty(_previousQuestPath) && _questView != null)
            {
                SaveGraphView(_previousQuestPath);
                Debug.Log($"Quest save complete: {_previousQuestPath}");
            }

            keydownEvent.StopPropagation();
        }
    }

    public void ClearGraph()
    {
        RemoveElement(_questView);
    }

#if UNITY_EDITOR
    public void OnEditorUpdate()
    {
        if (EditorApplication.isPlaying)
        {
            foreach (var node in nodes)
            {
                if (node is TaskView taskView)
                    taskView.UpdateRuntimeVisuals();
            }
        }
    }

    public void OnPlayModeStateChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.EnteredEditMode)
            return;

        foreach (var node in nodes)
        {
            if (node is TaskView taskView)
                taskView.ClearRuntimeVisuals();
        }
    }
#endif

    private void SaveGraphView(string path)
    {
        if (!_questView.IsValid)
            return;

        var saveData = new GraphSaveData();

        saveData.NodePositions.Add(_questView.InstanceID, new Vector2(_questView.style.left.value.value, _questView.style.top.value.value));

        foreach (var element in graphElements)
        {
            if (element is TaskView view)
            {
                saveData.NodePositions[view.InstanceID] = new Vector2(view.style.left.value.value, view.style.top.value.value);
            }
            else if (element is Edge edge)
            {
                var outNode = edge.output.node as NodeView;
                var inNode = edge.input.node as NodeView;

                if (outNode != null && inNode != null)
                {
                    saveData.Edges.Add(new EdgeSaveData
                    {
                        OutputNodeId = outNode.InstanceID,
                        OutputPortName = edge.output.portName,
                        InputNodeId = inNode.InstanceID,
                        InputPortName = edge.input.portName
                    });
                }
            }
        }

        var json = JsonConvert.SerializeObject(saveData, Formatting.Indented, new JsonSerializerSettings()
        {
            ReferenceLoopHandling = ReferenceLoopHandling.Ignore,
        });

        File.WriteAllText($"Assets/Editor/Saves/{path}.dat", json);
        AssetDatabase.SaveAssets();
    }
}