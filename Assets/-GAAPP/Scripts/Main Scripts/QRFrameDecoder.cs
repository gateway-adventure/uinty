using System.Collections.Generic;
using UnityEngine;
using ZXing;
using ZXing.Common;

/// <summary>
/// Decodes QR codes from camera frames, including low-contrast codes whose colors are close together.
/// Used by QRScanner at runtime; kept separate so the decoding can be tested in isolation.
/// </summary>
public static class QRFrameDecoder
{
    /// <summary>Image channel used to build the grayscale image for a low-contrast pass.</summary>
    public enum Channel { Luminance, Red, Green, Blue }

    /// <summary>
    /// Low-contrast passes, ordered by how often they succeeded in testing. Colors that look alike in
    /// grayscale usually differ strongly in at least one of red/green/blue.
    /// </summary>
    public static readonly Channel[] EnhancementPasses =
    {
        Channel.Green, Channel.Red, Channel.Luminance, Channel.Blue
    };

    // Frames are halved first: averaging 2x2 reduces camera noise and cost.
    private const int DownsampleFactor = 2;
    // Each pixel is smoothed over a (2r+1)^2 box before comparison, further suppressing noise.
    private const int SmoothingRadius = 1;
    // Background neighborhood radius = shorter side / divisor; must span several QR modules.
    private const int NeighborhoodRadiusDivisor = 10;
    private const int MinimumNeighborhoodRadius = 8;
    // A pixel must be darker than its neighborhood by more than this (in 1/4 gray levels) to count as dark.
    private const int ThresholdBiasQuarterLevels = 2;

    private const byte DarkValue = 0;
    private const byte LightValue = 255;

    // NOTE: Options must be assigned BEFORE TryInverted. TryInverted is stored inside Options, so
    // assigning Options afterwards silently resets it and inverted (light-on-dark) codes stop reading.
    private static readonly BarcodeReader reader = new BarcodeReader
    {
        AutoRotate = false,
        Options = new DecodingOptions
        {
            TryHarder = true,
            PossibleFormats = new List<BarcodeFormat> { BarcodeFormat.QR_CODE }
        },
        TryInverted = true
    };

    // Reused buffers to avoid per-frame allocations.
    private static byte[] binaryBuffer;
    private static int[] downsampledBuffer;
    private static long[] integralBuffer;

    /// <summary>Normal decode pass on the raw camera pixels.</summary>
    public static Result DecodeNormal(Color32[] pixels, int width, int height)
    {
        return reader.Decode(pixels, width, height);
    }

    /// <summary>
    /// Low-contrast decode pass (adaptive threshold). Compares every pixel to the average of its
    /// surroundings, so even a few gray levels of difference become pure black/white.
    /// Returns null when no code is found.
    /// </summary>
    public static Result DecodeEnhanced(Color32[] pixels, int width, int height, Channel channel)
    {
        int smallWidth = width / DownsampleFactor;
        int smallHeight = height / DownsampleFactor;
        if (smallWidth < 1 || smallHeight < 1) return null;
        int smallCount = smallWidth * smallHeight;

        // Downsample by summing 2x2 blocks (0..1020) to keep sub-level precision.
        if (downsampledBuffer == null || downsampledBuffer.Length != smallCount) downsampledBuffer = new int[smallCount];
        for (int y = 0; y < smallHeight; y++)
        {
            int sourceRow = y * DownsampleFactor * width;
            int targetRow = y * smallWidth;
            for (int x = 0; x < smallWidth; x++)
            {
                int sourceIndex = sourceRow + x * DownsampleFactor;
                downsampledBuffer[targetRow + x] =
                    ReadChannel(pixels[sourceIndex], channel) +
                    ReadChannel(pixels[sourceIndex + 1], channel) +
                    ReadChannel(pixels[sourceIndex + width], channel) +
                    ReadChannel(pixels[sourceIndex + width + 1], channel);
            }
        }

        // Integral image gives constant-time box sums for both the smoothing and neighborhood boxes.
        int integralWidth = smallWidth + 1;
        int integralCount = integralWidth * (smallHeight + 1);
        if (integralBuffer == null || integralBuffer.Length != integralCount) integralBuffer = new long[integralCount];
        for (int x = 0; x < integralWidth; x++) integralBuffer[x] = 0;
        for (int y = 0; y < smallHeight; y++)
        {
            long rowSum = 0;
            int integralRow = (y + 1) * integralWidth;
            integralBuffer[integralRow] = 0;
            for (int x = 0; x < smallWidth; x++)
            {
                rowSum += downsampledBuffer[y * smallWidth + x];
                integralBuffer[integralRow + x + 1] = integralBuffer[integralRow - integralWidth + x + 1] + rowSum;
            }
        }

        if (binaryBuffer == null || binaryBuffer.Length != smallCount) binaryBuffer = new byte[smallCount];
        int neighborhoodRadius = Mathf.Max(MinimumNeighborhoodRadius, Mathf.Min(smallWidth, smallHeight) / NeighborhoodRadiusDivisor);
        for (int y = 0; y < smallHeight; y++)
        {
            for (int x = 0; x < smallWidth; x++)
            {
                long localSum = BoxSum(x, y, SmoothingRadius, smallWidth, smallHeight, integralWidth, out int localArea);
                long areaSum = BoxSum(x, y, neighborhoodRadius, smallWidth, smallHeight, integralWidth, out int area);
                // Compare means without division: localSum/localArea vs areaSum/area.
                long scaledLocal = localSum * area;
                long scaledArea = areaSum * localArea;
                long bias = (long)ThresholdBiasQuarterLevels * area * localArea;
                binaryBuffer[y * smallWidth + x] = scaledLocal + bias < scaledArea ? DarkValue : LightValue;
            }
        }

        LuminanceSource source = new RGBLuminanceSource(binaryBuffer, smallWidth, smallHeight, RGBLuminanceSource.BitmapFormat.Gray8);
        return reader.Decode(source);
    }

    // Sum of the downsampled values in a square box (clamped to the image) using the integral image.
    private static long BoxSum(int x, int y, int radius, int width, int height, int integralWidth, out int area)
    {
        int left = Mathf.Max(0, x - radius);
        int right = Mathf.Min(width, x + radius + 1);
        int top = Mathf.Max(0, y - radius);
        int bottom = Mathf.Min(height, y + radius + 1);
        area = (right - left) * (bottom - top);
        return integralBuffer[bottom * integralWidth + right] - integralBuffer[top * integralWidth + right]
             - integralBuffer[bottom * integralWidth + left] + integralBuffer[top * integralWidth + left];
    }

    // Returns a single 0-255 value for the pixel in the requested channel.
    private static int ReadChannel(Color32 pixel, Channel channel)
    {
        switch (channel)
        {
            case Channel.Red: return pixel.r;
            case Channel.Green: return pixel.g;
            case Channel.Blue: return pixel.b;
            default: return (pixel.r * 299 + pixel.g * 587 + pixel.b * 114) / 1000;
        }
    }
}
