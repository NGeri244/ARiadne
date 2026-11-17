using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StartHereButton : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] GraphAligner aligner;
    [SerializeField] Button button;

    bool lastAligned;
    bool hasLast;
    LayoutElement layout;
    CanvasGroup group;

    void Awake()
    {
        layout = GetComponent<LayoutElement>();
        group = GetComponent<CanvasGroup>();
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

        hasLast = true;
        lastAligned = aligned;
        if (button != null)
            button.interactable = !aligned;
        if (layout != null)
            layout.ignoreLayout = aligned;
        if (group != null)
        {
            group.alpha = aligned ? 0f : 1f;
            group.blocksRaycasts = !aligned;
            group.interactable = !aligned;
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (aligner != null)
            aligner.AlignInFrontOfCamera();
    }
}
