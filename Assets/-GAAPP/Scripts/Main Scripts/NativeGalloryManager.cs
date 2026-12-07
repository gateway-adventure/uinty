using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Networking;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using System.Threading.Tasks;
using System.Data.Common;

public class NativeGalleryManager : MonoBehaviour
{
    public Local localDataBase;
    public UserManager userManager;
public DragNDropComponentScript dragNDropComponentScript;
    public Image Imageholder;
    public bool nopic;
public Image tempimage;
    // imageID → all Image targets waiting for that file to arrive
    private readonly Dictionary<string, List<Image>> _pendingImageListeners
        = new Dictionary<string, List<Image>>();

    // imageID → decoded sprite, shared by every UI Image showing that picture.
    // Prevents decoding the same file once per pin (the main WebGL memory hog).
    private readonly Dictionary<string, Sprite> _loadedSpriteCache
        = new Dictionary<string, Sprite>();

    // imageID → targets waiting on a decode that is already in progress,
    // so concurrent requests for the same image share a single texture.
    private readonly Dictionary<string, List<Image>> _inFlightImageTargets
        = new Dictionary<string, List<Image>>();

    // Image IDs that were first loaded by task components; freed by ReleaseTaskImages().
    private readonly HashSet<string> _taskScopedImageNames = new HashSet<string>();

    /// <summary>Max side length for a picked image when no override is given.</summary>
#if UNITY_WEBGL && !UNITY_EDITOR
    private const int DefaultPickMaxSize = 1024;
#else
    private const int DefaultPickMaxSize = 1800;
#endif

    // One-shot max size override for the next picked image (0 = use DefaultPickMaxSize).
    private int nextPickMaxSize;

    /// <summary>
    /// Raised by supabase.Image_Download_Async once a file has been written to disk.
    /// NativeGalleryManager subscribes and flushes registered targets automatically.
    /// </summary>
    public static event Action<string> OnImageDownloaded;

    /// <summary>Raise this from supabase.cs after writing the image file to disk.</summary>
    public static void RaiseImageDownloaded(string imageID) => OnImageDownloaded?.Invoke(imageID);

    private void OnEnable()  => OnImageDownloaded += HandleImageDownloaded;
    private void OnDisable() => OnImageDownloaded -= HandleImageDownloaded;

    private void HandleImageDownloaded(string imageName) => NotifyImageReady(imageName);

    /// <summary>
    /// Flushes every registered Image target for imageID once its file is on disk.
    /// </summary>
    public void NotifyImageReady(string imageName)
    {
        if (!_pendingImageListeners.TryGetValue(imageName, out var targets)) return;
        _pendingImageListeners.Remove(imageName);

        bool isTaskScoped = _taskScopedImageNames.Contains(imageName);
        foreach (var img in targets)
        {
            if (img != null)
                Pull_ImageToUI(imageName, img, isTaskScoped);
        }
    }

    [Header("Crop Settings")]
    public bool enableCropping = true;
    public GameObject cropPopup;
    public RawImage cropPreviewImage;
    public RectTransform cropFrame;
    public Image crop;
    public DraggableObject draggableObject;
    public Button confirmCropButton;
    public Button closeCropButton;
    public Button centerButton;
    public Slider scaleSlider;
    public Canvas canvas;
    public string Type;
    public TaskCompletionSource<bool> done = new TaskCompletionSource<bool>();
 
    private Texture2D currentTexture;
    private string currentImageID;
    private Image currentTargetImage;
    private AspectRatioFitter aspectRatioFitter;

    private void Start()
    {
        
        if (confirmCropButton != null)
            confirmCropButton.onClick.AddListener(OnConfirmCrop);

        if (closeCropButton != null)
            closeCropButton.onClick.AddListener(OnCloseCrop);

        if (centerButton != null)
            centerButton.onClick.AddListener(() =>
            {
                if (draggableObject != null)
                    draggableObject.ResetToCenter();
            });

        if (cropPopup != null)
            cropPopup.SetActive(false);

        if (cropPreviewImage != null)
        {
            aspectRatioFitter = cropPreviewImage.GetComponent<AspectRatioFitter>();
            if (aspectRatioFitter == null)
            {
                aspectRatioFitter = cropPreviewImage.gameObject.AddComponent<AspectRatioFitter>();
            }
            aspectRatioFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }
    }

    /// <summary>
    /// Opens the platform image picker and saves the result under <paramref name="imageName"/>.
    /// <paramref name="maxPickSize"/> caps the longest side of the saved image (0 = default size).
    /// </summary>
    public void PickImage(string imageName, Image img, int maxPickSize = 0)
    {
        nextPickMaxSize = maxPickSize;

        print("BB");
#if UNITY_WEBGL && !UNITY_EDITOR
        WebGLImagePicker.PickImage(tex =>
        {
            if (tex != null)
                OnImageLoaded(tex, imageName, img);
        });
#else
        NativeGallery.GetImageFromGallery(path =>
        {
            if (!string.IsNullOrEmpty(path))
            {
                StartCoroutine(LoadImageFromPath(path, imageName, img));
            }
        }, "Select Image", "image/*");
#endif
   print("BBB");
    }

    /// <summary>
    /// Loads a picked image asynchronously.
    /// Uses NativeGallery.LoadImageAtPathAsync as the primary loader — it converts HEIC
    /// to JPEG at the OS level and downscales to maxSize before Unity ever touches the
    /// pixel data, preventing out-of-memory crashes on large iPhone images.
    /// Falls back to UnityWebRequest for standard JPEG/PNG files if the primary fails.
    /// </summary>
    private IEnumerator LoadImageFromPath(string path, string imageName, Image img)
    {
        const int MaxPickSize = 2048;

        // Primary: NativeGallery handles HEIC → JPEG conversion + OS-level resize
        System.Threading.Tasks.Task<Texture2D> loadTask =
            NativeGallery.LoadImageAtPathAsync(path, MaxPickSize, markTextureNonReadable: false);
        yield return new WaitUntil(() => loadTask.IsCompleted);

        if (!loadTask.IsFaulted && loadTask.Result != null)
        {
            OnImageLoaded(loadTask.Result, imageName, img);
            yield break;
        }

        Debug.LogWarning($"[NativeGalleryManager] LoadImageAtPathAsync failed for '{path}' — retrying with WebRequest.");

        // Fallback: UnityWebRequest for plain JPEG/PNG files
        string uri = "file://" + path;
        using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(uri, false))
        {
            yield return request.SendWebRequest();

            if (request.result == UnityWebRequest.Result.Success)
            {
                Texture2D tex = DownloadHandlerTexture.GetContent(request);
                if (tex != null)
                {
                    OnImageLoaded(tex, imageName, img);
                }
                else
                {
                    Debug.LogError($"[NativeGalleryManager] Texture is null after WebRequest loading: {path}");
                }
            }
            else
            {
                Debug.LogError($"[NativeGalleryManager] Both loaders failed for image: {path} — {request.error}");
            }
        }
    }

    public void SaveTextureAsPng(string imageName, Image targetUIImage)
    {
        if (targetUIImage == null || targetUIImage.sprite == null)
            return;
   
  
        SaveTextureDirectly(imageName, targetUIImage.sprite.texture);

   
    }

/// <summary>
/// Loads the image from disk into the target UI Image.
/// If the file does not exist yet, registers the target as a listener
/// so it is automatically populated once the download completes.
/// </summary>
public void Pull_ImageToUI(string imageName, Image targetUIImage)
{
    Pull_ImageToUI(imageName, targetUIImage, false);
}

/// <summary>
/// Same as Pull_ImageToUI, but marks the image as belonging to the open task so
/// ReleaseTaskImages() can free it when the task closes. Images already used
/// elsewhere (adventure cards, profile, ...) are never marked.
/// </summary>
public void Pull_TaskImageToUI(string imageName, Image targetUIImage)
{
    Pull_ImageToUI(imageName, targetUIImage, true);
}

private void Pull_ImageToUI(string imageName, Image targetUIImage, bool isTaskScoped)
{
    if (string.IsNullOrEmpty(imageName))
        return;

    bool alreadyKnown = _loadedSpriteCache.ContainsKey(imageName) || _inFlightImageTargets.ContainsKey(imageName);
    if (!isTaskScoped)
        _taskScopedImageNames.Remove(imageName);        // used outside tasks → keep it alive
    else if (!alreadyKnown)
        _taskScopedImageNames.Add(imageName);

    // Already decoded: share the same sprite instead of decoding again.
    if (_loadedSpriteCache.TryGetValue(imageName, out Sprite cachedSprite))
    {
        if (cachedSprite != null)
        {
            if (targetUIImage != null) targetUIImage.sprite = cachedSprite;
            return;
        }
        _loadedSpriteCache.Remove(imageName);
    }

    // Decode already running: just wait for it.
    if (_inFlightImageTargets.TryGetValue(imageName, out List<Image> waitingTargets))
    {
        if (targetUIImage != null && !waitingTargets.Contains(targetUIImage))
            waitingTargets.Add(targetUIImage);
        return;
    }
        
    string path;
    // if (imageName==("0"))
    // {
    //     path = Path.Combine(Application.dataPath, "Resources/Icons/" + imageName + ".png");
    // }
    // else
    // {
        path = Path.Combine(localDataBase.filePathImages, imageName + ".png");
    // }

    if (!File.Exists(path))
    {
        nopic = true;

        // Register listener — will be called by NotifyImageReady once downloaded
        if (targetUIImage != null)
        {
            if (!_pendingImageListeners.TryGetValue(imageName, out var list))
            {
                list = new List<Image>();
                _pendingImageListeners[imageName] = list;
            }
            if (!list.Contains(targetUIImage))
                list.Add(targetUIImage);
        }

        return;
    }

    nopic = false;

    var targets = new List<Image>();
    if (targetUIImage != null) targets.Add(targetUIImage);
    _inFlightImageTargets[imageName] = targets;

    StartCoroutine(LoadAndApplySpriteFromDisk(imageName, path));
}

/// <summary>
/// Frees every image that was loaded only for task components (board and pin images).
/// Call this after the task's component GameObjects have been destroyed.
/// </summary>
public void ReleaseTaskImages()
{
    foreach (string imageName in _taskScopedImageNames)
    {
        if (_loadedSpriteCache.TryGetValue(imageName, out Sprite sprite))
        {
            DestroySpriteAndTexture(sprite);
            _loadedSpriteCache.Remove(imageName);
        }
        _pendingImageListeners.Remove(imageName);
        _inFlightImageTargets.Remove(imageName);
    }
    _taskScopedImageNames.Clear();
}

/// <summary>
/// Drops a cached image so the next Pull_ImageToUI re-reads it from disk.
/// The old sprite is not destroyed because UI Images may still be showing it.
/// </summary>
public void InvalidateCachedImage(string imageName)
{
    if (string.IsNullOrEmpty(imageName)) return;
    if (imageName.EndsWith(".png")) imageName = imageName.Substring(0, imageName.Length - ".png".Length);
    _loadedSpriteCache.Remove(imageName);
}

private static void DestroySpriteAndTexture(Sprite sprite)
{
    if (sprite == null) return;
    if (sprite.texture != null) Destroy(sprite.texture);
    Destroy(sprite);
}

/// <summary>
/// Stores the decoded sprite in the cache and applies it to every target that asked for it.
/// If the task was closed while decoding (request cancelled), the sprite is freed instead.
/// </summary>
private void CompleteImageLoad(string imageName, Sprite sprite)
{
    if (!_inFlightImageTargets.TryGetValue(imageName, out List<Image> targets))
    {
        DestroySpriteAndTexture(sprite);
        return;
    }
    _inFlightImageTargets.Remove(imageName);

    if (sprite == null) return;

    _loadedSpriteCache[imageName] = sprite;
    foreach (Image target in targets)
    {
        if (target != null) target.sprite = sprite;
    }
}

/// <summary>
/// Loads a saved image from disk asynchronously and applies it to the target UI Image.
/// Uses UnityWebRequest with a properly encoded URI (required on iOS), with a
/// synchronous LoadImage fallback if the request fails.
/// </summary>
private IEnumerator LoadAndApplySpriteFromDisk(string imageName, string path)
{
#if UNITY_WEBGL && !UNITY_EDITOR
    // On WebGL saved files live in Emscripten's virtual FS (IndexedDB), which the
    // browser cannot fetch via file:// — read the bytes directly instead.
    CompleteImageLoad(imageName, CreateSpriteFromFile(path));
    yield break;
#else
    // Uri.AbsoluteUri percent-encodes the path, which is required for file:// URIs on iOS.
    string uri = new Uri(path).AbsoluteUri;

    using (UnityWebRequest request = UnityWebRequestTexture.GetTexture(uri, true))
    {
        yield return request.SendWebRequest();

        if (request.result == UnityWebRequest.Result.Success)
        {
            Texture2D tex = DownloadHandlerTexture.GetContent(request);
            if (tex == null)
            {
                Debug.LogWarning($"[NativeGalleryManager] Pull_ImageToUI: texture null after loading '{path}'.");
                CompleteImageLoad(imageName, null);
                yield break;
            }

            CompleteImageLoad(imageName, Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * 0.5f));
            yield break;
        }

        Debug.LogWarning($"[NativeGalleryManager] Pull_ImageToUI WebRequest failed for '{path}': {request.error} — falling back to synchronous load.");
    }

    // Fallback: synchronous LoadImage (safe for pre-scaled saved images which are at most 1800px)
    CompleteImageLoad(imageName, CreateSpriteFromFile(path));
#endif
}

/// <summary>
/// Synchronously reads and decodes a saved image file into a sprite.
/// No mipmaps and no CPU-side copy are kept, which roughly halves its memory cost.
/// Returns null if the file is missing or cannot be decoded.
/// </summary>
private Sprite CreateSpriteFromFile(string path)
{
    if (!File.Exists(path))
    {
        Debug.LogError($"[NativeGalleryManager] Pull_ImageToUI: file not found at '{path}'.");
        return null;
    }

    Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
    if (!texture.LoadImage(File.ReadAllBytes(path), true))
    {
        Debug.LogError($"[NativeGalleryManager] Pull_ImageToUI: could not decode saved image '{path}'.");
        Destroy(texture);
        return null;
    }

    return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.one * 0.5f);
}

    private void OnImageLoaded(Texture2D tex, string imageID, Image targetUIImage)
    {
        int maxSize = nextPickMaxSize > 0 ? Mathf.Min(nextPickMaxSize, DefaultPickMaxSize) : DefaultPickMaxSize;
        nextPickMaxSize = 0;
        
        Texture2D readable = MakeReadableCopyPreservingAspect(tex, maxSize);

        // The picker's original (often full-resolution) texture is no longer needed.
        if (tex != null && tex != readable)
            Destroy(tex);

        if (enableCropping && cropPopup != null)
        {
            currentTexture = readable;
            currentImageID = imageID;
            currentTargetImage = targetUIImage;

            cropPreviewImage.texture = readable;
            
            if (aspectRatioFitter != null && readable != null)
            {
                float aspect = (float)readable.width / (float)readable.height;
                aspectRatioFitter.aspectRatio = aspect;
            }
            
            cropPopup.SetActive(true);
        }
        else
        {
            ApplyFinalImage(imageID, readable, targetUIImage);
        }
    }
private void OnConfirmCrop()
{
    Sprite result = CreateSpriteFromOverlap(
        cropPreviewImage,
        crop,
        canvas
    );

    if (result != null)
    {
        ApplyFinalImage(currentImageID, result.texture, currentTargetImage);

            switch (Type)
            {
                case "profile":
               userManager.UserImage_Confirm(currentTargetImage);
                  break;

                      default:
                
                break;
            }


Type=null;
    }

    CloseCropPopup();
}

private Texture2D RotateTexture(Texture2D source, float angle)
{
    int rotations = Mathf.RoundToInt(angle / 90f) % 4;
    if (rotations < 0) rotations += 4;
    
    if (rotations == 0) return source;
    
    int width = source.width;
    int height = source.height;
    Texture2D result;
    
    if (rotations % 2 == 1)
    {
        result = new Texture2D(height, width, source.format, false);
    }
    else
    {
        result = new Texture2D(width, height, source.format, false);
    }
    
    Color[] pixels = source.GetPixels();
    Color[] rotatedPixels = new Color[pixels.Length];
    
    for (int y = 0; y < height; y++)
    {
        for (int x = 0; x < width; x++)
        {
            int srcIndex = y * width + x;
            int dstIndex = 0;
            
            switch (rotations)
            {
                case 1:
                    dstIndex = x * height + (height - 1 - y);
                    break;
                case 2:
                    dstIndex = (height - 1 - y) * width + (width - 1 - x);
                    break;
                case 3:
                    dstIndex = (width - 1 - x) * height + y;
                    break;
            }
            
            rotatedPixels[dstIndex] = pixels[srcIndex];
        }
    }
    
    result.SetPixels(rotatedPixels);
    result.Apply();
    
    return result;
}

    private void OnCloseCrop()
    {
        CloseCropPopup();
    }
private void CloseCropPopup()
{
    if (draggableObject != null)
    {
        draggableObject.transform.localRotation = Quaternion.identity;
        draggableObject.ResetToCenter();
    }
    
    // Free the preview texture unless the final image ended up using it.
    if (cropPreviewImage != null)
    {
        Texture previewTexture = cropPreviewImage.texture;
        bool usedByTarget = currentTargetImage != null && currentTargetImage.sprite != null
                            && currentTargetImage.sprite.texture == previewTexture;
        cropPreviewImage.texture = null;
        if (previewTexture != null && !usedByTarget)
            Destroy(previewTexture);
    }
    
    cropPopup.SetActive(false);
    
    currentTexture = null;
    currentImageID = null;
    currentTargetImage = null;
}

private void ApplyFinalImage(string imageID, Texture2D tex, Image target)
{
    if (target != null)
    {
        // Just replace the sprite, don't destroy old ones (might be shared by UI)
        target.sprite = Sprite.Create(
            tex,
            new Rect(0, 0, tex.width, tex.height),
            Vector2.one * 0.5f
        );
    }

    SaveTextureDirectly(imageID, tex);
     print("last1");
#if UNITY_WEBGL && !UNITY_EDITOR
    StartCoroutine(DelayedMemoryCleanup());
#endif
}

private IEnumerator DelayedMemoryCleanup()
{
    yield return new WaitForSeconds(0.5f);
    System.GC.Collect();
    Debug.Log("🧹 Memory cleaned");
}




private void SaveTextureDirectly(string imageName, Texture2D tex)
{
    if (tex == null)
    {
        Debug.LogError($"[NativeGalleryManager] SaveTextureDirectly: texture is null for '{imageName}'.");
        return;
    }

    if (!imageName.EndsWith(".png"))
        imageName += ".png";

    // The file on disk is about to change, so the cached sprite is stale.
    InvalidateCachedImage(imageName);

    string path = Path.Combine(localDataBase.filePathImages, imageName);

    // EncodeToPNG returns an empty array when the texture is not CPU-readable.
    // This can happen silently on iOS Metal if the texture was not created via ReadPixels.
    byte[] bytes = tex.EncodeToPNG();
    if (bytes == null || bytes.Length == 0)
    {
        Debug.LogError($"[NativeGalleryManager] SaveTextureDirectly: EncodeToPNG returned empty data for '{imageName}' " +
                       $"(isReadable={tex.isReadable}, format={tex.format}, size={tex.width}x{tex.height}). " +
                       "Texture may not be CPU-readable.");
        return;
    }

    try
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, bytes);
        WebGLFileSystemSync.Sync();
#else
        Directory.CreateDirectory(localDataBase.filePathImages);
        File.WriteAllBytes(path, bytes);
        Debug.Log($"[NativeGalleryManager] Saved '{imageName}' — {bytes.Length / 1024} KB → {path}");

        
#endif
    }
    catch (Exception e)
    {
        Debug.LogError($"[NativeGalleryManager] SaveTextureDirectly: file write failed for '{path}': {e.Message}");
    }
    done.TrySetResult(true);
     done = new TaskCompletionSource<bool>();
}

#if UNITY_WEBGL && !UNITY_EDITOR
    private IEnumerator SaveWebGL(string path, byte[] bytes)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, bytes);
        yield return null;
        WebGLFileSystemSync.Sync();
    }
#endif


public static Sprite CreateSpriteFromOverlap(
    RawImage rawImage,
    Image overlapImage,
    Canvas canvas,
    float pixelsPerUnit = 100f)
{
    Camera cam = canvas.renderMode == RenderMode.ScreenSpaceOverlay
        ? null
        : canvas.worldCamera;

    Rect rawRect = GetScreenRect(rawImage.rectTransform, cam);
    Rect maskRect = GetScreenRect(overlapImage.rectTransform, cam);

    if (!rawRect.Overlaps(maskRect))
        return null;

    Rect overlap = Rect.MinMaxRect(
        Mathf.Max(rawRect.xMin, maskRect.xMin),
        Mathf.Max(rawRect.yMin, maskRect.yMin),
        Mathf.Min(rawRect.xMax, maskRect.xMax),
        Mathf.Min(rawRect.yMax, maskRect.yMax)
    );

    Texture2D tex = rawImage.texture as Texture2D;
    if (tex == null) return null;

    float uMin = (overlap.xMin - rawRect.xMin) / rawRect.width;
    float vMin = (overlap.yMin - rawRect.yMin) / rawRect.height;
    float uMax = (overlap.xMax - rawRect.xMin) / rawRect.width;
    float vMax = (overlap.yMax - rawRect.yMin) / rawRect.height;

    int x = Mathf.RoundToInt(uMin * tex.width);
    int y = Mathf.RoundToInt(vMin * tex.height);
    int w = Mathf.RoundToInt((uMax - uMin) * tex.width);
    int h = Mathf.RoundToInt((vMax - vMin) * tex.height);

    Texture2D cropped = new Texture2D(w, h, TextureFormat.RGBA32, false);
    cropped.SetPixels(tex.GetPixels(x, y, w, h));
    cropped.Apply();

    return Sprite.Create(
        cropped,
        new Rect(0, 0, w, h),
        Vector2.one * 0.5f,
        pixelsPerUnit
    );
}


 
    private static Rect GetScreenRect(RectTransform rt, Camera cam)
    {
        Vector3[] c = new Vector3[4];
        rt.GetWorldCorners(c);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, c[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, c[2]);
        return new Rect(min, max - min);
    }

 private Texture2D MakeReadableCopyPreservingAspect(Texture2D source, int maxSize)
{
    int width = source.width;
    int height = source.height;

    float aspect = (float)width / height;

    if (width > height)
    {
        if (width > maxSize)
        {
            width = maxSize;
            height = Mathf.RoundToInt(maxSize / aspect);
        }
    }
    else
    {
        if (height > maxSize)
        {
            height = maxSize;
            width = Mathf.RoundToInt(maxSize * aspect);
        }
    }
    
    RenderTexture rt = null;
    try
    {
        rt = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);

        RenderTexture.active = rt;
        Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
        tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        tex.Apply();
        
        return tex;
    }
    finally
    {
        RenderTexture.active = null;
        if (rt != null)
            RenderTexture.ReleaseTemporary(rt);
    }
}

    public void Adventure_pick(Image i)
    {
        string ID = localDataBase.ActiveAdventureImageID.text;
        if (string.IsNullOrEmpty(ID))
        {
            ID = localDataBase.StanderTimeStamp().ToString();//IDGenerator
            localDataBase.ActiveAdventureImageID.text = ID;
            localDataBase.Adventure_Push_ImageID(ID);
        }

        PickImage(ID, i);

        if (!enableCropping)
        {
            localDataBase.currentAdventureScript.Image.sprite = i.sprite;
            SaveTextureAsPng(ID, i);
        }
    }



//   public string newimage_Pick( Image i)
//     {
    
//             string ID = StanderTimeStamp().ToString();//IDGenerator
          
     

//         PickImage(ID, i);

//         if (!enableCropping)
//         {
//          localDataBase.currentAdventureScript.Image.sprite = i.sprite;
//             SaveTextureAsPng(ID, i);
         
//         }

      
           
//      return ID;
//     }





  /// <summary>
  /// Opens the picker for the given image. Reuses <paramref name="ID"/> when provided,
  /// otherwise generates a new one. Always returns the image ID the picked file is saved under.
  /// <paramref name="maxPickSize"/> caps the saved image's longest side (0 = default size);
  /// use a small value for icons such as drag-and-drop pins.
  /// </summary>
  public string newimage_Pick( Image i,string ID="", int maxPickSize = 0)
    {
     bool wasEmpty = string.IsNullOrEmpty(ID);


     print(ID);
         if(wasEmpty)
        {
            
              ID = localDataBase.StanderTimeStamp().ToString();//IDGenerator
           
        }
     
          
          
     

        PickImage(ID, i, maxPickSize);

        if (!enableCropping)
        {
        tempimage.sprite = i.sprite;
            SaveTextureAsPng(ID, i);
         
        }

      return ID;
    
    }







    public void Photo_pick(Image i)
    {
        string ID = localDataBase.ActiveAdventureImageID.text;
        if (string.IsNullOrEmpty(ID))
        {
            ID = localDataBase.StanderTimeStamp().ToString();//IDGenerator
            localDataBase.ActiveAdventureImageID.text = ID;
            localDataBase.Adventure_Push_ImageID(ID);
        }

        PickImage(ID, i);

        if (!enableCropping)
        {
            localDataBase.currentAdventureScript.Image.sprite = i.sprite;
            SaveTextureAsPng(ID, i);
        }
    }

public void test()
    {
        print(IDGenerator.NewID());
      
    }



    public void Profile_pick(Image i)
    {
    Type="profile";
        PickImage(userManager.ID, i);
        
      
      
    }











    public void TC_Image_pick(ImageComponentScript imageComponentScript)
    {
        string ID = imageComponentScript.ImageID.text;
        Image i = imageComponentScript.image;

        if (string.IsNullOrEmpty(ID))
        {
            ID = localDataBase.StanderTimeStamp().ToString();//IDGenerator
            imageComponentScript.ImageID.text = ID;
            localDataBase.TC_Image_Push_ImageID(imageComponentScript);
        }

        PickImage(ID, i);
        localDataBase.TC_Image_Push_ImageID(imageComponentScript);
        
        if (!enableCropping)
        {
            SaveTextureAsPng(ID, i);
        }
    }
}
