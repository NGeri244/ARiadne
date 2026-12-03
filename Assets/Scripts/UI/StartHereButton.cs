using UnityEngine;
using UnityEngine.EventSystems;

public class StartHereButton : MonoBehaviour, IPointerDownHandler
{
    [SerializeField] GraphAligner aligner;

    public void OnPointerDown(PointerEventData eventData)
    {
        if (aligner != null)
            aligner.AlignInFrontOfCamera();
    }
}
