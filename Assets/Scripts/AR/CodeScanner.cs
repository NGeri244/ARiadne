using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

// Looks for a building code in the camera image. Reads the map from it and measures where the code hangs.
public class CodeScanner : MonoBehaviour
{
    const float ScanInterval = 0.08f;
    const float LostAfter = 1.5f;
    const int MinShots = 8;
    const int MaxShots = 24;
    const float GoodUncertainty = 0.35f;
    const float MaxFitError = 4f;

    [SerializeField] ARCameraManager cameraManager;
    [SerializeField] Transform viewCamera;

    readonly List<CodePoseResult> shots = new List<CodePoseResult>(MaxShots);
    byte[] pixels = Array.Empty<byte>();
    Task<QrReading> reading;
    CodeView view;
    Vector2Int imageSize;
    float timer;
    float sinceSeen;
    bool scanning;
    byte[] currentData;
    MapScan current;

    // True once a printed code is in view and its place is being measured.
    public bool Measuring => scanning && shots.Count > 0;

    public float Progress { get; private set; }

    // Measured values of the last scan, for checking the accuracy.
    public string Report { get; private set; } = string.Empty;

    // A code without a place, for example on the screen of another phone.
    public event Action<MapScan> Scanned;

    public event Action<MapScan, CodePoseResult> Located;

    public void Begin()
    {
        scanning = true;
        timer = 0f;
        Forget();
    }

    public void Stop()
    {
        scanning = false;
        Forget();
    }

    void Forget()
    {
        shots.Clear();
        current = null;
        currentData = null;
        Progress = 0f;
        sinceSeen = 0f;
    }

    void LateUpdate()
    {
        if (reading != null)
        {
            if (!reading.IsCompleted)
                return;

            Task<QrReading> done = reading;
            reading = null;
            if (done.IsFaulted)
                Debug.LogException(done.Exception);
            else if (scanning)
                Handle(done.Result);
        }

        if (!scanning)
            return;

        sinceSeen += Time.deltaTime;
        if (shots.Count > 0 && sinceSeen > LostAfter)
            Forget();

        timer -= Time.deltaTime;
        if (timer > 0f)
            return;

        timer = ScanInterval;
        Capture();
    }

    void Capture()
    {
        if (cameraManager == null || !cameraManager.TryGetIntrinsics(out XRCameraIntrinsics intrinsics)
            || !cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
            return;

        using (image)
        {
            if (!image.FormatSupported(TextureFormat.R8))
                return;

            var conversion = new XRCpuImage.ConversionParams(image, TextureFormat.R8);
            int size = image.GetConvertedDataSize(conversion);
            if (pixels.Length != size)
                pixels = new byte[size];

            GCHandle handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);
            try
            {
                image.Convert(conversion, handle.AddrOfPinnedObject(), size);
            }
            finally
            {
                handle.Free();
            }

            imageSize = new Vector2Int(image.width, image.height);
        }

        // The camera parameters can belong to another resolution than the image.
        float scale = imageSize.x / (float)intrinsics.resolution.x;
        view = new CodeView
        {
            focalLength = intrinsics.focalLength * scale,
            principalPoint = intrinsics.principalPoint * scale,
            position = viewCamera.position,
            right = viewCamera.right,
            up = viewCamera.up,
            forward = viewCamera.forward
        };

        byte[] source = pixels;
        int width = imageSize.x;
        int height = imageSize.y;
        reading = Task.Run(() => QrReader.Read(source, width, height));
    }

    void Handle(QrReading found)
    {
        if (found == null)
            return;

        if (!SameData(found.data))
        {
            Forget();
            if (!MapScan.TryRead(found.data, out MapScan scan))
                return;

            current = scan;
            currentData = found.data;
        }

        sinceSeen = 0f;
        if (current.printedMeters <= 0f)
        {
            MapScan loaded = current;
            Stop();
            Scanned?.Invoke(loaded);
            return;
        }

        view.modules = found.modules;
        view.topLeft = found.topLeft;
        view.topRight = found.topRight;
        view.bottomLeft = found.bottomLeft;
        view.alignment = found.alignment;
        if (!CodePose.TrySolve(view, current.printedMeters, out CodePoseResult shot) || shot.error > MaxFitError)
            return;

        shots.Add(shot);
        CodePoseResult result = CodePose.Combine(shots);
        Progress = Mathf.Min(shots.Count / (float)MinShots, GoodUncertainty / Mathf.Max(0.01f, result.uncertainty));
        bool precise = shots.Count >= MinShots && result.uncertainty <= GoodUncertainty;
        if (!precise && shots.Count < MaxShots)
            return;

        Report = Describe(result);
        MapScan map = current;
        Stop();
        Located?.Invoke(map, result);
    }

    string Describe(CodePoseResult result)
    {
        Vector3 toViewer = viewCamera.position - result.center;
        float height = toViewer.y;
        toViewer.y = 0f;
        float angle = Vector3.SignedAngle(result.normal, toViewer, Vector3.up);
        return string.Format(
            System.Globalization.CultureInfo.InvariantCulture,
            "{0:0.00} m, {1:0.0}\u00b0 (\u00b1{2:0.0}\u00b0), height {3:0.00} m\n{4}\u00d7{5}, {6} images, fit {7:0.0} px",
            toViewer.magnitude, angle, result.uncertainty, height, imageSize.x, imageSize.y, shots.Count, result.error);
    }

    bool SameData(byte[] data)
    {
        if (currentData == null || currentData.Length != data.Length)
            return false;

        for (int i = 0; i < data.Length; i++)
        {
            if (currentData[i] != data[i])
                return false;
        }

        return true;
    }
}
