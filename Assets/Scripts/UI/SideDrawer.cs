using UnityEngine;

public class SideDrawer : MotionHook
{
    const float Duration = 0.22f;
    const int CloseToken = 1;

    [SerializeField] UiMotion motion;
    [SerializeField] RectTransform panel;
    [SerializeField] CanvasGroup panelGroup;
    [SerializeField] GameObject dimmer;
    [SerializeField] CanvasGroup dimmerGroup;

    Vector2 openPosition;
    Vector2 closedPosition;
    bool open;

    void Start()
    {
        float width = panel.rect.width;
        if (width < 1f)
            width = ((RectTransform)panel.parent).rect.width * 0.78f;

        openPosition = new Vector2(0f, panel.anchoredPosition.y);
        closedPosition = new Vector2(-width, panel.anchoredPosition.y);
        panel.anchoredPosition = closedPosition;
        if (panelGroup != null)
            panelGroup.alpha = 0f;
        if (dimmer != null)
            dimmer.SetActive(false);
        panel.gameObject.SetActive(false);
    }

    public void Open()
    {
        if (open || motion == null)
            return;

        open = true;
        panel.gameObject.SetActive(true);
        if (dimmer != null)
            dimmer.SetActive(true);
        SetGroup(panelGroup, true, 0f);
        SetGroup(dimmerGroup, true, 0f);
        motion.Cancel(panel);
        motion.Play(panel, openPosition, panelGroup, 1f, null, null, 0, Duration);
        if (dimmerGroup != null)
            motion.Play(null, Vector2.zero, dimmerGroup, 1f, null, null, 0, Duration);
    }

    public void Close()
    {
        if (!open || motion == null)
            return;

        open = false;
        motion.Cancel(panel);
        motion.Play(panel, closedPosition, panelGroup, 0f, panel.gameObject, this, CloseToken, Duration);
        if (dimmerGroup != null)
            motion.Play(null, Vector2.zero, dimmerGroup, 0f, dimmer, null, 0, Duration);
    }

    public override void OnMotionComplete(int token)
    {
        if (token != CloseToken)
            return;

        SetGroup(panelGroup, false, 0f);
    }

    static void SetGroup(CanvasGroup group, bool receive, float alpha)
    {
        if (group == null)
            return;

        group.alpha = alpha;
        group.blocksRaycasts = receive;
        group.interactable = receive;
    }
}
