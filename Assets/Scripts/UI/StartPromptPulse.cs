using UnityEngine;

public class StartPromptPulse : MonoBehaviour
{
    void Update()
    {
        float scale = 1f + 0.02f * Mathf.Sin(Time.unscaledTime * 2.4f);
        transform.localScale = new Vector3(scale, scale, 1f);
    }
}
