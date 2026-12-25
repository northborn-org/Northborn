using TheNorth.Quest;
using TheNorth.Quest.Tasks;
using UnityEditor;
using UnityEditor.Experimental.GraphView;

public class QuestView : NodeView
{
    private Quest _quest;
    private Port _output;

    public QuestView() => CreatePorts();

    public bool IsValid => _quest != null;
    public Quest Quest => _quest;
    public override int InstanceID { get => _quest.GetInstanceID(); }

    public void SetInstance(Quest quest)
    {
        _quest = quest;
        title = _quest.name;
    }

    public void AddTask(Task task)
    {
        _quest.AddTask(task);

        AssetDatabase.AddObjectToAsset(task, _quest);
        AssetDatabase.SaveAssets();
    }

    public void RemoveTask(TaskView view)
    {
        _quest.RemoveTask(view.Task);

        AssetDatabase.RemoveObjectFromAsset(view.Task);
        AssetDatabase.SaveAssets();
    }

    public override void OnSelected()
    {
        base.OnSelected();

        QuestEditor.Instance.Inspect(_quest);
    }

    public override void OnUnselected()
    {
        base.OnUnselected();

        title = _quest.name;
    }

    private void CreatePorts()
    {
        _output = InstantiatePort(Orientation.Horizontal,
            Direction.Output,
            Port.Capacity.Single,
            typeof(bool));

        _output.portName = "";

        outputContainer.Add(_output);
    }
}