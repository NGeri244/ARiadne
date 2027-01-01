using System;
using System.Runtime.InteropServices;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class QrPanel : MonoBehaviour
{
    [SerializeField] SurveySession session;
    [SerializeField] ARCameraManager cameraManager;
    [SerializeField] GameObject sheet;
    [SerializeField] RawImage codeImage;

    readonly QrGraphCodec codec = new QrGraphCodec();
    Texture2D texture;
    Color32[] pixels = Array.Empty<Color32>();
    byte[] scanBytes = Array.Empty<byte>();
    bool scanning;

    public void ShowCode()
    {
        if (session == null)
            return;

        bool written = codec.Write(session.QrText, ref texture);
        if (codeImage != null)
        {
            codeImage.texture = written ? texture : null;
            codeImage.enabled = written;
        }

        if (!written)
        {
            session.SetNote(SurveySession.TooBig);
            return;
        }

        if (sheet != null)
            sheet.SetActive(true);
    }

    public void Close()
    {
        if (sheet != null)
            sheet.SetActive(false);
    }

    public void Scan()
    {
        if (scanning || session == null || cameraManager == null)
            return;

        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
        {
            session.SetNote(SurveySession.ScanFailed);
            return;
        }

        scanning = true;
        try
        {
            int width = image.width;
            int height = image.height;
            int longSide = width > height ? width : height;
            if (longSide > 960)
            {
                float scale = 960f / longSide;
                width = Mathf.Max(1, Mathf.RoundToInt(image.width * scale));
                height = Mathf.Max(1, Mathf.RoundToInt(image.height * scale));
            }

            var conversion = new XRCpuImage.ConversionParams
            {
                inputRect = new RectInt(0, 0, image.width, image.height),
                outputDimensions = new Vector2Int(width, height),
                outputFormat = TextureFormat.RGBA32,
                transformation = XRCpuImage.Transformation.None
            };

            int size = image.GetConvertedDataSize(conversion);
            if (scanBytes.Length < size)
                scanBytes = new byte[size];

            GCHandle handle = GCHandle.Alloc(scanBytes, GCHandleType.Pinned);
            try
            {
                image.Convert(conversion, handle.AddrOfPinnedObject(), size);
            }
            finally
            {
                handle.Free();
            }

            int count = width * height;
            if (pixels.Length < count)
                pixels = new Color32[count];

            for (int i = 0; i < count; i++)
            {
                int o = i * 4;
                pixels[i] = new Color32(scanBytes[o], scanBytes[o + 1], scanBytes[o + 2], scanBytes[o + 3]);
            }

            if (!codec.TryRead(pixels, width, height, out string text) || !GraphFile.TryParseQrText(text, out GraphPoint[] points, out GraphLink[] links))
            {
                session.SetNote(SurveySession.ScanFailed);
                return;
            }

            session.Replace(points, links);
            ShowCode();
        }
        finally
        {
            image.Dispose();
            scanning = false;
        }
    }

    void OnDestroy()
    {
        if (texture != null)
            Destroy(texture);
    }
}
