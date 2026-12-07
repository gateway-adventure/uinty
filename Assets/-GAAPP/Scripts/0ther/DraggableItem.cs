using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableObject : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Drag Settings")]
    [SerializeField] private bool constrainToScreen = true;

    [Header("Scale Settings")]
    [SerializeField] private Slider scaleSlider;
    [SerializeField] private float minScale = 0.5f;
    [SerializeField] private float maxScale = 3f;

    private RectTransform rectTransform;
    private Canvas parentCanvas;
    // World-space offset between the pointer and the object at drag start.
    // Using world space (instead of parent-local space) keeps this valid even
    // if another script reparents this object mid-drag (e.g. PinControler),
    // since the object's parent-local coordinates change when its parent changes
    // but its world position does not.
    private Vector3 dragWorldOffset;
    private RawImage rawImage;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        rawImage = GetComponent<RawImage>();
        parentCanvas = GetComponentInParent<Canvas>();
    }

    /// <summary>
    /// Unity calls this automatically whenever this transform's parent changes
    /// (including runtime re-parenting via SetParent). Re-resolving the canvas
    /// here keeps dragging correct after the object is moved between parents,
    /// without needing to cache the reference manually elsewhere.
    /// </summary>
    private void OnTransformParentChanged()
    {
        parentCanvas = GetComponentInParent<Canvas>();
    }

    private void Start()
    {
        if (scaleSlider != null)
        {
            scaleSlider.minValue = 0f;
            scaleSlider.maxValue = 1f;
            scaleSlider.value = 0.5f;
            scaleSlider.onValueChanged.AddListener(SetScale);
        }
    }

    private void OnDestroy()
    {
        if (scaleSlider != null)
        {
            scaleSlider.onValueChanged.RemoveListener(SetScale);
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (rectTransform == null || parentCanvas == null) return;

        // Project the pointer onto the object's own rect plane in world space,
        // then store the offset from the object's current world position.
        // This offset stays correct even if this object gets reparented
        // (e.g. by PinControler) between this call and OnDrag.
        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            rectTransform,
            eventData.position,
            parentCanvas.worldCamera,
            out Vector3 worldPointerPosition
        );

        dragWorldOffset = worldPointerPosition - rectTransform.position;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (rectTransform == null || parentCanvas == null) return;

        RectTransformUtility.ScreenPointToWorldPointInRectangle(
            rectTransform,
            eventData.position,
            parentCanvas.worldCamera,
            out Vector3 worldPointerPosition
        );

        Vector3 newWorldPosition = worldPointerPosition - dragWorldOffset;

        if (constrainToScreen)
        {
            newWorldPosition = ClampToScreen(newWorldPosition);
        }

        rectTransform.position = newWorldPosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
    }

    public void SetScale(float sliderValue)
    {
        float scale = Mathf.Lerp(minScale, maxScale, sliderValue);
        rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    public void ResetToCenter()
    {
        rectTransform.anchoredPosition = Vector2.zero;
    }

    public void RotateRight()
    {
        if (rawImage != null && rawImage.texture != null)
        {
            Texture previousTexture = rawImage.texture;
            Texture2D rotatedTexture = RotateTextureClockwise(rawImage.texture as Texture2D);
            if (rotatedTexture == null) return;
            rawImage.texture = rotatedTexture;
            Destroy(previousTexture); // the pre-rotation copy is no longer displayed
            
            AspectRatioFitter fitter = GetComponent<AspectRatioFitter>();
            if (fitter != null)
            {
                fitter.aspectRatio = (float)rotatedTexture.width / rotatedTexture.height;
            }
        }
    }

    public void RotateLeft()
    {
        if (rawImage != null && rawImage.texture != null)
        {
            Texture previousTexture = rawImage.texture;
            Texture2D rotatedTexture = RotateTextureCounterClockwise(rawImage.texture as Texture2D);
            if (rotatedTexture == null) return;
            rawImage.texture = rotatedTexture;
            Destroy(previousTexture); // the pre-rotation copy is no longer displayed
            
            AspectRatioFitter fitter = GetComponent<AspectRatioFitter>();
            if (fitter != null)
            {
                fitter.aspectRatio = (float)rotatedTexture.width / rotatedTexture.height;
            }
        }
    }

    private Texture2D RotateTextureClockwise(Texture2D source)
    {
        if (source == null) return null;
        
        int width = source.width;
        int height = source.height;
        Texture2D result = new Texture2D(height, width, source.format, false);
        Color[] pixels = source.GetPixels();
        Color[] rotatedPixels = new Color[pixels.Length];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int srcIndex = y * width + x;
                int dstIndex = x * height + (height - 1 - y);
                rotatedPixels[dstIndex] = pixels[srcIndex];
            }
        }

        result.SetPixels(rotatedPixels);
        result.Apply();
        return result;
    }

    private Texture2D RotateTextureCounterClockwise(Texture2D source)
    {
        if (source == null) return null;
        
        int width = source.width;
        int height = source.height;
        Texture2D result = new Texture2D(height, width, source.format, false);
        Color[] pixels = source.GetPixels();
        Color[] rotatedPixels = new Color[pixels.Length];

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int srcIndex = y * width + x;
                int dstIndex = (width - 1 - x) * height + y;
                rotatedPixels[dstIndex] = pixels[srcIndex];
            }
        }

        result.SetPixels(rotatedPixels);
        result.Apply();
        return result;
    }

    private Vector3 ClampToScreen(Vector3 worldPosition)
    {
        RectTransform parentRect = rectTransform.parent as RectTransform;
        if (parentRect == null) return worldPosition;

        // Clamp in the CURRENT parent's local space (whichever parent that is
        // right now), then convert back to world space.
        Vector3 localPosition = parentRect.InverseTransformPoint(worldPosition);

        Vector2 minPosition = parentRect.rect.min - rectTransform.rect.min;
        Vector2 maxPosition = parentRect.rect.max - rectTransform.rect.max;

        localPosition.x = Mathf.Clamp(localPosition.x, minPosition.x, maxPosition.x);
        localPosition.y = Mathf.Clamp(localPosition.y, minPosition.y, maxPosition.y);

        return parentRect.TransformPoint(localPosition);
    }
}
