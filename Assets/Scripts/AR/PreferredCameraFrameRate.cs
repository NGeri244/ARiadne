using Unity.Collections;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

[RequireComponent(typeof(ARCameraManager))]
public class PreferredCameraFrameRate : MonoBehaviour
{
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

    // Picks the largest camera mode running at the target rate; the AR session then renders at that rate.
    void OnFirstFrame(ARCameraFrameEventArgs args)
    {
        cameraManager.frameReceived -= OnFirstFrame;
        if (cameraManager.descriptor == null || !cameraManager.descriptor.supportsCameraConfigurations)
            return;

        using (NativeArray<XRCameraConfiguration> configurations = cameraManager.GetConfigurations(Allocator.Temp))
        {
            int best = -1;
            int bestPixels = 0;
            for (int i = 0; i < configurations.Length; i++)
            {
                XRCameraConfiguration configuration = configurations[i];
                int pixels = configuration.width * configuration.height;
                if (configuration.framerate == frameRate && pixels > bestPixels)
                {
                    best = i;
                    bestPixels = pixels;
                }
            }

            if (best < 0 || cameraManager.currentConfiguration == configurations[best])
                return;

            cameraManager.currentConfiguration = configurations[best];
        }
    }
}
