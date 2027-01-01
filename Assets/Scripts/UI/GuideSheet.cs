using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Explains in a few steps how to record a building.
public class GuideSheet : MonoBehaviour
{
    const string SeenKey = "guide.seen";
    const float Duration = 0.25f;
    const float Slide = 36f;

    static readonly string[] Titles =
    {
        "Pick a starting wall",
        "Walk and add points",
        "Close the loops",
        "Print one code"
    };

    static readonly string[] Bodies =
    {
        "Choose a flat wall near the entrance. The printed code will hang there later.",
        "Add a point at every corner, crossing and room. Keep to the middle of the corridor.",
        "Back at a point you already have? Tap Link. To start a side corridor, stand at its crossing and tap Branch.",
        "Tap Done, print the page and hang it on the starting wall. Everyone who scans it gets the whole building."
    };

    [SerializeField] Image picture;
    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;
    [SerializeField] ThreadProgress thread;
    [SerializeField] RectTransform stage;
    [SerializeField] CanvasGroup stageGroup;
    [SerializeField] Button nextButton;
    [SerializeField] TMP_Text nextLabel;
    [SerializeField] Button backButton;
    [SerializeField] TMP_Text backLabel;
    [SerializeField] Sprite[] pictures;

    int step;

    public static bool Seen => PlayerPrefs.GetInt(SeenKey, 0) != 0;

    public event Action Finished;

    void Awake()
    {
        nextButton.onClick.AddListener(Next);
        backButton.onClick.AddListener(Back);
    }

    void OnEnable()
    {
        step = 0;
        Show(0f);
        thread.SetProgress(0f, true);
    }

    void Next()
    {
        if (step == Titles.Length - 1)
        {
            Finish();
            return;
        }

        step++;
        Show(Slide);
    }

    // The same button skips the guide on the first step.
    void Back()
    {
        if (step == 0)
        {
            Finish();
            return;
        }

        step--;
        Show(-Slide);
    }

    void Finish()
    {
        PlayerPrefs.SetInt(SeenKey, 1);
        PlayerPrefs.Save();
        Finished?.Invoke();
    }

    // New content slides in from the side it comes from, and the thread follows the steps.
    void Show(float from)
    {
        picture.sprite = pictures[step];
        title.text = Titles[step];
        body.text = Bodies[step];
        nextLabel.text = step == Titles.Length - 1 ? "Got it" : "Next";
        backLabel.text = step == 0 ? "Skip" : "Back";
        thread.SetProgress(step / (float)(Titles.Length - 1), false);

        if (from == 0f || UiMotion.Current == null)
        {
            stage.anchoredPosition = Vector2.zero;
            stageGroup.alpha = 1f;
            return;
        }

        stage.anchoredPosition = new Vector2(from, 0f);
        stageGroup.alpha = 0f;
        UiMotion.Current.Play(stage, Vector2.zero, stageGroup, 1f, null, null, 0, Duration);
    }
}
