using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARCameraManager))]
public class PreferredCameraFrameRate : MonoBehaviour
{
    // Smaller images cannot show the squares of a large building code.
    const int MinScanWidth = 1280;

    [SerializeField] int frameRate = 60;

    ARCameraManager cameraManager;

    void Awake()
    {
        cameraManager = GetComponent<ARCameraManager>();
    }

    void OnEnable()
    {
        cameraManager.frameReceived += OnFirstFrame;
    }

    void OnDisable()
    {
        cameraManager.frameReceived -= OnFirstFrame;
    }

    // Picks a camera mode that is sharp enough to scan codes, then the one closest to the target rate, then the largest.
    void OnFirstFrame(ARCameraFrameEventArgs args)
    {
        cameraManager.frameReceived -= OnFirstFrame;
        if (cameraManager.descriptor == null || !cameraManager.descriptor.supportsCameraConfigurations)
            return;

        using (NativeArray<XRCameraConfiguration> configurations = cameraManager.GetConfigurations(Allocator.Temp))
        {
            int best = -1;
            int bestScore = -1;
            for (int i = 0; i < configurations.Length; i++)
            {
                XRCameraConfiguration configuration = configurations[i];
                int score = configuration.width / 100;
                if (configuration.width >= MinScanWidth)
                    score += 2000;
                if (configuration.framerate == frameRate)
                    score += 1000;

                if (score > bestScore)
                {
                    best = i;
                    bestScore = score;
                }
            }

            if (best < 0 || cameraManager.currentConfiguration == configurations[best])
                return;

            cameraManager.currentConfiguration = configurations[best];
        }
    }
}
