using System;
using System.IO;
using UnityEngine;

[Serializable]
public class GraphPoint
{
    public string id;
    public string name;
    public float x;
    public float z;
    public int destination;
}

[Serializable]
public class GraphLink
{
    public string a;
    public string b;
}

[Serializable]
public class GraphDocument
{
    public GraphPoint[] points;
    public GraphLink[] links;
}

public static class GraphFile
{
    public const string Prefix = "ARIADNE1\n";
    public const int MaxQrCharacters = 1500;

    public static string ToJson(GraphPoint[] points, GraphLink[] links)
    {
        var document = new GraphDocument
        {
            points = points ?? Array.Empty<GraphPoint>(),
            links = links ?? Array.Empty<GraphLink>()
        };
        return JsonUtility.ToJson(document);
    }

    public static bool TryParse(string json, out GraphPoint[] points, out GraphLink[] links)
    {
        points = null;
        links = null;
        if (string.IsNullOrEmpty(json))
            return false;

        GraphDocument document = JsonUtility.FromJson<GraphDocument>(json);
        if (document == null || document.points == null)
            return false;

        points = document.points;
        links = document.links ?? Array.Empty<GraphLink>();
        return true;
    }

    public static void Save(GraphPoint[] points, GraphLink[] links)
    {
        File.WriteAllText(Path, ToJson(points, links));
    }

    public static bool TryLoad(out GraphPoint[] points, out GraphLink[] links)
    {
        points = null;
        links = null;
        if (!File.Exists(Path))
            return false;

        return TryParse(File.ReadAllText(Path), out points, out links);
    }

    static string Path => System.IO.Path.Combine(Application.persistentDataPath, "graph.json");
}
