using UnityEngine;

public class HudPlacementGate : MonoBehaviour
{
    const float Duration = 0.2f;
    const float Slide = 24f;

    [SerializeField] GraphAligner aligner;
    [SerializeField] UiMotion motion;
    [SerializeField] GameObject overlay;
    [SerializeField] GameObject bottomCard;

    RectTransform overlayRect;
    RectTransform cardRect;
    CanvasGroup overlayGroup;
    CanvasGroup cardGroup;
    Vector2 overlayHome;
    Vector2 cardHome;
    bool lastAligned;
    bool hasLast;

    void Awake()
    {
        if (overlay != null)
        {
            overlayRect = overlay.GetComponent<RectTransform>();
            overlayGroup = overlay.GetComponent<CanvasGroup>();
            overlayHome = overlayRect.anchoredPosition;
        }

        if (bottomCard != null)
        {
            cardRect = bottomCard.GetComponent<RectTransform>();
            cardGroup = bottomCard.GetComponent<CanvasGroup>();
            cardHome = cardRect.anchoredPosition;
        }
    }

    void OnEnable()
    {
        hasLast = false;
        Apply();
    }

    void Update()
    {
        Apply();
    }

    void Apply()
    {
        bool aligned = aligner != null && aligner.IsAligned;
        if (hasLast && aligned == lastAligned)
            return;

        bool immediate = !hasLast || motion == null;
        hasLast = true;
        lastAligned = aligned;
        Present(overlay, overlayRect, overlayGroup, overlayHome, !aligned, Slide, immediate);
        Present(bottomCard, cardRect, cardGroup, cardHome, aligned, -Slide, immediate);
    }

    void Present(GameObject target, RectTransform rect, CanvasGroup group, Vector2 home, bool show, float slide, bool immediate)
    {
        if (target == null)
            return;

        if (immediate)
        {
            if (rect != null)
                rect.anchoredPosition = home;
            if (group != null)
            {
                group.alpha = show ? 1f : 0f;
                group.blocksRaycasts = show;
                group.interactable = show;
            }

            target.SetActive(show);
            return;
        }

        if (show)
        {
            target.SetActive(true);
            if (group != null)
            {
                group.alpha = 0f;
                group.blocksRaycasts = true;
                group.interactable = true;
            }

            if (rect != null)
                rect.anchoredPosition = home + new Vector2(0f, slide);
            motion.Play(rect, home, group, 1f, null, null, 0, Duration);
            return;
        }

        motion.Play(rect, home + new Vector2(0f, slide), group, 0f, target, null, 0, Duration);
    }
}
