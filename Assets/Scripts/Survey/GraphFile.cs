using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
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
    const string JsonPrefix = "ARIADNE1\n";
    const string CompactPrefix = "ARIADNE2\n";
    const int PointFields = 5;
    const int LinkFields = 2;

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

    // QR text has one tab separated line per record, with positions in centimeters:
    // "id x z destination name" for a point and "a b" for a link.
    public static string ToQrText(GraphPoint[] points, GraphLink[] links)
    {
        var text = new StringBuilder(CompactPrefix);
        if (points != null)
        {
            for (int i = 0; i < points.Length; i++)
            {
                GraphPoint point = points[i];
                text.Append(point.id).Append('\t')
                    .Append(ToCentimeters(point.x)).Append('\t')
                    .Append(ToCentimeters(point.z)).Append('\t')
                    .Append(point.destination != 0 ? '1' : '0').Append('\t')
                    .Append(SingleLine(point.name)).Append('\n');
            }
        }

        if (links != null)
        {
            for (int i = 0; i < links.Length; i++)
                text.Append(links[i].a).Append('\t').Append(links[i].b).Append('\n');
        }

        return text.ToString();
    }

    // Also reads the JSON codes made by earlier versions.
    public static bool TryParseQrText(string text, out GraphPoint[] points, out GraphLink[] links)
    {
        points = null;
        links = null;
        if (string.IsNullOrEmpty(text))
            return false;

        if (text.StartsWith(JsonPrefix, StringComparison.Ordinal))
            return TryParse(text.Substring(JsonPrefix.Length), out points, out links);

        if (!text.StartsWith(CompactPrefix, StringComparison.Ordinal))
            return false;

        var pointList = new List<GraphPoint>();
        var linkList = new List<GraphLink>();
        string[] lines = text.Substring(CompactPrefix.Length).Split('\n');
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Length == 0)
                continue;

            string[] fields = lines[i].Split('\t');
            if (fields.Length == LinkFields)
            {
                linkList.Add(new GraphLink { a = fields[0], b = fields[1] });
                continue;
            }

            if (fields.Length != PointFields
                || !TryReadCentimeters(fields[1], out float x)
                || !TryReadCentimeters(fields[2], out float z))
                return false;

            pointList.Add(new GraphPoint
            {
                id = fields[0],
                name = fields[4],
                x = x,
                z = z,
                destination = fields[3] == "1" ? 1 : 0
            });
        }

        points = pointList.ToArray();
        links = linkList.ToArray();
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

    static string ToCentimeters(float meters)
    {
        return Mathf.RoundToInt(meters * 100f).ToString(CultureInfo.InvariantCulture);
    }

    static bool TryReadCentimeters(string field, out float meters)
    {
        bool valid = int.TryParse(field, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int centimeters);
        meters = centimeters / 100f;
        return valid;
    }

    static string SingleLine(string name)
    {
        return (name ?? string.Empty).Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
    }

    static string Path => System.IO.Path.Combine(Application.persistentDataPath, "graph.json");
}
