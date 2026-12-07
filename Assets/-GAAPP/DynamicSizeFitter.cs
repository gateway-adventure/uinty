using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
[ExecuteInEditMode]
public class DynamicSizeUpdater : MonoBehaviour
{
    public enum FitMode
    {
        Unconstrained,
        MinSize,
        PreferredSize
    }

    [Header("Width Settings")]
    public FitMode widthFit = FitMode.PreferredSize;
    public float widthPadding = 0f;

    [Header("Height Settings")]
    public FitMode heightFit = FitMode.PreferredSize;
    public float heightPadding = 0f;

    private RectTransform rectTransform;
    private LayoutGroup layoutGroup;
    private ContentSizeFitter contentSizeFitter;

    void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        layoutGroup = GetComponent<LayoutGroup>();
        contentSizeFitter = GetComponent<ContentSizeFitter>();

        if (contentSizeFitter != null)
        {
            Debug.LogWarning("DynamicSizeUpdater works as a replacement for ContentSizeFitter. Consider removing ContentSizeFitter.");
        }
    }

    void Update()
    {
        UpdateSize();
    }

    private void UpdateSize()
    {
        float newWidth = rectTransform.sizeDelta.x;
        float newHeight = rectTransform.sizeDelta.y;

        if (widthFit != FitMode.Unconstrained)
        {
            newWidth = CalculateSize(axis: 0, fitMode: widthFit) + widthPadding;
        }

        if (heightFit != FitMode.Unconstrained)
        {
            newHeight = CalculateSize(axis: 1, fitMode: heightFit) + heightPadding;
        }

        rectTransform.sizeDelta = new Vector2(newWidth, newHeight);

        // Mark layout as dirty for rebuild
        LayoutRebuilder.MarkLayoutForRebuild(rectTransform);
    }

    private float CalculateSize(int axis, FitMode fitMode)
    {
        if (layoutGroup != null && layoutGroup.gameObject.activeInHierarchy)
        {
            // If there's an active LayoutGroup, use its calculated sizes
            if (fitMode == FitMode.MinSize)
            {
                return LayoutUtility.GetMinSize(rectTransform, axis);
            }
            else if (fitMode == FitMode.PreferredSize)
            {
                return LayoutUtility.GetPreferredSize(rectTransform, axis);
            }
        }

        // If no active LayoutGroup, fallback to RectTransform's size
        if (axis == 0)
        {
            return rectTransform.rect.width;
        }
        else
        {
            return rectTransform.rect.height;
        }
    }
}
