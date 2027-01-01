using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;
using UnityEngine;

// Packs a map into as few bytes as possible, because fewer bytes make a code that is easier to scan.
public static class MapCode
{
    const byte Mark0 = (byte)'A';
    const byte Mark1 = (byte)'R';
    const byte Version = 3;
    const float CellMeters = 0.02f;
    const int MaxPoints = 2000;
    const string AutoName = "Point ";

    // The printed width is stored too, so the reader can measure the distance. Zero stands for a code on a screen.
    public static byte[] Encode(GraphPoint[] points, GraphLink[] links, int printedMillimeters)
    {
        var index = new Dictionary<string, int>();
        for (int i = 0; i < points.Length; i++)
            index[points[i].id] = i;

        using (var stream = new MemoryStream())
        {
            stream.WriteByte(Mark0);
            stream.WriteByte(Mark1);
            stream.WriteByte(Version);
            WriteNumber(stream, printedMillimeters);
            WriteNumber(stream, points.Length);

            var names = new StringBuilder();
            int lastX = 0;
            int lastZ = 0;
            for (int i = 0; i < points.Length; i++)
            {
                // Neighbors are close to each other, so the difference takes less space than the position.
                int x = Mathf.RoundToInt(points[i].x / CellMeters);
                int z = Mathf.RoundToInt(points[i].z / CellMeters);
                WriteSigned(stream, x - lastX);
                WriteSigned(stream, z - lastZ);
                lastX = x;
                lastZ = z;

                if (i > 0)
                    names.Append('\n');
                names.Append(points[i].destination != 0 ? '+' : '-');
                string name = points[i].name ?? string.Empty;
                if (name != AutoName + (i + 1))
                    names.Append(name.Replace('\n', ' '));
            }

            var pairs = new List<(int from, int to)>();
            for (int i = 0; i < links.Length; i++)
            {
                if (index.TryGetValue(links[i].a, out int a) && index.TryGetValue(links[i].b, out int b) && a != b)
                    pairs.Add((Math.Max(a, b), Math.Min(a, b)));
            }

            pairs.Sort();
            WriteNumber(stream, pairs.Count);
            int last = 0;
            for (int i = 0; i < pairs.Count; i++)
            {
                WriteNumber(stream, pairs[i].from - last);
                WriteNumber(stream, pairs[i].from - pairs[i].to);
                last = pairs[i].from;
            }

            byte[] text = Encoding.UTF8.GetBytes(names.ToString());
            using (var packed = new DeflateStream(stream, System.IO.Compression.CompressionLevel.Optimal, true))
                packed.Write(text, 0, text.Length);

            return stream.ToArray();
        }
    }

    public static bool TryDecode(byte[] data, out GraphPoint[] points, out GraphLink[] links, out int printedMillimeters)
    {
        points = null;
        links = null;
        printedMillimeters = 0;
        if (data == null || data.Length < 5 || data[0] != Mark0 || data[1] != Mark1 || data[2] != Version)
            return false;

        try
        {
            using (var stream = new MemoryStream(data, 3, data.Length - 3))
            {
                printedMillimeters = ReadNumber(stream);
                int count = ReadNumber(stream);
                if (count > MaxPoints)
                    return false;

                points = new GraphPoint[count];
                int x = 0;
                int z = 0;
                for (int i = 0; i < count; i++)
                {
                    x += ReadSigned(stream);
                    z += ReadSigned(stream);
                    points[i] = new GraphPoint { id = "n" + (i + 1), x = x * CellMeters, z = z * CellMeters };
                }

                int linkCount = ReadNumber(stream);
                if (linkCount > MaxPoints * 8)
                    return false;

                links = new GraphLink[linkCount];
                int from = 0;
                for (int i = 0; i < linkCount; i++)
                {
                    from += ReadNumber(stream);
                    int to = from - ReadNumber(stream);
                    if (from >= count || to < 0)
                        return false;
                    links[i] = new GraphLink { a = points[to].id, b = points[from].id };
                }

                string text;
                using (var packed = new DeflateStream(stream, CompressionMode.Decompress))
                using (var reader = new StreamReader(packed, Encoding.UTF8))
                    text = reader.ReadToEnd();

                string[] names = text.Split('\n');
                if (names.Length < count)
                    return false;

                for (int i = 0; i < count; i++)
                {
                    points[i].destination = names[i].StartsWith("+", StringComparison.Ordinal) ? 1 : 0;
                    points[i].name = names[i].Length > 1 ? names[i].Substring(1) : AutoName + (i + 1);
                }

                return true;
            }
        }
        catch (Exception exception) when (exception is IOException || exception is InvalidDataException)
        {
            // A damaged code is treated like a foreign one.
            points = null;
            links = null;
            return false;
        }
    }

    static void WriteNumber(Stream stream, int value)
    {
        uint rest = (uint)value;
        while (rest >= 0x80)
        {
            stream.WriteByte((byte)(rest | 0x80));
            rest >>= 7;
        }

        stream.WriteByte((byte)rest);
    }

    static int ReadNumber(Stream stream)
    {
        uint value = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            int next = stream.ReadByte();
            if (next < 0)
                throw new EndOfStreamException();

            value |= (uint)(next & 0x7f) << shift;
            if (next < 0x80)
                return (int)(value & int.MaxValue);
        }

        throw new InvalidDataException();
    }

    static void WriteSigned(Stream stream, int value)
    {
        WriteNumber(stream, (value << 1) ^ (value >> 31));
    }

    static int ReadSigned(Stream stream)
    {
        int value = ReadNumber(stream);
        return (value >> 1) ^ -(value & 1);
    }
}
