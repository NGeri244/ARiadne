using System.Collections.Generic;
using UnityEngine;
using ZXing;
using ZXing.QrCode.Internal;

// The black and white squares of a QR code.
public class QrModules
{
    readonly bool[] dark;

    public QrModules(int size)
    {
        Size = size;
        dark = new bool[size * size];
    }

    public int Size { get; }

    // Row 0 is the top row.
    public bool this[int column, int row]
    {
        get => dark[row * Size + column];
        set => dark[row * Size + column] = value;
    }
}

// Turns map data into a QR code. QrReader does the opposite.
public static class QrGraphCodec
{
    // Larger codes get hard to read from a normal reading distance.
    public const int MaxModules = 145;

    const int QuietModules = 4;
    const int PixelsPerModule = 6;

    const string Latin = "ISO-8859-1";

    static readonly Dictionary<EncodeHintType, object> WriteHints = new Dictionary<EncodeHintType, object>
    {
        { EncodeHintType.CHARACTER_SET, Latin },
        { EncodeHintType.DISABLE_ECI, true }
    };

    // Uses the stronger error correction while the code stays small, and the lighter one for big maps.
    public static QrModules Create(byte[] data)
    {
        return Create(data, ErrorCorrectionLevel.M) ?? Create(data, ErrorCorrectionLevel.L);
    }

    static QrModules Create(byte[] data, ErrorCorrectionLevel level)
    {
        // Latin-1 maps every byte to one character, so binary data passes through unchanged.
        var text = new System.Text.StringBuilder(data.Length);
        for (int i = 0; i < data.Length; i++)
            text.Append((char)data[i]);

        ByteMatrix matrix;
        try
        {
            matrix = Encoder.encode(text.ToString(), level, WriteHints).Matrix;
        }
        catch (WriterException)
        {
            return null;
        }

        if (matrix.Width > MaxModules)
            return null;

        var modules = new QrModules(matrix.Width);
        for (int row = 0; row < matrix.Height; row++)
        {
            for (int column = 0; column < matrix.Width; column++)
                modules[column, row] = matrix[column, row] == 1;
        }

        return modules;
    }

    public static Texture2D ToTexture(QrModules modules)
    {
        int side = (modules.Size + QuietModules * 2) * PixelsPerModule;
        var pixels = new Color32[side * side];
        var white = new Color32(255, 255, 255, 255);
        var black = new Color32(0, 0, 0, 255);

        for (int y = 0; y < side; y++)
        {
            // Unity stores the bottom row first.
            int row = modules.Size - 1 - (y / PixelsPerModule - QuietModules);
            for (int x = 0; x < side; x++)
            {
                int column = x / PixelsPerModule - QuietModules;
                bool inside = row >= 0 && row < modules.Size && column >= 0 && column < modules.Size;
                pixels[y * side + x] = inside && modules[column, row] ? black : white;
            }
        }

        var texture = new Texture2D(side, side, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        texture.SetPixels32(pixels);
        texture.Apply(false, false);
        return texture;
    }
}
