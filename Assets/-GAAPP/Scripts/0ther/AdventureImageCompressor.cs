using UnityEngine;

/// <summary>
/// Shrinks encoded images (PNG/JPEG bytes) for sharing: scales them down to fit a maximum size and re-encodes
/// opaque images as JPEG (transparent ones stay PNG). Must run on the main thread (uses Texture2D/RenderTexture).
/// The app's image loaders detect the format from the bytes, so the result can keep the ".png" file name.
/// </summary>
public static class AdventureImageCompressor
{
    private const int PlaceholderTextureSize = 2;
    private const int MinimumJpegQuality = 1;
    private const int MaximumJpegQuality = 100;
    private const int MinimumScaledDimension = 1;
    private const byte OpaqueAlpha = byte.MaxValue;
    private const int NoDepthBuffer = 0;

    /// <summary>
    /// Returns a smaller encoding of imageBytes that fits within maxDimension pixels on its longest side
    /// (0 = keep the size). Returns the original bytes when they can't be decoded or shrinking doesn't help.
    /// </summary>
    public static byte[] Shrink(byte[] imageBytes, int maxDimension, int jpegQuality)
    {
        if (imageBytes == null || imageBytes.Length == 0) return imageBytes;

        var sourceTexture = new Texture2D(PlaceholderTextureSize, PlaceholderTextureSize, TextureFormat.RGBA32, false);
        Texture2D scaledTexture = null;
        try
        {
            if (!sourceTexture.LoadImage(imageBytes)) return imageBytes;

            scaledTexture = ScaleToFit(sourceTexture, maxDimension);
            byte[] encodedBytes = HasTransparency(scaledTexture)
                ? scaledTexture.EncodeToPNG()
                : scaledTexture.EncodeToJPG(Mathf.Clamp(jpegQuality, MinimumJpegQuality, MaximumJpegQuality));

            return encodedBytes != null && encodedBytes.Length > 0 && encodedBytes.Length < imageBytes.Length
                ? encodedBytes
                : imageBytes;
        }
        finally
        {
            if (scaledTexture != null && scaledTexture != sourceTexture) DestroyTexture(scaledTexture);
            DestroyTexture(sourceTexture);
        }
    }

    /// <summary>Returns the source when it already fits, otherwise a new bilinear-scaled copy.</summary>
    private static Texture2D ScaleToFit(Texture2D sourceTexture, int maxDimension)
    {
        int longestSide = Mathf.Max(sourceTexture.width, sourceTexture.height);
        if (maxDimension <= 0 || longestSide <= maxDimension) return sourceTexture;

        float scale = (float)maxDimension / longestSide;
        int scaledWidth = Mathf.Max(MinimumScaledDimension, Mathf.RoundToInt(sourceTexture.width * scale));
        int scaledHeight = Mathf.Max(MinimumScaledDimension, Mathf.RoundToInt(sourceTexture.height * scale));

        sourceTexture.filterMode = FilterMode.Bilinear;
        RenderTexture renderTexture = RenderTexture.GetTemporary(scaledWidth, scaledHeight, NoDepthBuffer,
            RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture previousActive = RenderTexture.active;
        try
        {
            Graphics.Blit(sourceTexture, renderTexture);
            RenderTexture.active = renderTexture;
            var scaledTexture = new Texture2D(scaledWidth, scaledHeight, TextureFormat.RGBA32, false);
            scaledTexture.ReadPixels(new Rect(0, 0, scaledWidth, scaledHeight), 0, 0, false);
            return scaledTexture;
        }
        finally
        {
            RenderTexture.active = previousActive;
            RenderTexture.ReleaseTemporary(renderTexture);
        }
    }

    private static bool HasTransparency(Texture2D texture)
    {
        if (texture.format == TextureFormat.RGB24) return false;
        foreach (Color32 pixel in texture.GetPixels32())
        {
            if (pixel.a < OpaqueAlpha) return true;
        }
        return false;
    }

    private static void DestroyTexture(Texture2D texture)
    {
        if (Application.isPlaying) Object.Destroy(texture);
        else Object.DestroyImmediate(texture);
    }
}
