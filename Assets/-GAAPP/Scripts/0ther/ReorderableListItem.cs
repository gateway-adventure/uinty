using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Drag handler added at runtime by <see cref="ReorderableList"/> to each row.
/// The row follows the pointer while a placeholder shows where it will land.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ReorderableListItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const string PlaceholderName = "Reorder Placeholder";

    private ReorderableList ownerList;
    private RectTransform rectTransform;
    private RectTransform container;
    private TMP_InputField inputField;
    private LayoutElement layoutElement;
    private bool addedLayoutElement;
    private GameObject placeholder;
    private Vector3 grabOffset;
    private int originalIndex;
    private bool reorderEnabled;
    private bool isDragging;
    private bool inputWasInteractable = true;

    /// <summary>True if the transform is the temporary drop placeholder.</summary>
    public static bool IsPlaceholder(Transform candidate)
    {
        return candidate.name == PlaceholderName && candidate.GetComponent<ReorderableListItem>() == null;
    }

    /// <summary>Links this row to the list that owns it.</summary>
    public void Initialize(ReorderableList list)
    {
        ownerList = list;
        if (rectTransform == null) rectTransform = GetComponent<RectTransform>();
        if (inputField == null) inputField = GetComponent<TMP_InputField>();
    }

    /// <summary>Enables or disables dragging; text input is paused while dragging is enabled.</summary>
    public void SetReorderEnabled(bool enabled)
    {
        if (reorderEnabled == enabled) return;
        reorderEnabled = enabled;

        if (!enabled && isDragging) FinishDrag();

        if (inputField == null) return;
        if (enabled)
        {
            inputWasInteractable = inputField.interactable;
            inputField.DeactivateInputField();
            inputField.interactable = false;
        }
        else
        {
            inputField.interactable = inputWasInteractable;
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!reorderEnabled || ownerList == null) return;

        container = transform.parent as RectTransform;
        if (container == null) return;

        isDragging = true;
        originalIndex = transform.GetSiblingIndex();

        CreatePlaceholder();

        layoutElement = GetComponent<LayoutElement>();
        addedLayoutElement = layoutElement == null;
        if (addedLayoutElement) layoutElement = gameObject.AddComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        transform.SetAsLastSibling(); // draw above the other rows

        if (TryGetPointerWorld(eventData, out Vector3 pointerWorld))
            grabOffset = rectTransform.position - pointerWorld;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        if (!TryGetPointerWorld(eventData, out Vector3 pointerWorld)) return;

        Vector3 newPosition = pointerWorld + grabOffset;
        newPosition.x = rectTransform.position.x; // vertical lists: only move up/down
        rectTransform.position = newPosition;

        placeholder.transform.SetSiblingIndex(CalculateDropIndex());
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging) return;
        FinishDrag();
    }

    private void OnDisable()
    {
        if (isDragging) FinishDrag();
    }

    private void CreatePlaceholder()
    {
        placeholder = new GameObject(PlaceholderName, typeof(RectTransform), typeof(LayoutElement));
        RectTransform placeholderRect = (RectTransform)placeholder.transform;
        placeholderRect.SetParent(container, false);
        placeholderRect.sizeDelta = rectTransform.rect.size;

        LayoutElement placeholderLayout = placeholder.GetComponent<LayoutElement>();
        placeholderLayout.preferredWidth = rectTransform.rect.width;
        placeholderLayout.preferredHeight = rectTransform.rect.height;

        placeholderRect.SetSiblingIndex(originalIndex);
    }

    /// <summary>Number of other rows that sit above the dragged row = its new index.</summary>
    private int CalculateDropIndex()
    {
        float draggedY = rectTransform.position.y;
        int rowsAbove = 0;
        foreach (Transform child in container)
        {
            if (child == transform || child == placeholder.transform) continue;
            if (child.position.y > draggedY) rowsAbove++;
        }
        return rowsAbove;
    }

    private void FinishDrag()
    {
        isDragging = false;

        int dropIndex = originalIndex;
        if (placeholder != null)
        {
            dropIndex = placeholder.transform.GetSiblingIndex();
            transform.SetSiblingIndex(dropIndex);
            placeholder.transform.SetParent(null, false);
            Destroy(placeholder);
            placeholder = null;
        }

        if (layoutElement != null)
        {
            if (addedLayoutElement) Destroy(layoutElement);
            else layoutElement.ignoreLayout = false;
            layoutElement = null;
        }

        if (container != null) LayoutRebuilder.MarkLayoutForRebuild(container);

        if (dropIndex != originalIndex && ownerList != null) ownerList.NotifyReordered();
    }

    private bool TryGetPointerWorld(PointerEventData eventData, out Vector3 pointerWorld)
    {
        return RectTransformUtility.ScreenPointToWorldPointInRectangle(
            container, eventData.position, eventData.pressEventCamera, out pointerWorld);
    }
}
