using UnityEngine;
using TMPro;

// Shows the map as a QR code and what happened with the last scan.
public class ShareSheet : MonoBehaviour
{
    const string Hint = "Scan this code with ARiadne on another phone. To load a map, point the camera at the other phone and tap Scan a code.";

    [SerializeField] SurveySession session;
    [SerializeField] QrPanel qr;
    [SerializeField] TMP_Text note;

    string shown;

    void OnEnable()
    {
        session.SetNote(null);
        qr.ShowCode();
    }

    void Update()
    {
        string next = string.IsNullOrEmpty(session.Note) ? Hint : session.Note;
        if (ReferenceEquals(shown, next))
            return;

        shown = next;
        note.text = next;
    }
}
