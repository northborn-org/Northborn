using System.Collections.Generic;
using UnityEditor.Experimental.GraphView;
using UnityEngine;
using UnityEngine.UIElements;

public class QuestNode : Node
{
    private List<Port> _ports;
    private string _name;
    private string _description;

    public IEnumerable<Port> Ports => _ports;
    public string Name => _name;
    public string Description => _description;

    public static readonly string DefaultName = "NewQuest";

    public QuestNode(Vector2 position)
    {
        _ports = new List<Port>();
        _name = DefaultName;

        Init(position);
    }

    public QuestNode(Vector2 position, string name, string description)
    {
        _ports = new List<Port>();
        _name = name;
        _description = description;

        Init(position);
    }

    private void Init(Vector2 position)
    {
        SetPosition(new Rect(position, Vector2.zero));

        var field = new TextField() 
        {
            value = _name,
        };

        field.RegisterValueChangedCallback(callback => _name = callback.newValue);

        var button = new Button()
        { 
            text = "Add Task", 
            clickable = new Clickable(_ => BuildTaskPort())
        };

        var descriptionField = new TextField()
        {
            value = _description,
        };
        descriptionField.RegisterValueChangedCallback(callback => _description = callback.newValue);    

        titleContainer.Insert(0, field);
        mainContainer.Add(descriptionField);
        mainContainer.Add(button);
    }

    public Port BuildTaskPort()
    {
        return null;
    }
}