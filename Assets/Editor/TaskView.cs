using System.Reflection;
using TheNorth.Attributes;
using TheNorth.Quest.Tasks;
using UnityEditor.Experimental.GraphView;
using UnityEngine;

public class TaskView : NodeView
{
    private Task _task;
    private Port _input;
    private Port _output;
    private string _description;

    public Task Task => _task;
    public override int InstanceID { get => _task.GetInstanceID(); }

    public TaskView(Task task)
    {
        _task = task;

        var attribute = task.GetType().GetCustomAttribute<TaskInfoAttribute>();
        var taskWordFormat = "Task";
        var name = string.IsNullOrEmpty(attribute.Name) ? task.GetType().Name : attribute.Name;

        if (name.EndsWith(taskWordFormat))
            name = name.Substring(0, name.Length - taskWordFormat.Length).TrimEnd();

        title = name;

        CreatePorts();
    }

    public override void OnSelected()
    {
        base.OnSelected();

        QuestEditor.Instance.Inspect(_task);
    }

    private void CreatePorts()
    {
        _input = InstantiatePort(Orientation.Horizontal,
            Direction.Input,
            Port.Capacity.Single,
        typeof(bool));

        _output = InstantiatePort(Orientation.Horizontal,
            Direction.Output,
            Port.Capacity.Single,
            typeof(bool));

        _input.portName = "Begin";
        _output.portName = "Next";

        inputContainer.Add(_input);
        outputContainer.Add(_output);
    }

#if UNITY_EDITOR
    public void UpdateRuntimeVisuals()
    {
        if (_task != null && _task.IsRunning)
            mainContainer.style.backgroundColor = Color.green;
        else
            ClearRuntimeVisuals();
    }

    public void ClearRuntimeVisuals()
    {
        mainContainer.style.backgroundColor = Color.clear;
    }
#endif
}
