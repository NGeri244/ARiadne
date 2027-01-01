using UnityEngine;
using TMPro;

// The first sheet: scans the building code and shows how the measurement is going.
public class StartSheet : MonoBehaviour
{
    const string ScanTitle = "Scan the building code";
    const string ScanBody = "Point the camera at the printed code on the wall.";
    const string MeasureTitle = "Found it";
    const string MeasureBody = "Move the phone slowly from side to side.";
    const string LoadedTitle = "Map loaded";
    const string LoadedBody = "Now scan the printed code on the wall, or start without it.";

    [SerializeField] CodeScanner scanner;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;
    [SerializeField] ThreadProgress thread;
    [SerializeField] RectTransform frame;

    bool mapLoaded;

    // Set after a code from a screen was read, which brings the map but not the place.
    public void SetMapLoaded(bool value)
    {
        mapLoaded = value;
    }

    void OnEnable()
    {
        thread.SetProgress(0f, true);
        Show();
    }

    void Update()
    {
        Show();

        // The frame breathes while searching and holds still while measuring.
        float scale = scanner.Measuring ? 1f : 1f + 0.015f * Mathf.Sin(Time.unscaledTime * 2.4f);
        frame.localScale = new Vector3(scale, scale, 1f);
    }

    void Show()
    {
        bool measuring = scanner.Measuring;
        Write(title, measuring ? MeasureTitle : mapLoaded ? LoadedTitle : ScanTitle);
        Write(body, measuring ? MeasureBody : mapLoaded ? LoadedBody : ScanBody);
        thread.SetProgress(scanner.Progress, false);
    }

    static void Write(TMP_Text label, string text)
    {
        if (!ReferenceEquals(label.text, text))
            label.text = text;
    }
}
