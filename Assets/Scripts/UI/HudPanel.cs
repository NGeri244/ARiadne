using UnityEngine;

// A part of the HUD that slides and fades in and out.
[RequireComponent(typeof(CanvasGroup))]
public class HudPanel : MonoBehaviour
{
    const float ShowDuration = 0.2f;

    // Leaves faster than it arrives, so two sheets hardly overlap while the screen changes.
    const float HideDuration = 0.1f;

    [SerializeField] Vector2 hiddenOffset = new Vector2(0f, -40f);

    RectTransform rect;
    CanvasGroup group;
    Vector2 home;
    bool ready;
    bool shown;

    public void SetShown(bool value, bool instant)
    {
        if (!ready)
        {
            rect = (RectTransform)transform;
            group = GetComponent<CanvasGroup>();
            home = rect.anchoredPosition;
            ready = true;
        }
        else if (value == shown)
        {
            return;
        }

        shown = value;
        UiMotion motion = UiMotion.Current;
        if (instant || motion == null)
        {
            rect.anchoredPosition = home;
            group.alpha = value ? 1f : 0f;
            group.blocksRaycasts = value;
            group.interactable = value;
            gameObject.SetActive(value);
            return;
        }

        if (value)
        {
            if (!gameObject.activeSelf)
            {
                rect.anchoredPosition = home + hiddenOffset;
                group.alpha = 0f;
                gameObject.SetActive(true);
            }

            group.blocksRaycasts = true;
            group.interactable = true;
            motion.Play(rect, home, group, 1f, null, null, 0, ShowDuration);
            return;
        }

        group.blocksRaycasts = false;
        group.interactable = false;
        motion.Play(rect, home + hiddenOffset, group, 0f, gameObject, null, 0, HideDuration);
    }
}
