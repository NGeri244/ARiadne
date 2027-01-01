using UnityEngine;
using UnityEngine.UI;

// A wavy thread that changes color behind the walker. Drawn as one mesh.
[RequireComponent(typeof(CanvasRenderer))]
public class ThreadProgress : MaskableGraphic
{
    const int Steps = 72;
    const int DiscSides = 28;
    const float Speed = 5f;
    const float MinChange = 0.001f;

    [SerializeField] Color walkedColor = new Color(0.8f, 0.71f, 0.77f);
    [SerializeField] Color outlineColor = new Color(0.29f, 0.13f, 0.27f);
    [SerializeField] float lineWidth = 5f;
    [SerializeField] float outlineWidth = 10f;
    [SerializeField] float amplitude = 9f;
    [SerializeField] float waves = 2.6f;
    [SerializeField] float dotRadius = 10f;

    float progress;
    float target;

    // The thread glides to the new value, unless it should jump there at once.
    public void SetProgress(float value, bool instant)
    {
        target = Mathf.Clamp01(value);
        if (!instant)
            return;

        progress = target;
        SetVerticesDirty();
    }

    void Update()
    {
        if (progress == target)
            return;

        progress = Mathf.Lerp(progress, target, 1f - Mathf.Exp(-Speed * Time.unscaledDeltaTime));
        if (Mathf.Abs(target - progress) < MinChange)
            progress = target;
        SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        float feather = canvas != null ? 1f / canvas.scaleFactor : 1f;
        AddLine(mesh, 0f, progress, lineWidth + 1f, walkedColor, feather);
        AddLine(mesh, progress, 1f, outlineWidth, outlineColor, feather);
        AddLine(mesh, progress, 1f, lineWidth, color, feather);
        AddDisc(mesh, PointAt(1f), dotRadius + 1f, outlineColor, feather);
        AddDisc(mesh, PointAt(1f), dotRadius - 3f, color, feather);
        AddDisc(mesh, PointAt(progress), dotRadius, outlineColor, feather);
    }

    Vector2 PointAt(float t)
    {
        Rect area = rectTransform.rect;
        float margin = dotRadius + 2f;
        float x = Mathf.Lerp(area.xMin + margin, area.xMax - margin, t);

        // The wave calms down toward the destination.
        float calm = Mathf.Clamp01((1f - t) * 4f);
        float y = area.center.y + Mathf.Sin(t * waves * 2f * Mathf.PI) * amplitude * calm;
        return new Vector2(x, y);
    }

    void AddLine(VertexHelper mesh, float from, float to, float width, Color32 tint, float feather)
    {
        if (to - from < 0.0001f)
            return;

        Color32 clear = tint;
        clear.a = 0;
        float half = width * 0.5f;
        int count = Mathf.Max(2, Mathf.CeilToInt((to - from) * Steps) + 1);
        int first = mesh.currentVertCount;

        for (int i = 0; i < count; i++)
        {
            float t = Mathf.Lerp(from, to, i / (float)(count - 1));
            Vector2 point = PointAt(t);
            Vector2 along = PointAt(t + 0.002f) - PointAt(t - 0.002f);
            Vector2 side = new Vector2(-along.y, along.x).normalized;
            mesh.AddVert(point + side * (half + feather), clear, Vector4.zero);
            mesh.AddVert(point + side * half, tint, Vector4.zero);
            mesh.AddVert(point - side * half, tint, Vector4.zero);
            mesh.AddVert(point - side * (half + feather), clear, Vector4.zero);

            if (i == 0)
                continue;

            int row = first + i * 4;
            for (int band = 0; band < 3; band++)
            {
                mesh.AddTriangle(row - 4 + band, row + band, row + band + 1);
                mesh.AddTriangle(row - 4 + band, row + band + 1, row - 3 + band);
            }
        }
    }

    static void AddDisc(VertexHelper mesh, Vector2 center, float radius, Color32 tint, float feather)
    {
        Color32 clear = tint;
        clear.a = 0;
        int middle = mesh.currentVertCount;
        mesh.AddVert(center, tint, Vector4.zero);

        for (int i = 0; i <= DiscSides; i++)
        {
            float angle = i * 2f * Mathf.PI / DiscSides;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            mesh.AddVert(center + direction * radius, tint, Vector4.zero);
            mesh.AddVert(center + direction * (radius + feather), clear, Vector4.zero);

            if (i == 0)
                continue;

            int row = middle + 1 + i * 2;
            mesh.AddTriangle(middle, row - 2, row);
            mesh.AddTriangle(row - 2, row - 1, row + 1);
            mesh.AddTriangle(row - 2, row + 1, row);
        }
    }
}
