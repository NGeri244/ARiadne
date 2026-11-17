using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class SurveyPanel : MonoBehaviour
{
    [SerializeField] SurveySession session;
    [SerializeField] GraphAligner aligner;
    [SerializeField] TMP_Text label;
    [SerializeField] TMP_InputField nameField;
    [SerializeField] Toggle roomToggle;

    string shown;

    string EnteredName => nameField != null ? nameField.text : string.Empty;

    bool RoomMarked => roomToggle != null && roomToggle.isOn;

    void Update()
    {
        if (label == null || session == null)
            return;

        bool aligned = aligner != null && aligner.IsAligned;
        string note = session.Note;
        string next;
        if (!aligned)
            next = SurveySession.NeedPlacement;
        else if (!string.IsNullOrEmpty(note) && note != SurveySession.NeedPlacement)
            next = note;
        else
            next = session.Summary;

        if (ReferenceEquals(shown, next))
            return;

        shown = next;
        label.text = next;
    }

    public void Add()
    {
        if (session != null)
            session.AddPoint(EnteredName, RoomMarked);
    }

    public void Branch()
    {
        if (session != null)
            session.BranchHere();
    }

    public void Undo()
    {
        if (session != null)
            session.Undo();
    }
}
