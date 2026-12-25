using UnityEditor.Experimental.GraphView;

public abstract class NodeView : Node
{
    public abstract int InstanceID { get; }
}