using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class HudModeSwitch : MonoBehaviour
{
    static readonly Color Active = new Color(0f, 0.45f, 0.55f, 0.94f);
    static readonly Color Idle = new Color(1f, 1f, 1f, 0.08f);
    static readonly Color IdleText = new Color(1f, 1f, 1f, 0.72f);

    [SerializeField] GameObject navigatePage;
    [SerializeField] GameObject surveyPage;
    [SerializeField] Image navigateTab;
    [SerializeField] Image surveyTab;
    [SerializeField] TMP_Text navigateLabel;
    [SerializeField] TMP_Text surveyLabel;

    void Start()
    {
        ShowNavigate();
    }

    public void ShowNavigate()
    {
        SetPage(true);
    }

    public void ShowSurvey()
    {
        SetPage(false);
    }

    void SetPage(bool navigate)
    {
        if (navigatePage != null)
            navigatePage.SetActive(navigate);
        if (surveyPage != null)
            surveyPage.SetActive(!navigate);

        if (navigateTab != null)
            navigateTab.color = navigate ? Active : Idle;
        if (surveyTab != null)
            surveyTab.color = navigate ? Idle : Active;
        if (navigateLabel != null)
            navigateLabel.color = navigate ? Color.white : IdleText;
        if (surveyLabel != null)
            surveyLabel.color = navigate ? IdleText : Color.white;
    }
}
