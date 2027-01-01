using System;
using System.Collections.Generic;
using UnityEngine;
using ZXing;
using ZXing.Common;
using ZXing.QrCode.Internal;

// What was found in one camera image.
public class QrReading
{
    public byte[] data;
    public int modules;

    // Positions in the image, in pixels.
    public Vector2 topLeft;
    public Vector2 topRight;
    public Vector2 bottomLeft;
    public Vector2 alignment;
}

// Reads QR codes from a grayscale image whose first row is at the top.
// ZXing finds the three big corner patterns and corrects errors. The steps between are done here, because ZXing often
// miscounts the squares of large codes and rounds the corners to whole pixels, which is too coarse for measuring.
public class QrReader
{
    // Distance in modules that covers the dark middle of a pattern and the white ring around it, but nothing further out.
    const float FinderReach = 2.3f;
    const float AlignmentReach = 1.25f;

    const int FinderOffset = 7;
    const int MinModules = 25;
    const int MaxModules = 177;
    const float SearchModules = 9f;
    const int ThresholdReach = 3;
    const int TimingStepsPerModule = 6;

    static readonly Dictionary<DecodeHintType, object> Hints = new Dictionary<DecodeHintType, object>
    {
        { DecodeHintType.CHARACTER_SET, "ISO-8859-1" },
        { DecodeHintType.TRY_HARDER, true }
    };

    // Stops ZXing after the corner patterns and keeps them.
    sealed class CornerFinder : Detector
    {
        public FinderPatternInfo Corners { get; private set; }

        public CornerFinder(BitMatrix image)
            : base(image)
        {
        }

        protected override DetectorResult processFinderPatternInfo(FinderPatternInfo info)
        {
            Corners = info;
            return null;
        }
    }

    readonly byte[] image;
    readonly int width;
    readonly int height;

    QrReader(byte[] luminance, int width, int height)
    {
        image = luminance;
        this.width = width;
        this.height = height;
    }

    // Safe to call from a background thread. Returns null when there is no readable code.
    public static QrReading Read(byte[] luminance, int width, int height)
    {
        var reader = new QrReader(luminance, width, height);
        var source = new PlanarYUVLuminanceSource(luminance, width, height, 0, 0, width, height, false);

        // The first method copes better with shadows, the second one finds some codes that the first one misses.
        return reader.Read(new HybridBinarizer(source)) ?? reader.Read(new GlobalHistogramBinarizer(source));
    }

    QrReading Read(Binarizer binarizer)
    {
        BitMatrix bits = new BinaryBitmap(binarizer).BlackMatrix;
        if (bits == null)
            return null;

        var finder = new CornerFinder(bits);
        finder.detect(Hints);
        FinderPatternInfo corners = finder.Corners;
        if (corners == null)
            return null;

        float module = (corners.TopLeft.EstimatedModuleSize + corners.TopRight.EstimatedModuleSize
            + corners.BottomLeft.EstimatedModuleSize) / 3f;
        var reading = new QrReading
        {
            topLeft = Sharpen(ToVector(corners.TopLeft), module * FinderReach),
            topRight = Sharpen(ToVector(corners.TopRight), module * FinderReach),
            bottomLeft = Sharpen(ToVector(corners.BottomLeft), module * FinderReach)
        };

        foreach (int modules in SizeCandidates(reading, module))
        {
            reading.modules = modules;
            if (!FindAlignment(reading))
                continue;

            DecoderResult decoded = new Decoder().decode(Sample(reading), Hints);
            if (decoded == null || decoded.ByteSegments == null)
                continue;

            reading.data = Join(decoded.ByteSegments);
            return reading;
        }

        return null;
    }

    // The dotted timing lines between the corner patterns tell how many modules a side has.
    List<int> SizeCandidates(QrReading reading, float module)
    {
        Vector2 across = reading.topRight - reading.topLeft;
        Vector2 down = reading.bottomLeft - reading.topLeft;
        var sizes = new List<int>(6);
        AddSize(sizes, CountTiming(reading.topLeft, across, down, module));
        AddSize(sizes, CountTiming(reading.topLeft, down, across, module));

        int estimate = Mathf.RoundToInt((across.magnitude + down.magnitude) * 0.5f / module) + FinderOffset;
        AddSize(sizes, estimate);
        AddSize(sizes, estimate + 4);
        AddSize(sizes, estimate - 4);
        return sizes;
    }

    // Side lengths of QR codes are always 4n + 1.
    static void AddSize(List<int> sizes, int modules)
    {
        modules = Mathf.RoundToInt((modules - 1) / 4f) * 4 + 1;
        if (modules >= MinModules && modules <= MaxModules && !sizes.Contains(modules))
            sizes.Add(modules);
    }

    // Counts the changes between dark and light along one timing line.
    int CountTiming(Vector2 corner, Vector2 along, Vector2 aside, float module)
    {
        Vector2 step = along * (1f / along.magnitude);
        Vector2 start = corner + aside * (3f * module / aside.magnitude) + step * (4f * module);
        float length = along.magnitude - 8f * module;
        int samples = Mathf.RoundToInt(length / module * TimingStepsPerModule);
        if (samples < TimingStepsPerModule)
            return 0;

        float low = 255f;
        float high = 0f;
        for (int i = 0; i <= samples; i++)
        {
            float value = Light(start + step * (length * i / samples));
            low = Mathf.Min(low, value);
            high = Mathf.Max(high, value);
        }

        // Two thresholds keep noise from counting as a change.
        float middle = (low + high) * 0.5f;
        float margin = (high - low) * 0.1f;
        bool dark = false;
        int changes = 0;
        for (int i = 0; i <= samples; i++)
        {
            float value = Light(start + step * (length * i / samples));
            if (dark ? value > middle + margin : value < middle - margin)
            {
                dark = !dark;
                changes++;
            }
        }

        return changes + 15;
    }

    // Looks for the small square near the fourth corner. Perspective moves it away from its expected place.
    bool FindAlignment(QrReading reading)
    {
        float span = reading.modules - FinderOffset;
        Vector2 across = (reading.topRight - reading.topLeft) * (1f / span);
        Vector2 down = (reading.bottomLeft - reading.topLeft) * (1f / span);
        Vector2 expected = reading.topLeft + (across + down) * (reading.modules - 10f);

        float best = 0f;
        Vector2 found = expected;
        for (float y = -SearchModules; y <= SearchModules; y += 0.5f)
        {
            for (float x = -SearchModules; x <= SearchModules; x += 0.5f)
            {
                Vector2 point = expected + across * x + down * y;
                float score = AlignmentScore(point, across, down) - (x * x + y * y) * 0.05f;
                if (score > best)
                {
                    best = score;
                    found = point;
                }
            }
        }

        if (best <= 0f)
            return false;

        reading.alignment = Sharpen(found, Mathf.Min(across.magnitude, down.magnitude) * AlignmentReach);
        return true;
    }

    // Dark middle, light ring, dark ring.
    float AlignmentScore(Vector2 point, Vector2 across, Vector2 down)
    {
        float dark = 0f;
        float light = 0f;
        for (int y = -2; y <= 2; y++)
        {
            for (int x = -2; x <= 2; x++)
            {
                float value = Light(point + across * x + down * y);
                if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) == 1)
                    light += value;
                else
                    dark += value;
            }
        }

        return light / 8f - dark / 17f;
    }

    bool[][] Sample(QrReading reading)
    {
        int size = reading.modules;
        float far = size - 3.5f;
        float near = size - 6.5f;
        PerspectiveTransform toImage = PerspectiveTransform.quadrilateralToQuadrilateral(
            3.5f, 3.5f, far, 3.5f, near, near, 3.5f, far,
            reading.topLeft.x, reading.topLeft.y, reading.topRight.x, reading.topRight.y,
            reading.alignment.x, reading.alignment.y, reading.bottomLeft.x, reading.bottomLeft.y);

        var values = new float[size, size];
        var points = new float[10];
        for (int row = 0; row < size; row++)
        {
            for (int column = 0; column < size; column++)
            {
                float x = column + 0.5f;
                float y = row + 0.5f;
                points[0] = x;
                points[1] = y;
                points[2] = x - 0.2f;
                points[3] = y - 0.2f;
                points[4] = x + 0.2f;
                points[5] = y - 0.2f;
                points[6] = x - 0.2f;
                points[7] = y + 0.2f;
                points[8] = x + 0.2f;
                points[9] = y + 0.2f;
                toImage.transformPoints(points);

                float sum = 0f;
                for (int i = 0; i < points.Length; i += 2)
                    sum += Light(new Vector2(points[i], points[i + 1]));
                values[row, column] = sum;
            }
        }

        // Each module is compared with its neighborhood, so a shadow across the page does no harm.
        var dark = new bool[size][];
        for (int row = 0; row < size; row++)
        {
            dark[row] = new bool[size];
            for (int column = 0; column < size; column++)
            {
                float low = float.MaxValue;
                float high = float.MinValue;
                for (int y = Math.Max(0, row - ThresholdReach); y <= Math.Min(size - 1, row + ThresholdReach); y++)
                {
                    for (int x = Math.Max(0, column - ThresholdReach); x <= Math.Min(size - 1, column + ThresholdReach); x++)
                    {
                        low = Mathf.Min(low, values[y, x]);
                        high = Mathf.Max(high, values[y, x]);
                    }
                }

                dark[row][column] = values[row, column] < (low + high) * 0.5f;
            }
        }

        return dark;
    }

    // Moves a corner to the center of its dark square, measured in fractions of a pixel.
    Vector2 Sharpen(Vector2 point, float reach)
    {
        for (int pass = 0; pass < 2; pass++)
        {
            int left = Mathf.FloorToInt(point.x - reach);
            int right = Mathf.CeilToInt(point.x + reach);
            int top = Mathf.FloorToInt(point.y - reach);
            int bottom = Mathf.CeilToInt(point.y + reach);
            if (left < 0 || top < 0 || right >= width || bottom >= height)
                return point;

            int darkest = 255;
            int lightest = 0;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    int value = image[y * width + x];
                    darkest = Math.Min(darkest, value);
                    lightest = Math.Max(lightest, value);
                }
            }

            double sum = 0.0;
            double sumX = 0.0;
            double sumY = 0.0;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    float dx = x + 0.5f - point.x;
                    float dy = y + 0.5f - point.y;
                    if (dx * dx + dy * dy > reach * reach)
                        continue;

                    // Values close to the paper count as paper, which keeps image noise out of the result.
                    double weight = Math.Max(0.0, (lightest - image[y * width + x]) / (double)(lightest - darkest + 1) - 0.25);
                    sum += weight;
                    sumX += weight * (x + 0.5);
                    sumY += weight * (y + 0.5);
                }
            }

            if (sum < 0.5)
                return point;

            point = new Vector2((float)(sumX / sum), (float)(sumY / sum));
        }

        return point;
    }

    // Brightness between pixels. Everything outside the image counts as white.
    float Light(Vector2 point)
    {
        float x = point.x - 0.5f;
        float y = point.y - 0.5f;
        int left = Mathf.FloorToInt(x);
        int top = Mathf.FloorToInt(y);
        if (left < 0 || top < 0 || left + 1 >= width || top + 1 >= height)
            return 255f;

        float partX = x - left;
        float partY = y - top;
        int index = top * width + left;
        float upper = image[index] + (image[index + 1] - image[index]) * partX;
        float lower = image[index + width] + (image[index + width + 1] - image[index + width]) * partX;
        return upper + (lower - upper) * partY;
    }

    static byte[] Join(IList<byte[]> segments)
    {
        int length = 0;
        for (int i = 0; i < segments.Count; i++)
            length += segments[i].Length;

        var data = new byte[length];
        int offset = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            Buffer.BlockCopy(segments[i], 0, data, offset, segments[i].Length);
            offset += segments[i].Length;
        }

        return data;
    }

    static Vector2 ToVector(ResultPoint point)
    {
        return new Vector2(point.X, point.Y);
    }
}
