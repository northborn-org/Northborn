using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

[UxmlElement]
public partial class InspectorView : VisualElement 
{
    private Editor _editor;
    private Object _object;

    public InspectorView()
    {
        style.paddingLeft = 10;
        style.paddingRight = 10;
        style.paddingTop = 10;
        style.paddingBottom = 10;
        style.backgroundColor = new Color(0.22f, 0.22f, 0.22f, 1f);
    }

    public void Init()
    {
        var headerLabel = new Label("Inspector")
        {
            style = { unityFontStyleAndWeight = FontStyle.Bold, paddingTop = 5, paddingBottom = 5, unityTextAlign = TextAnchor.UpperCenter }
        };
        parent.Insert(parent.IndexOf(this), headerLabel);
    }

    public void Inspect(Object gameObject)
    {
        Clear();

        _object = gameObject;
        _editor = Editor.CreateEditor(_object);
        var container = new IMGUIContainer(() => { _editor.OnInspectorGUI(); });

        Add(container);
    }

    public void ClearIfCurrentObjectEquals(Object gameObject)
    {
        if (_object == gameObject)
            Clear();
    }

    public void ClearInspector() => Clear();
}
