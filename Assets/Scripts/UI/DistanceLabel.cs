using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class DistanceLabel : MonoBehaviour
{
    const int CacheSize = 48;

    [SerializeField] NavigationController navigation;
    [SerializeField] TMP_Text label;
    [SerializeField] GameObject separator;

    string[] meterLabels;
    int shown = int.MinValue;
    LayoutElement layout;

    void Awake()
    {
        meterLabels = new string[CacheSize];
        for (int i = 0; i < CacheSize; i++)
            meterLabels[i] = i + " m";

        layout = GetComponent<LayoutElement>();
        Apply(string.Empty, false);
    }

    void OnEnable()
    {
        if (navigation != null)
            navigation.RouteChanged += Refresh;
        Refresh();
    }

    void OnDisable()
    {
        if (navigation != null)
            navigation.RouteChanged -= Refresh;
    }

    void Refresh()
    {
        if (label == null || meterLabels == null)
            return;

        float meters = navigation != null ? navigation.RemainingMeters : -1f;
        int whole = meters < 0f ? -1 : Mathf.RoundToInt(meters);
        if (whole == shown)
            return;

        shown = whole;
        if (whole < 0)
            Apply(string.Empty, false);
        else if (whole >= CacheSize)
            Apply(meterLabels[CacheSize - 1], true);
        else
            Apply(meterLabels[whole], true);
    }

    void Apply(string text, bool visible)
    {
        label.text = text;
        if (layout != null)
            layout.ignoreLayout = !visible;
        if (separator != null && separator.activeSelf != visible)
            separator.SetActive(visible);
    }
}
