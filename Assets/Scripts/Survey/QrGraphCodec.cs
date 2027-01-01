using System;
using UnityEngine;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;
using ZXing.QrCode.Internal;

public class QrGraphCodec
{
    const int Size = 512;

    readonly BarcodeReaderGeneric reader = new BarcodeReaderGeneric
    {
        AutoRotate = true,
        Options = new DecodingOptions
        {
            PossibleFormats = new System.Collections.Generic.List<BarcodeFormat> { BarcodeFormat.QR_CODE },
            TryHarder = true
        }
    };

    readonly BarcodeWriterPixelData writer = new BarcodeWriterPixelData
    {
        Format = BarcodeFormat.QR_CODE,
        Options = new QrCodeEncodingOptions
        {
            Width = Size,
            Height = Size,
            Margin = 2,
            ErrorCorrection = ErrorCorrectionLevel.M,
            CharacterSet = "UTF-8"
        }
    };

    byte[] luminance = Array.Empty<byte>();

    public bool Write(string payload, ref Texture2D texture)
    {
        if (string.IsNullOrEmpty(payload) || payload.Length > GraphFile.MaxQrCharacters)
            return false;

        ZXing.Rendering.PixelData data = writer.Write(payload);
        int width = data.Width;
        int height = data.Height;
        if (texture == null || texture.width != width || texture.height != height)
        {
            if (texture != null)
                UnityEngine.Object.Destroy(texture);

            texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        }

        texture.LoadRawTextureData(FlipVertical(data.Pixels, width, height));
        texture.Apply(false, false);
        return true;
    }

    public bool TryRead(Color32[] pixels, int width, int height, out string text)
    {
        text = null;
        if (pixels == null || width < 1 || height < 1 || pixels.Length < width * height)
            return false;

        return TryDecode(pixels, width, height, out text) || TryDecodeFlipped(pixels, width, height, out text);
    }

    bool TryDecode(Color32[] pixels, int width, int height, out string text)
    {
        int count = width * height;
        int bytes = count * 4;
        if (luminance.Length < bytes)
            luminance = new byte[bytes];

        for (int i = 0; i < count; i++)
        {
            int o = i * 4;
            Color32 pixel = pixels[i];
            luminance[o] = pixel.r;
            luminance[o + 1] = pixel.g;
            luminance[o + 2] = pixel.b;
            luminance[o + 3] = pixel.a;
        }

        Result result = reader.Decode(new RGBLuminanceSource(luminance, width, height, RGBLuminanceSource.BitmapFormat.RGBA32));
        text = result != null ? result.Text : null;
        return !string.IsNullOrEmpty(text);
    }

    bool TryDecodeFlipped(Color32[] pixels, int width, int height, out string text)
    {
        int count = width * height;
        var flipped = new Color32[count];
        for (int y = 0; y < height; y++)
        {
            int from = y * width;
            int to = (height - 1 - y) * width;
            Array.Copy(pixels, from, flipped, to, width);
        }

        return TryDecode(flipped, width, height, out text);
    }

    // Unity stores the first texture row at the bottom. ZXing writes the first row at the top.
    static byte[] FlipVertical(byte[] pixels, int width, int height)
    {
        int stride = width * 4;
        var flipped = new byte[pixels.Length];
        for (int y = 0; y < height; y++)
            Buffer.BlockCopy(pixels, y * stride, flipped, (height - 1 - y) * stride, stride);
        return flipped;
    }
}
