using System.Collections.Generic;
using UnityEngine;

public class ArkNodeConnectionsRenderer : MonoBehaviour
{
    [Tooltip("A dedicated visual-only LineRenderer object or prefab. Its hierarchy must not contain Ark nodes or connection renderers.")]
    [SerializeField] private LineRenderer lineSample;
    [SerializeField] private Transform linesParent;
    [SerializeField] private Color accessColor = Color.green;
    [SerializeField] private Color accessDeniedColor = Color.red;

    private readonly List<Connection> _connections = new List<Connection>();
    private bool _warnedMissingSample;
    private bool _warnedInvalidSample;

    private sealed class Connection
    {
        public readonly ArkNode Parent;
        public readonly ArkNode Child;
        public readonly LineRenderer Line;

        public Connection(ArkNode parent, ArkNode child, LineRenderer line)
        {
            Parent = parent;
            Child = child;
            Line = line;
        }
    }

    private void OnEnable()
    {
        ArkNode.NodesChanged += RebuildConnections;
        ArkNode.ArkStateUpdated += RefreshColors;
        RebuildConnections();
    }

    private void OnDisable()
    {
        ArkNode.NodesChanged -= RebuildConnections;
        ArkNode.ArkStateUpdated -= RefreshColors;
        ClearConnections();
    }

    public void RebuildConnections()
    {
        ClearConnections();
        if (!isActiveAndEnabled)
            return;

        if (lineSample == null)
        {
            if (!_warnedMissingSample)
            {
                Debug.LogWarning("Ark node connections need a LineRenderer sample.", this);
                _warnedMissingSample = true;
            }
            return;
        }

        Transform container = linesParent != null ? linesParent : transform;
        if (transform.IsChildOf(lineSample.transform) || container.IsChildOf(lineSample.transform)
            || lineSample.GetComponentInChildren<ArkNodeConnectionsRenderer>(true) != null
            || lineSample.GetComponentInChildren<ArkNode>(true) != null)
        {
            if (!_warnedInvalidSample)
            {
                Debug.LogWarning("Ark node line sample must be a separate visual-only object, without Ark nodes or connection renderers. The line container must be outside its hierarchy.", this);
                _warnedInvalidSample = true;
            }
            return;
        }

        // A scene template must stay hidden; prefab assets must remain untouched.
        if (lineSample.gameObject.scene.IsValid())
            lineSample.enabled = false;

        var registeredNodes = new HashSet<ArkNode>();
        IReadOnlyList<ArkNode> nodes = ArkNode.Nodes;
        for (int i = 0; i < nodes.Count; i++)
        {
            ArkNode node = nodes[i];
            if (node != null && node.isActiveAndEnabled)
                registeredNodes.Add(node);
        }

        var uniqueParents = new HashSet<ArkNode>();
        foreach (ArkNode child in registeredNodes)
        {
            uniqueParents.Clear();
            IReadOnlyList<ArkNode> parents = child.ParentControllingNodes;
            if (parents == null)
                continue;

            for (int i = 0; i < parents.Count; i++)
            {
                ArkNode parent = parents[i];
                if (parent == null || parent == child || !registeredNodes.Contains(parent)
                    || !uniqueParents.Add(parent))
                    continue;

                LineRenderer line = Instantiate(lineSample, container, false);
                line.name = parent.name + " -> " + child.name;
                line.useWorldSpace = true;
                line.loop = false;
                line.positionCount = 2;
                line.gameObject.SetActive(true);
                line.enabled = true;

                var connection = new Connection(parent, child, line);
                _connections.Add(connection);
                UpdatePositions(connection);
                UpdateColor(connection);
            }
        }
    }

    private void LateUpdate()
    {
        for (int i = 0; i < _connections.Count; i++)
        {
            Connection connection = _connections[i];
            if (connection.Line == null)
                continue;

            if (connection.Parent == null || connection.Child == null)
            {
                connection.Line.enabled = false;
                continue;
            }

            UpdatePositions(connection);
        }
    }

    private void RefreshColors()
    {
        for (int i = 0; i < _connections.Count; i++)
        {
            Connection connection = _connections[i];
            if (connection.Line != null && connection.Parent != null)
                UpdateColor(connection);
        }
    }

    private static void UpdatePositions(Connection connection)
    {
        connection.Line.SetPosition(0, connection.Parent.transform.position);
        connection.Line.SetPosition(1, connection.Child.transform.position);
    }

    private void UpdateColor(Connection connection)
    {
        Color color = connection.Parent.IsActive ? accessColor : accessDeniedColor;
        connection.Line.startColor = color;
        connection.Line.endColor = color;
    }

    private void ClearConnections()
    {
        for (int i = 0; i < _connections.Count; i++)
        {
            LineRenderer line = _connections[i].Line;
            if (line == null)
                continue;

            line.enabled = false;
            line.gameObject.SetActive(false);
            if (Application.isPlaying)
                Destroy(line.gameObject);
            else
                DestroyImmediate(line.gameObject);
        }
        _connections.Clear();
    }
}
