using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// One screenshot to capture: a resolution plus the absolute output file path.
/// </summary>
internal readonly struct ScreenshotRequest
{
    public readonly string Label;
    public readonly int Width;
    public readonly int Height;
    public readonly string FilePath;

    public ScreenshotRequest(string label, int width, int height, string filePath)
    {
        Label = label;
        Width = width;
        Height = height;
        FilePath = filePath;
    }
}

/// <summary>
/// Runs a sequence of Game View captures over several editor updates (resize -> settle -> capture -> wait for file).
/// </summary>
internal sealed class StoreScreenshotCaptureJob
{
    public const string TemporarySizeLabelPrefix = "[StoreShot] ";

    private const float FileWriteTimeoutSeconds = 15f;
    private const int PngHeaderLength = 24;
    private const int PngWidthOffset = 16;
    private const int PngHeightOffset = 20;

    private enum CaptureState { SelectSize, Settle, Capture, WaitForFile }

    private readonly List<ScreenshotRequest> requests;
    private readonly int settleFrames;
    private readonly float settleSeconds;
    private readonly Action<StoreScreenshotCaptureJob> onFinished;

    private CaptureState state;
    private int requestIndex;
    private int framesWaited;
    private double stateStartTime;
    private int originalSizeIndex;

    public bool IsRunning { get; private set; }
    public int SucceededCount { get; private set; }
    public int FailedCount { get; private set; }
    public bool WasCanceled { get; private set; }
    public int TotalCount => requests.Count;
    public int CurrentIndex => requestIndex;
    public string CurrentLabel => requestIndex < requests.Count ? requests[requestIndex].Label : string.Empty;

    /// <summary>
    /// Creates a job for the given requests. Call <see cref="Start"/> to begin.
    /// </summary>
    public StoreScreenshotCaptureJob(List<ScreenshotRequest> requests, int settleFrames, float settleSeconds,
        Action<StoreScreenshotCaptureJob> onFinished)
    {
        this.requests = requests;
        this.settleFrames = Mathf.Max(1, settleFrames);
        this.settleSeconds = Mathf.Max(0f, settleSeconds);
        this.onFinished = onFinished;
    }

    /// <summary>
    /// Starts capturing. Remembers the current Game View size so it can be restored afterwards.
    /// </summary>
    public void Start()
    {
        if (IsRunning)
        {
            return;
        }

        GameViewSizeUtility.GetGameView();
        originalSizeIndex = GameViewSizeUtility.GetSelectedSizeIndex();
        requestIndex = 0;
        state = CaptureState.SelectSize;
        IsRunning = true;
        EditorApplication.update += Tick;
    }

    /// <summary>
    /// Stops the job early and restores the Game View.
    /// </summary>
    public void Cancel()
    {
        WasCanceled = true;
        Finish();
    }

    private void Tick()
    {
        if (requestIndex >= requests.Count)
        {
            Finish();
            return;
        }

        ScreenshotRequest request = requests[requestIndex];
        double now = EditorApplication.timeSinceStartup;

        try
        {
            switch (state)
            {
                case CaptureState.SelectSize:
                    int sizeIndex = GameViewSizeUtility.FindOrAddFixedSize(request.Width, request.Height,
                        TemporarySizeLabelPrefix + request.Label);
                    GameViewSizeUtility.SelectSize(sizeIndex);
                    framesWaited = 0;
                    stateStartTime = now;
                    state = CaptureState.Settle;
                    break;

                case CaptureState.Settle:
                    GameViewSizeUtility.RepaintGameView();
                    framesWaited++;
                    if (framesWaited >= settleFrames && now - stateStartTime >= settleSeconds)
                    {
                        state = CaptureState.Capture;
                    }
                    break;

                case CaptureState.Capture:
                    Directory.CreateDirectory(Path.GetDirectoryName(request.FilePath));
                    if (File.Exists(request.FilePath))
                    {
                        File.Delete(request.FilePath);
                    }

                    ScreenCapture.CaptureScreenshot(request.FilePath);
                    GameViewSizeUtility.RepaintGameView();
                    stateStartTime = now;
                    state = CaptureState.WaitForFile;
                    break;

                case CaptureState.WaitForFile:
                    GameViewSizeUtility.RepaintGameView();
                    if (TryReadPngSize(request.FilePath, out int capturedWidth, out int capturedHeight))
                    {
                        if (capturedWidth != request.Width || capturedHeight != request.Height)
                        {
                            Debug.LogWarning($"[Store Screenshots] '{request.Label}' was captured at {capturedWidth}x{capturedHeight} " +
                                             $"instead of {request.Width}x{request.Height}.");
                        }

                        Debug.Log($"[Store Screenshots] Saved {request.FilePath}");
                        SucceededCount++;
                        AdvanceToNextRequest();
                    }
                    else if (now - stateStartTime > FileWriteTimeoutSeconds)
                    {
                        Debug.LogError($"[Store Screenshots] Timed out waiting for '{request.Label}'. " +
                                       "Make sure the Game View is visible (not hidden behind another tab).");
                        FailedCount++;
                        AdvanceToNextRequest();
                    }
                    break;
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"[Store Screenshots] Failed capturing '{request.Label}': {exception}");
            FailedCount++;
            AdvanceToNextRequest();
        }
    }

    private void AdvanceToNextRequest()
    {
        requestIndex++;
        state = CaptureState.SelectSize;
    }

    private void Finish()
    {
        if (!IsRunning)
        {
            return;
        }

        IsRunning = false;
        EditorApplication.update -= Tick;

        try
        {
            GameViewSizeUtility.RemoveSizesWithPrefix(TemporarySizeLabelPrefix);
            int restoredIndex = Mathf.Clamp(originalSizeIndex, 0, GameViewSizeUtility.GetTotalSizeCount() - 1);
            GameViewSizeUtility.SelectSize(restoredIndex);
        }
        catch (Exception exception)
        {
            Debug.LogWarning($"[Store Screenshots] Could not restore Game View size: {exception.Message}");
        }

        onFinished?.Invoke(this);
    }

    /// <summary>
    /// Returns true once the PNG exists, is fully written, and its header can be read.
    /// </summary>
    private static bool TryReadPngSize(string filePath, out int width, out int height)
    {
        width = 0;
        height = 0;
        if (!File.Exists(filePath))
        {
            return false;
        }

        try
        {
            using (FileStream stream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                if (stream.Length < PngHeaderLength)
                {
                    return false;
                }

                byte[] header = new byte[PngHeaderLength];
                if (stream.Read(header, 0, PngHeaderLength) != PngHeaderLength)
                {
                    return false;
                }

                width = ReadBigEndianInt(header, PngWidthOffset);
                height = ReadBigEndianInt(header, PngHeightOffset);
                return true;
            }
        }
        catch (IOException)
        {
            return false;
        }
    }

    private static int ReadBigEndianInt(byte[] bytes, int offset)
    {
        return (bytes[offset] << 24) | (bytes[offset + 1] << 16) | (bytes[offset + 2] << 8) | bytes[offset + 3];
    }
}
