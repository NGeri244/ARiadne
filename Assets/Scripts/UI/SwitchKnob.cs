using UnityEngine;
using UnityEngine.UI;

// Draws a toggle as a switch with a sliding knob.
[RequireComponent(typeof(Toggle))]
public class SwitchKnob : MonoBehaviour
{
    [SerializeField] Image track;
    [SerializeField] Image knob;
    [SerializeField] Color trackOn;
    [SerializeField] Color trackOff;
    [SerializeField] Color knobOn;
    [SerializeField] Color knobOff;
    [SerializeField] float travel = 10f;

    Toggle toggle;

    void Awake()
    {
        toggle = GetComponent<Toggle>();
        toggle.onValueChanged.AddListener(Show);
    }

    void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        if (toggle != null)
            Show(toggle.isOn);
    }

    void Show(bool on)
    {
        track.color = on ? trackOn : trackOff;
        knob.color = on ? knobOn : knobOff;
        knob.rectTransform.anchoredPosition = new Vector2(on ? travel : -travel, 0f);
    }
}
