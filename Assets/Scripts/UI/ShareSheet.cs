using System;
using System.Globalization;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

// Shows the building code and makes the page to print.
public class ShareSheet : MonoBehaviour
{
    const string Hint = "Print the page and hang it at the starting point. To copy the map to another phone, scan this screen with it.";
    const string TooBig = "This map is too large for one code. Record the building in two parts.";
    const string Empty = "There is no map yet. Record one first.";
    const string Rough = "The corridors do not run along the starting wall, so the direction may be off. Check the path before you print.";
    const string Failed = "The page could not be saved.";

    [SerializeField] SurveySession session;
    [SerializeField] RawImage codeImage;
    [SerializeField] TMP_Text note;
    [SerializeField] Button printButton;

    Texture2D texture;

    void Awake()
    {
        printButton.onClick.AddListener(Print);
    }

    void OnEnable()
    {
        bool straight = session.Straighten();
        QrModules modules = session.PointCount > 0 ? session.CreateCode(0) : null;
        bool printable = modules != null && session.CreateCode(CodePage.CodeMillimeters) != null;

        ReleaseTexture();
        if (modules != null)
            texture = QrGraphCodec.ToTexture(modules);
        codeImage.texture = texture;
        codeImage.enabled = texture != null;
        printButton.interactable = printable;

        if (session.PointCount == 0)
            note.text = Empty;
        else if (!printable)
            note.text = TooBig;
        else
            note.text = straight ? Hint : Rough;
    }

    void Print()
    {
        QrModules modules = session.CreateCode(CodePage.CodeMillimeters);
        if (modules == null)
            return;

        byte[] pdf = CodePage.Build(modules, session.RoomCount, DateTime.Now);
        string name = "ARiadne-" + DateTime.Now.ToString("yyyyMMdd-HHmm", CultureInfo.InvariantCulture) + ".pdf";
        note.text = PageExport.TryShare(pdf, name, out string place) ? "Saved to " + place + "." : Failed;
    }

    void OnDestroy()
    {
        ReleaseTexture();
    }

    void ReleaseTexture()
    {
        if (texture != null)
            Destroy(texture);
        texture = null;
    }
}
