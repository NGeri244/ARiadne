using UnityEngine;
using UnityEngine.UI;
using TMPro;

// The sheet for recording a map while walking through the building.
public class RecordSheet : MonoBehaviour
{
    const string FirstName = "Entrance";

    [SerializeField] SurveySession session;
    [SerializeField] TMP_Text note;
    [SerializeField] TMP_InputField nameField;
    [SerializeField] Toggle roomToggle;
    [SerializeField] Button addButton;
    [SerializeField] Button undoButton;
    [SerializeField] Button branchButton;
    [SerializeField] Button linkButton;

    string shown;

    void Awake()
    {
        addButton.onClick.AddListener(Add);
        undoButton.onClick.AddListener(session.Undo);
        branchButton.onClick.AddListener(session.BranchHere);
        linkButton.onClick.AddListener(session.LinkHere);
    }

    void OnEnable()
    {
        session.SetNote(null);
        nameField.text = session.PointCount == 0 ? FirstName : string.Empty;
    }

    void Update()
    {
        string next = string.IsNullOrEmpty(session.Note) ? session.Summary : session.Note;
        if (ReferenceEquals(shown, next))
            return;

        shown = next;
        note.text = next;
    }

    void Add()
    {
        session.AddPoint(nameField.text, roomToggle.isOn);
        if (string.IsNullOrEmpty(session.Note))
            nameField.text = string.Empty;
    }
}
