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

    // True while the direction of the starting wall is only known by eye.
    public bool rough;
}

// A map that was read from a QR code.
public class MapScan
{
    const string JsonPrefix = "ARIADNE1\n";
    const string TextPrefix = "ARIADNE2\n";
    const int PointFields = 5;
    const int LinkFields = 2;

    public GraphPoint[] points;
    public GraphLink[] links;

    // Width of the printed code. Zero for a code on a screen, which says nothing about the place.
    public float printedMeters;

    // Also reads the text codes made by earlier versions.
    public static bool TryRead(byte[] data, out MapScan scan)
    {
        scan = new MapScan();
        if (MapCode.TryDecode(data, out scan.points, out scan.links, out int millimeters))
        {
            scan.printedMeters = millimeters / 1000f;
            return true;
        }

        string text = Encoding.UTF8.GetString(data);
        if (text.StartsWith(JsonPrefix, StringComparison.Ordinal))
        {
            if (!GraphFile.TryParse(text.Substring(JsonPrefix.Length), out GraphDocument document))
                return false;

            scan.points = document.points;
            scan.links = document.links;
            return true;
        }

        return text.StartsWith(TextPrefix, StringComparison.Ordinal) && scan.ReadLines(text.Substring(TextPrefix.Length));
    }

    bool ReadLines(string text)
    {
        var pointList = new List<GraphPoint>();
        var linkList = new List<GraphLink>();
        string[] lines = text.Split('\n');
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

    static bool TryReadCentimeters(string field, out float meters)
    {
        bool valid = int.TryParse(field, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int centimeters);
        meters = centimeters / 100f;
        return valid;
    }
}

public static class GraphFile
{
    public static bool Exists => File.Exists(Path);

    public static void Save(GraphPoint[] points, GraphLink[] links, bool rough)
    {
        var document = new GraphDocument { points = points, links = links, rough = rough };
        File.WriteAllText(Path, JsonUtility.ToJson(document));
    }

    public static bool TryLoad(out GraphDocument document)
    {
        document = null;
        return Exists && TryParse(File.ReadAllText(Path), out document);
    }

    public static bool TryParse(string json, out GraphDocument document)
    {
        document = null;
        if (string.IsNullOrEmpty(json))
            return false;

        document = JsonUtility.FromJson<GraphDocument>(json);
        if (document == null || document.points == null)
            return false;

        document.links = document.links ?? Array.Empty<GraphLink>();
        return true;
    }

    static string Path => System.IO.Path.Combine(Application.persistentDataPath, "graph.json");
}
