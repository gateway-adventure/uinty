using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// Put this on a layout container (e.g. a ScrollView Content). While reorder mode is on,
/// every child row can be dragged up/down to change its sibling order.
/// Hook ReorderOn / ReorderOff to the editor's reorder toggle buttons.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class ReorderableList : MonoBehaviour
{
    [Tooltip("Invoked after a row was dropped at a new position.")]
    public UnityEvent onReordered = new UnityEvent();

    [Tooltip("Optional: button that turns reorder mode on (e.g. Reorder Toggle/On).")]
    [SerializeField] private Button reorderOnButton;
    [Tooltip("Optional: button that turns reorder mode off (e.g. Reorder Toggle/Off).")]
    [SerializeField] private Button reorderOffButton;

    /// <summary>True while rows can be dragged.</summary>
    public bool IsReordering { get; private set; }

    private void Awake()
    {
        if (reorderOnButton != null) reorderOnButton.onClick.AddListener(ReorderOn);
        if (reorderOffButton != null) reorderOffButton.onClick.AddListener(ReorderOff);
    }

    private void OnDestroy()
    {
        if (reorderOnButton != null) reorderOnButton.onClick.RemoveListener(ReorderOn);
        if (reorderOffButton != null) reorderOffButton.onClick.RemoveListener(ReorderOff);
    }

    /// <summary>Enables drag-to-reorder for all rows in this container.</summary>
    public void ReorderOn()
    {
        SetReordering(true);
    }

    /// <summary>Disables drag-to-reorder and restores normal row interaction.</summary>
    public void ReorderOff()
    {
        SetReordering(false);
    }

    /// <summary>Turns reorder mode on or off.</summary>
    /// <param name="reordering">True to allow dragging rows.</param>
    public void SetReordering(bool reordering)
    {
        IsReordering = reordering;
        RefreshItems();
    }

    /// <summary>Called by a row after it was dropped at a different index.</summary>
    public void NotifyReordered()
    {
        onReordered.Invoke();
    }

    // Rows spawned while reorder mode is on (e.g. Add button, list reload) become draggable too.
    private void OnTransformChildrenChanged()
    {
        if (IsReordering) RefreshItems();
    }

    private void RefreshItems()
    {
        foreach (Transform child in transform)
        {
            if (ReorderableListItem.IsPlaceholder(child)) continue;

            ReorderableListItem item = child.GetComponent<ReorderableListItem>();
            if (item == null)
            {
                if (!IsReordering) continue;
                item = child.gameObject.AddComponent<ReorderableListItem>();
            }

            item.Initialize(this);
            item.SetReorderEnabled(IsReordering);
        }
    }
}
