using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Captures a target GameObject and all of its children as an isolated PNG snapshot
/// and writes the resulting image to the device's persistent data path
/// (Application.persistentDataPath/Snapshots). Supports both UI elements (RectTransform,
/// Image, TextMeshProUGUI, etc. under a Canvas) and world-space objects (SpriteRenderer,
/// MeshRenderer, etc.).
/// </summary>
public class GameObjectPngExporter : MonoBehaviour
{
    private const int TempCaptureLayer = 31;
    private const float DefaultOrthographicPadding = 0.25f;
    private const int DefaultTextureSize = 1024;
    private const string OutputFolderName = "Snapshots";
    private const float CameraDistance = 10f;

    [Header("Capture Settings")]
    [Tooltip("GameObject (and all children) to capture. UI elements (with a RectTransform) and world-space Renderer-based objects are both supported.")]
    public GameObject target;

    [Tooltip("File name (without extension) used when saving the PNG.")]
    public string fileName = "Snapshot";

    [Tooltip("Background color of the capture. Alpha 0 produces a transparent PNG.")]
    public Color backgroundColor = new Color(0f, 0f, 0f, 0f);

    [Header("UI Capture Settings")]
    [Tooltip("Multiplier applied to the target's on-screen pixel size for supersampling (e.g. 2 for a higher quality capture).")]
    public float uiResolutionScale = 1f;

    [Header("World Space Capture Settings")]
    [Tooltip("Width and height (in pixels) of the captured PNG for world-space (Renderer-based) targets. The capture is always square.")]
    public int textureSize = DefaultTextureSize;

    [Tooltip("Extra world-space padding added around the target's bounds for world-space (Renderer-based) targets.")]
    public float padding = DefaultOrthographicPadding;

    /// <summary>
    /// Captures <see cref="target"/> and all of its children into a PNG file. Returns the
    /// absolute path to the saved file, or null if the capture failed. Bound to the Inspector
    /// context menu for quick testing in the Editor.
    /// </summary>
    [ContextMenu("Capture PNG")]
    public void CaptureToPng()
    {
        print(CaptureGameObjectToPng(target, fileName, backgroundColor, uiResolutionScale, textureSize, padding));
    }

    /// <summary>
    /// Renders the given root GameObject and all of its children in isolation, encodes the
    /// result as a PNG, and writes it to Application.persistentDataPath/Snapshots/{fileName}.png.
    /// Automatically chooses a UI capture path (for GameObjects with a RectTransform, e.g. Canvas
    /// children built from Image/TextMeshProUGUI) or a world-space capture path (for GameObjects
    /// with Renderer components, e.g. SpriteRenderer/MeshRenderer).
    /// </summary>
    public static string CaptureGameObjectToPng(
        GameObject root,
        string fileName,
        Color? backgroundColor = null,
        float uiResolutionScale = 1f,
        int worldTextureSize = DefaultTextureSize,
        float worldPadding = DefaultOrthographicPadding)
    {
        Texture2D snapshot = CaptureGameObjectToTexture(root, backgroundColor, uiResolutionScale, worldTextureSize, worldPadding);
        if (snapshot == null)
        {
            return null;
        }

        byte[] pngBytes = snapshot.EncodeToPNG();
        UnityEngine.Object.DestroyImmediate(snapshot);

        if (pngBytes == null || pngBytes.Length == 0)
        {
            Debug.LogError($"[GameObjectPngExporter] EncodeToPNG produced no data for '{root.name}'.");
            return null;
        }

        string savedPath = WritePngToDisk(pngBytes, fileName);
        Debug.Log($"[GameObjectPngExporter] Saved snapshot of '{root.name}' to '{savedPath}'.");
        return savedPath;
    }

    /// <summary>
    /// Renders the given root GameObject and all of its children in isolation and returns the
    /// result as an in-memory, readable Texture2D (no file is written to disk). Automatically
    /// chooses a UI capture path (for GameObjects with a RectTransform, e.g. Canvas children built
    /// from Image/TextMeshProUGUI) or a world-space capture path (for GameObjects with Renderer
    /// components, e.g. SpriteRenderer/MeshRenderer). Callers are responsible for destroying the
    /// returned Texture2D when it is no longer needed.
    /// </summary>
    public static Texture2D CaptureGameObjectToTexture(
        GameObject root,
        Color? backgroundColor = null,
        float uiResolutionScale = 1f,
        int worldTextureSize = DefaultTextureSize,
        float worldPadding = DefaultOrthographicPadding)
    {
        if (root == null)
        {
            Debug.LogError("[GameObjectPngExporter] CaptureGameObjectToTexture: root is null.");
            return null;
        }

        Color clearColor = backgroundColor ?? new Color(0f, 0f, 0f, 0f);

        RectTransform rectTransform = root.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            return CaptureUiGameObjectToTexture(root, rectTransform, clearColor, uiResolutionScale);
        }

        return CaptureWorldGameObjectToTexture(root, clearColor, worldTextureSize, worldPadding);
    }

    /// <summary>
    /// Renders the given root GameObject and all of its children in isolation and wraps the
    /// result in a Sprite using a centered pivot. Convenience wrapper around
    /// <see cref="CaptureGameObjectToTexture"/> for callers that need an Image/SpriteRenderer-ready
    /// asset instead of a raw Texture2D.
    /// </summary>
    public static Sprite CaptureGameObjectToSprite(
        GameObject root,
        Color? backgroundColor = null,
        float uiResolutionScale = 1f,
        int worldTextureSize = DefaultTextureSize,
        float worldPadding = DefaultOrthographicPadding)
    {
        Texture2D texture = CaptureGameObjectToTexture(root, backgroundColor, uiResolutionScale, worldTextureSize, worldPadding);
        if (texture == null)
        {
            return null;
        }

        Rect fullTextureRect = new Rect(0f, 0f, texture.width, texture.height);
        Vector2 centerPivot = new Vector2(0.5f, 0.5f);
        return Sprite.Create(texture, fullTextureRect, centerPivot);
    }

    /// <summary>
    /// Captures a UI GameObject (and all of its children) without ever modifying the original
    /// GameObject: a clone is instantiated under a World Space Canvas (which Unity never
    /// auto-repositions, unlike Screen Space modes), isolated on a temporary layer, and framed by
    /// an orthographic camera sized to its exact world bounds, mirroring the technique used for
    /// world-space Renderer captures. The clone is destroyed afterward.
    /// </summary>
    private static Texture2D CaptureUiGameObjectToTexture(
        GameObject root,
        RectTransform rectTransform,
        Color clearColor,
        float resolutionScale)
    {
        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(rectTransform);

        Vector3 lossyScale = rectTransform.lossyScale;
        int pixelWidth = Mathf.Max(1, Mathf.RoundToInt(rectTransform.rect.width * Mathf.Abs(lossyScale.x) * resolutionScale));
        int pixelHeight = Mathf.Max(1, Mathf.RoundToInt(rectTransform.rect.height * Mathf.Abs(lossyScale.y) * resolutionScale));

        GameObject tempCanvasHolder = new GameObject("GameObjectPngExporter_TempCanvas", typeof(RectTransform));
        GameObject tempCameraHolder = new GameObject("GameObjectPngExporter_TempCamera");
        Canvas tempCanvas = tempCanvasHolder.AddComponent<Canvas>();
        Camera tempCamera = tempCameraHolder.AddComponent<Camera>();
        RenderTexture renderTexture = null;
        GameObject clone = null;

        try
        {
            tempCanvas.renderMode = RenderMode.WorldSpace;

            const bool preserveWorldTransform = true;
            clone = UnityEngine.Object.Instantiate(root, tempCanvasHolder.transform, preserveWorldTransform);
            RectTransform cloneRectTransform = clone.GetComponent<RectTransform>();

            tempCanvasHolder.layer = TempCaptureLayer;
            AssignTemporaryLayer(clone, TempCaptureLayer);

            Bounds bounds = CalculateRectTransformWorldBounds(cloneRectTransform);

            renderTexture = new RenderTexture(pixelWidth, pixelHeight, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            ConfigureUiWorldCamera(tempCamera, bounds, cloneRectTransform, clearColor);
            tempCamera.targetTexture = renderTexture;

            Canvas.ForceUpdateCanvases();
            tempCamera.Render();

            return ReadRenderTextureToTexture2D(renderTexture);
        }
        finally
        {
            if (clone != null)
            {
                UnityEngine.Object.DestroyImmediate(clone);
            }

            tempCamera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(tempCameraHolder);
            UnityEngine.Object.DestroyImmediate(tempCanvasHolder);

            if (renderTexture != null)
            {
                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }
    }

    /// <summary>Computes the world-space bounds of a RectTransform from its four world corners.</summary>
    private static Bounds CalculateRectTransformWorldBounds(RectTransform rectTransform)
    {
        Vector3[] worldCorners = new Vector3[4];
        rectTransform.GetWorldCorners(worldCorners);

        Bounds bounds = new Bounds(worldCorners[0], Vector3.zero);
        for (int i = 1; i < worldCorners.Length; i++)
        {
            bounds.Encapsulate(worldCorners[i]);
        }
        return bounds;
    }

    /// <summary>Positions an orthographic camera to frame the given RectTransform bounds along its own plane normal.</summary>
    private static void ConfigureUiWorldCamera(Camera camera, Bounds bounds, RectTransform rectTransform, Color clearColor)
    {
        Vector3 planeNormal = rectTransform.forward.sqrMagnitude > 0.0001f ? rectTransform.forward : Vector3.forward;

        camera.transform.position = bounds.center - planeNormal * CameraDistance;
        camera.transform.rotation = Quaternion.LookRotation(planeNormal, rectTransform.up);

        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(0.001f, bounds.extents.y);
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = CameraDistance * 2f;

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = clearColor;
        camera.cullingMask = 1 << TempCaptureLayer;
        camera.allowHDR = false;
        camera.allowMSAA = true;
    }

    /// <summary>
    /// Captures a world-space GameObject (and all of its children) by isolating every Renderer
    /// on a temporary layer and photographing the combined bounds with an orthographic camera.
    /// </summary>
    private static Texture2D CaptureWorldGameObjectToTexture(
        GameObject root,
        Color clearColor,
        int textureSize,
        float padding)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
        {
            Debug.LogError($"[GameObjectPngExporter] '{root.name}' has no RectTransform or Renderer components to capture.");
            return null;
        }

        Bounds bounds = CalculateCombinedBounds(renderers);

        GameObject cameraHolder = new GameObject("GameObjectPngExporter_TempCamera");
        Camera captureCamera = cameraHolder.AddComponent<Camera>();
        RenderTexture renderTexture = null;
        int[] originalLayers = null;

        try
        {
            originalLayers = AssignTemporaryLayer(root, TempCaptureLayer);

            ConfigureWorldCamera(captureCamera, bounds, padding, clearColor);

            renderTexture = new RenderTexture(textureSize, textureSize, 24, RenderTextureFormat.ARGB32)
            {
                antiAliasing = 4
            };

            captureCamera.targetTexture = renderTexture;
            captureCamera.Render();

            return ReadRenderTextureToTexture2D(renderTexture);
        }
        finally
        {
            RestoreLayers(root, originalLayers);

            captureCamera.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(cameraHolder);

            if (renderTexture != null)
            {
                RenderTexture.active = null;
                renderTexture.Release();
                UnityEngine.Object.DestroyImmediate(renderTexture);
            }
        }
    }

    /// <summary>Combines the world-space bounds of every renderer into a single bounds volume.</summary>
    private static Bounds CalculateCombinedBounds(Renderer[] renderers)
    {
        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }
        return bounds;
    }

    /// <summary>Assigns a temporary layer to the root and all of its children, returning their original layers.</summary>
    private static int[] AssignTemporaryLayer(GameObject root, int temporaryLayer)
    {
        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        int[] originalLayers = new int[transforms.Length];
        for (int i = 0; i < transforms.Length; i++)
        {
            originalLayers[i] = transforms[i].gameObject.layer;
            transforms[i].gameObject.layer = temporaryLayer;
        }
        return originalLayers;
    }

    /// <summary>Restores the original layer of the root and all of its children.</summary>
    private static void RestoreLayers(GameObject root, int[] originalLayers)
    {
        if (originalLayers == null) return;

        Transform[] transforms = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < transforms.Length && i < originalLayers.Length; i++)
        {
            transforms[i].gameObject.layer = originalLayers[i];
        }
    }

    /// <summary>Positions an orthographic camera to frame the given bounds and isolates it to the capture layer.</summary>
    private static void ConfigureWorldCamera(Camera camera, Bounds bounds, float padding, Color clearColor)
    {
        camera.transform.position = bounds.center + Vector3.back * CameraDistance;
        camera.transform.rotation = Quaternion.identity;

        camera.orthographic = true;
        camera.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x) + padding;
        camera.nearClipPlane = 0.01f;
        camera.farClipPlane = CameraDistance * 2f;

        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = clearColor;
        camera.cullingMask = 1 << TempCaptureLayer;
        camera.allowHDR = false;
        camera.allowMSAA = true;
    }

    /// <summary>Reads the contents of a RenderTexture into a new readable Texture2D.</summary>
    private static Texture2D ReadRenderTextureToTexture2D(RenderTexture renderTexture)
    {
        RenderTexture.active = renderTexture;
        Texture2D texture = new Texture2D(renderTexture.width, renderTexture.height, TextureFormat.RGBA32, false);
        texture.ReadPixels(new Rect(0, 0, renderTexture.width, renderTexture.height), 0, 0);
        texture.Apply();
        RenderTexture.active = null;
        return texture;
    }

    /// <summary>Writes PNG bytes to Application.persistentDataPath/Snapshots/{fileName}.png and returns the full path.</summary>
    private static string WritePngToDisk(byte[] pngBytes, string fileName)
    {
        string safeFileName = string.IsNullOrEmpty(fileName) ? "Snapshot" : fileName;
        if (!safeFileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            safeFileName += ".png";
        }

        string outputFolder = Path.Combine(Application.persistentDataPath, OutputFolderName);
        Directory.CreateDirectory(outputFolder);

        string fullPath = Path.Combine(outputFolder, safeFileName);
        File.WriteAllBytes(fullPath, pngBytes);
        return fullPath;
    }
}
