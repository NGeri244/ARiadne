using System;
using System.Collections.Generic;
using UnityEngine;

public class MapManager : MonoBehaviour
{
    readonly Dictionary<string, NavigationNode> nodes = new Dictionary<string, NavigationNode>(8);
    readonly List<NavigationNode> nodeList = new List<NavigationNode>(8);
    readonly List<NavigationNode> destinations = new List<NavigationNode>(4);

    public IReadOnlyDictionary<string, NavigationNode> Nodes => nodes;

    public IReadOnlyList<NavigationNode> AllNodes => nodeList;

    public IReadOnlyList<NavigationNode> Destinations => destinations;

    public event Action GraphChanged;

    void Awake()
    {
        if (GraphFile.TryLoad(out GraphDocument document))
            SetGraph(document.points, document.links);
    }

    public void SetGraph(GraphPoint[] points, GraphLink[] links)
    {
        nodes.Clear();
        nodeList.Clear();
        destinations.Clear();

        if (points != null)
        {
            for (int i = 0; i < points.Length; i++)
            {
                GraphPoint point = points[i];
                if (point == null || string.IsNullOrEmpty(point.id) || nodes.ContainsKey(point.id))
                    continue;

                var node = new NavigationNode(
                    point.id,
                    point.name ?? string.Empty,
                    new Vector3(point.x, 0f, point.z),
                    point.destination != 0);
                AddNode(node);
            }
        }

        if (links != null)
        {
            for (int i = 0; i < links.Length; i++)
            {
                GraphLink link = links[i];
                if (link == null || string.IsNullOrEmpty(link.a) || string.IsNullOrEmpty(link.b) || link.a == link.b)
                    continue;

                if (!nodes.TryGetValue(link.a, out NavigationNode from) || !nodes.TryGetValue(link.b, out NavigationNode to))
                    continue;

                if (HasEdge(from, to.id))
                    continue;

                AddEdge(from, to);
            }
        }

        GraphChanged?.Invoke();
    }

    void AddNode(NavigationNode node)
    {
        nodes.Add(node.id, node);
        nodeList.Add(node);
        if (node.isDestination)
            destinations.Add(node);
    }

    static void AddEdge(NavigationNode a, NavigationNode b)
    {
        float weight = Vector3.Distance(a.position, b.position);
        a.AddEdge(b.id, weight);
        b.AddEdge(a.id, weight);
    }

    static bool HasEdge(NavigationNode node, string targetId)
    {
        List<NavigationEdge> edges = node.edges;
        for (int i = 0; i < edges.Count; i++)
        {
            if (edges[i] != null && edges[i].targetNodeId == targetId)
                return true;
        }

        return false;
    }
}
