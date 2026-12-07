using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using ZXing;

/// <summary>
/// Cross-platform in-app QR scanner (WebGL, iOS, Android, Standalone, Editor) using WebCamTexture + ZXing.
/// Gateway Adventure links are routed through DeepLinkManager instead of opening a web page.
/// </summary>
public class QRScanner : MonoBehaviour
{
    // Seconds between decode attempts; decoding every frame is too expensive, especially on WebGL.
    private const float ScanIntervalSeconds = 0.3f;
    // Requested camera resolution; lower keeps decoding fast while still reading QR codes reliably.
    private const int RequestedCameraWidth = 1280;
    private const int RequestedCameraHeight = 720;
    private const int RequestedCameraFps = 30;
    // Seconds a non-app QR message stays visible before scanning resumes.
    private const float InvalidCodeMessageSeconds = 2f;
    // Seconds to wait after a screen rotation before restarting the camera, so the screen size settles.
    private const float RotationRestartDelaySeconds = 0.4f;

    // Low-contrast passes tried per scan tick after the normal pass fails (rotates through all passes).
    private const int EnhancedPassesPerScan = 1;

    private const string MessageRequestingPermission = "Requesting camera access...";
    private const string MessagePermissionDenied = "Camera access was denied.";
    private const string MessageNoCamera = "No camera found on this device.";
    private const string MessageScanning = "Point the camera at a Gateway Adventure QR code.";
    private const string MessageInvalidCode = "This is not a Gateway Adventure QR code.";

    [Header("References")]
    public DeepLinkManager deepLinkManager;
    [Tooltip("Root panel shown while scanning. Activated on Open and deactivated on Close.")]
    public GameObject scannerPanel;
    [Tooltip("Camera feed. Its size is driven by this script to keep the camera's aspect ratio (no squashing).")]
    public RawImage cameraPreview;
    [Tooltip("On: preview fills its parent and crops the overflow (parent should have a Mask). Off: whole image is shown with empty bars.")]
    public bool fillPreviewArea = true;
    public TMP_Text statusText;

    private WebCamTexture webCamTexture;
    private Coroutine startRoutine;
    private Coroutine restartRoutine;
    private float nextScanTime;
    private float resumeScanningTime;
    private Color32[] pixelBuffer;
    private int nextEnhancementPassIndex;
    private string currentDeviceName;
    private bool lastScreenIsPortrait;

    /// <summary>Opens the scanner panel and starts the camera (call from a button so browsers allow camera access).</summary>
    public void Open()
    {
        if (scannerPanel != null) scannerPanel.SetActive(true);
        if (startRoutine != null) StopCoroutine(startRoutine);
        startRoutine = StartCoroutine(RequestPermissionAndStart());
    }

    /// <summary>Stops the camera and hides the scanner panel.</summary>
    public void Close()
    {
        StopCamera();
        if (scannerPanel != null) scannerPanel.SetActive(false);
    }

    private void OnDisable()
    {
        StopCamera();
    }

    private IEnumerator RequestPermissionAndStart()
    {
        SetStatus(MessageRequestingPermission);

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera))
        {
            UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Camera);
            yield return null;
            yield return new WaitUntil(() => Application.isFocused);
        }
        bool hasPermission = UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Camera);
#else
        yield return Application.RequestUserAuthorization(UserAuthorization.WebCam);
        bool hasPermission = Application.HasUserAuthorization(UserAuthorization.WebCam);
#endif

        if (!hasPermission)
        {
            SetStatus(MessagePermissionDenied);
            yield break;
        }

        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0)
        {
            SetStatus(MessageNoCamera);
            yield break;
        }

        StartCamera(SelectCameraName(devices));
        startRoutine = null;
    }

    // Prefers a back-facing camera, falling back to the first available one (laptops/desktops).
    private static string SelectCameraName(WebCamDevice[] devices)
    {
        foreach (WebCamDevice device in devices)
        {
            if (!device.isFrontFacing) return device.name;
        }
        return devices[0].name;
    }

    private void StartCamera(string deviceName)
    {
        StopCamera();
        currentDeviceName = deviceName;
        lastScreenIsPortrait = IsScreenPortrait();
        webCamTexture = new WebCamTexture(deviceName, RequestedCameraWidth, RequestedCameraHeight, RequestedCameraFps);
        if (cameraPreview != null) cameraPreview.texture = webCamTexture;
        webCamTexture.Play();
        nextScanTime = 0f;
        resumeScanningTime = 0f;
        SetStatus(MessageScanning);
    }

    private void StopCamera()
    {
        if (startRoutine != null)
        {
            StopCoroutine(startRoutine);
            startRoutine = null;
        }
        if (restartRoutine != null)
        {
            StopCoroutine(restartRoutine);
            restartRoutine = null;
        }
        if (webCamTexture == null) return;
        webCamTexture.Stop();
        if (cameraPreview != null) cameraPreview.texture = null;
        Destroy(webCamTexture);
        webCamTexture = null;
        pixelBuffer = null;
    }

    private static bool IsScreenPortrait()
    {
        return Screen.height > Screen.width;
    }

    // Some platforms (notably mobile browsers) swap the camera frame between landscape and portrait
    // on rotation but keep the old texture size, which squashes the image. Restarting rebuilds it.
    private IEnumerator RestartCameraAfterRotation()
    {
        yield return new WaitForSecondsRealtime(RotationRestartDelaySeconds);
        restartRoutine = null;
        if (webCamTexture == null || string.IsNullOrEmpty(currentDeviceName)) yield break;
        StartCamera(currentDeviceName);
    }

    private void Update()
    {
        if (webCamTexture == null || !webCamTexture.isPlaying) return;

        bool screenIsPortrait = IsScreenPortrait();
        if (screenIsPortrait != lastScreenIsPortrait)
        {
            lastScreenIsPortrait = screenIsPortrait;
            if (restartRoutine != null) StopCoroutine(restartRoutine);
            restartRoutine = StartCoroutine(RestartCameraAfterRotation());
        }

        // Camera reports a placeholder size until the first real frame arrives.
        if (webCamTexture.width <= 16) return;

        UpdatePreviewOrientation();

        // Timer-based (not didUpdateThisFrame), which is unreliable on some platforms such as WebGL.
        if (Time.unscaledTime < nextScanTime || Time.unscaledTime < resumeScanningTime) return;
        nextScanTime = Time.unscaledTime + ScanIntervalSeconds;

        if (resumeScanningTime > 0f)
        {
            resumeScanningTime = 0f;
            SetStatus(MessageScanning);
        }

        try
        {
            TryDecodeCurrentFrame();
        }
        catch (System.Exception exception)
        {
            Debug.LogWarning($"QR decode failed: {exception.Message}");
        }
    }

    private void TryDecodeCurrentFrame()
    {
        int width = webCamTexture.width;
        int height = webCamTexture.height;
        int pixelCount = width * height;
        if (pixelBuffer == null || pixelBuffer.Length != pixelCount) pixelBuffer = new Color32[pixelCount];
        webCamTexture.GetPixels32(pixelBuffer);

        // Normal pass first; if it fails, try a few low-contrast passes per tick (rotating) to stay cheap.
        Result result = QRFrameDecoder.DecodeNormal(pixelBuffer, width, height);
        QRFrameDecoder.Channel[] passes = QRFrameDecoder.EnhancementPasses;
        for (int attempt = 0; result == null && attempt < EnhancedPassesPerScan; attempt++)
        {
            QRFrameDecoder.Channel pass = passes[nextEnhancementPassIndex % passes.Length];
            nextEnhancementPassIndex = (nextEnhancementPassIndex + 1) % passes.Length;
            result = QRFrameDecoder.DecodeEnhanced(pixelBuffer, width, height, pass);
        }
        if (result == null || string.IsNullOrEmpty(result.Text)) return;
        Debug.Log($"QR scanned: {result.Text}");

        if (deepLinkManager != null && deepLinkManager.TryHandleScannedText(result.Text))
        {
            Close();
            return;
        }

        Debug.Log($"QR scanned but not an app link: {result.Text}");
        SetStatus(MessageInvalidCode);
        resumeScanningTime = Time.unscaledTime + InvalidCodeMessageSeconds;
    }

    // Rotates/flips the preview so it appears upright on mobile devices, and sizes it so the
    // camera image keeps its real aspect ratio instead of stretching to the parent's shape.
    private void UpdatePreviewOrientation()
    {
        if (cameraPreview == null) return;

        RectTransform previewRect = cameraPreview.rectTransform;
        int rotationAngle = webCamTexture.videoRotationAngle;
        previewRect.localEulerAngles = new Vector3(0f, 0f, -rotationAngle);

        bool mirrored = webCamTexture.videoVerticallyMirrored;
        cameraPreview.uvRect = mirrored ? new Rect(0f, 1f, 1f, -1f) : new Rect(0f, 0f, 1f, 1f);

        RectTransform parentRect = previewRect.parent as RectTransform;
        if (parentRect == null) return;
        Vector2 parentSize = parentRect.rect.size;
        if (parentSize.x <= 0f || parentSize.y <= 0f) return;

        // Aspect ratio of the image as it appears on screen after rotation.
        bool isSideways = Mathf.Abs(rotationAngle) % 180 == 90;
        float cameraAspect = (float)webCamTexture.width / webCamTexture.height;
        float displayedAspect = isSideways ? 1f / cameraAspect : cameraAspect;
        float parentAspect = parentSize.x / parentSize.y;

        // Fill: cover the parent (crop overflow). Fit: show the whole image inside the parent.
        bool matchParentWidth = fillPreviewArea ? displayedAspect < parentAspect : displayedAspect > parentAspect;
        float displayedWidth = matchParentWidth ? parentSize.x : parentSize.y * displayedAspect;
        float displayedHeight = matchParentWidth ? parentSize.x / displayedAspect : parentSize.y;

        // The rect is sized before rotation, so swap width/height when the image is sideways.
        Vector2 centered = new Vector2(0.5f, 0.5f);
        previewRect.anchorMin = centered;
        previewRect.anchorMax = centered;
        previewRect.pivot = centered;
        previewRect.anchoredPosition = Vector2.zero;
        previewRect.localScale = Vector3.one;
        previewRect.sizeDelta = isSideways
            ? new Vector2(displayedHeight, displayedWidth)
            : new Vector2(displayedWidth, displayedHeight);
    }

    private void SetStatus(string message)
    {
        if (statusText != null) statusText.text = message;
    }
}
