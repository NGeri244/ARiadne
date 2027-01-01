using UnityEngine;
using TMPro;

// Asks the user to face the starting wall, either to record a new map or to start without scanning a code.
public class WallSheet : MonoBehaviour
{
    const string RecordTitle = "Face the starting wall";
    const string RecordBody = "Stand one step away from the spot where the code will hang. Hold the phone upright and face the wall.";
    const string ReplaceHint = " The new map replaces the one on this phone.";
    const string StartTitle = "Go to the starting point";
    const string StartBody = "Stand one step away from the wall where the code hangs. Hold the phone upright and face the wall.";

    [SerializeField] TMP_Text title;
    [SerializeField] TMP_Text body;
    [SerializeField] TMP_Text startLabel;
    [SerializeField] GameObject addButton;
    [SerializeField] GameObject guideButton;

    public void Prepare(bool recording, bool hasMap)
    {
        title.text = recording ? RecordTitle : StartTitle;
        body.text = !recording ? StartBody : hasMap ? RecordBody + ReplaceHint : RecordBody;
        startLabel.text = recording ? "Start a new map" : "Start here";
        addButton.SetActive(recording && hasMap);
        guideButton.SetActive(recording);
    }
}
