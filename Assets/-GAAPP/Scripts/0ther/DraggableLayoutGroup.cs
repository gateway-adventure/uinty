using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class DraggableLayoutGroup : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    [Header("Cached References")]
   private RectTransform rectTransform;
    private LayoutElement layoutElement;
   private CanvasGroup canvasGroup;

    [Header("Managers")]
   

    [Header("Drag Settings")]
    [SerializeField] private Image dragHandle; // 👈 assign your "handle" image in Inspector

    private RectTransform canvasRect;
    private Transform parentLayout;
    private int originalIndex;
    private GameObject placeholder;
    private LayoutElement placeholderLayout;
    private bool draggingAllowed = false;

    public PageManager pageManager;

    [Header("Nest Into Task")]
    [Tooltip("Local database used to move a component's data into another task.")]
    [SerializeField] private Local localDataBase;
    [Tooltip("Manager of the task component list; nesting only works inside its container.")]
    [SerializeField] private TaskComponentManager taskComponentManager;

    /// <summary>Name prefix of task component rows that can receive a dropped component.</summary>
    private const string TaskRowPrefix = "Task,";
    /// <summary>Seconds the pointer must hold over a task row before a drop nests into it.</summary>
    private const float HoldToNestSeconds = 0.6f;
    /// <summary>Fraction of a task row's height (centered) that counts as "drop into".</summary>
    private const float NestZoneHeightFraction = 0.5f;
    /// <summary>Scale applied to a task row once it is armed to receive the drop.</summary>
    private const float NestHighlightScale = 1.05f;
    /// <summary>Minimum taskPath length needed for a parent task to exist (parent + current).</summary>
    private const int MinTaskPathCountForParent = 2;
    /// <summary>Offset from the end of taskPath to the parent task (the one Task_Back() returns to).</summary>
    private const int ParentTaskPathOffset = 2;

    private RectTransform nestCandidate;
    private string nestTargetTaskID;
    private float nestHoldTimer;
    private bool nestArmed;
    private bool nestingEnabledForDrag;


    void Awake()
    {

            rectTransform = this.GetComponent<RectTransform>();
            layoutElement = this.GetComponent<LayoutElement>();
            canvasGroup = this.GetComponent<CanvasGroup>();

        // Fallbacks for rows spawned at runtime without these references assigned.
        if (localDataBase == null) localDataBase = FindFirstObjectByType<Local>();
        if (taskComponentManager == null) taskComponentManager = FindFirstObjectByType<TaskComponentManager>();
        
        // if (rectTransform == null) rectTransform = GetComponent<RectTransform>();

        // if (layoutElement == null)
        // {
        //     layoutElement = GetComponent<LayoutElement>();
        //     if (layoutElement == null)
        //         layoutElement = gameObject.AddComponent<LayoutElement>();
        // }

        // if (canvasGroup == null)
        // {
        //     canvasGroup = GetComponent<CanvasGroup>();
        //     if (canvasGroup == null)
        //         canvasGroup = gameObject.AddComponent<CanvasGroup>();
        // }

        if (pageManager.parentCanvas == null)
            pageManager.parentCanvas = GetComponentInParent<Canvas>();

        if (pageManager.parentCanvas == null)
            Debug.LogError("TaskDraggable: No Canvas found in parent hierarchy!");
        else
            canvasRect = pageManager.parentCanvas.transform as RectTransform;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // ✅ Only allow drag if pointer started on the drag handle
        if (dragHandle != null && eventData.pointerEnter != dragHandle.gameObject)
        {
            draggingAllowed = false;
            return;
        }
        draggingAllowed = true;

        parentLayout = transform.parent;
        originalIndex = transform.GetSiblingIndex();

        placeholder = new GameObject("Placeholder");
        placeholderLayout = placeholder.AddComponent<LayoutElement>();
        placeholderLayout.preferredWidth = layoutElement.preferredWidth;
        placeholderLayout.preferredHeight = layoutElement.preferredHeight;
        placeholderLayout.flexibleWidth = 0;
        placeholderLayout.flexibleHeight = 0;

        placeholder.transform.SetParent(parentLayout);
        placeholder.transform.SetSiblingIndex(originalIndex);

        transform.SetParent(parentLayout.parent, false);
        canvasGroup.blocksRaycasts = false;

        // Nesting only applies inside the task component list, not other reorderable lists.
        nestingEnabledForDrag = localDataBase != null
            && taskComponentManager != null
            && taskComponentManager.component != null
            && parentLayout == taskComponentManager.component.transform;
        ClearNestCandidate();
    }

    void Update()
    {
        if (!draggingAllowed || nestCandidate == null || nestArmed) return;

        // Runs here because OnDrag stops firing while the pointer is held still.
        nestHoldTimer += Time.unscaledDeltaTime;
        if (nestHoldTimer >= HoldToNestSeconds)
        {
            nestArmed = true;
            nestCandidate.localScale = Vector3.one * NestHighlightScale;
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!draggingAllowed || canvasRect == null) return;

        Vector2 localPos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            eventData.position,
            pageManager.parentCanvas.worldCamera,
            out localPos
        );

        rectTransform.position = pageManager.parentCanvas.transform.TransformPoint(localPos);

        if (nestingEnabledForDrag)
        {
            UpdateNestCandidate(eventData.position);
            if (nestCandidate != null) return; // pause reordering while hovering a task's middle band
        }

        int newIndex = parentLayout.childCount;
        for (int i = 0; i < parentLayout.childCount; i++)
        {
            if (rectTransform.position.y > parentLayout.GetChild(i).position.y)
            {
                newIndex = i;
                if (placeholder.transform.GetSiblingIndex() < newIndex)
                    newIndex--;
                break;
            }
        }
        placeholder.transform.SetSiblingIndex(newIndex);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!draggingAllowed) return;

        if (nestArmed && TryNestIntoCandidate()) return;
        ClearNestCandidate();

        transform.SetParent(parentLayout, false);
        transform.SetSiblingIndex(placeholder.transform.GetSiblingIndex());

        canvasGroup.blocksRaycasts = true;

        Destroy(placeholder);
        placeholder = null;
        placeholderLayout = null;

        draggingAllowed = false;
    }

    /// <summary>
    /// Finds the drop target under the pointer: the task header (moves to the parent task in
    /// taskPath) or the middle band of a sibling task row (moves into that task).
    /// </summary>
    private void UpdateNestCandidate(Vector2 screenPosition)
    {
        Camera eventCamera = pageManager.parentCanvas.worldCamera;
        RectTransform hoveredTarget = null;
        string hoveredTaskID = null;

        string parentTaskID = GetParentTaskID();
        RectTransform taskHeader = taskComponentManager.taskHeader;
        if (parentTaskID != null && taskHeader != null &&
            RectTransformUtility.RectangleContainsScreenPoint(taskHeader, screenPosition, eventCamera))
        {
            hoveredTarget = taskHeader;
            hoveredTaskID = parentTaskID;
        }
        else
        {
            foreach (Transform sibling in parentLayout)
            {
                if (sibling == placeholder.transform || !sibling.name.StartsWith(TaskRowPrefix)) continue;

                RectTransform siblingRect = sibling as RectTransform;
                if (siblingRect == null) continue;
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(siblingRect, screenPosition, eventCamera, out Vector2 localPoint)) continue;
                if (!siblingRect.rect.Contains(localPoint)) continue;

                float halfNestZone = siblingRect.rect.height * NestZoneHeightFraction * 0.5f;
                if (Mathf.Abs(localPoint.y - siblingRect.rect.center.y) <= halfNestZone)
                {
                    hoveredTarget = siblingRect;
                    hoveredTaskID = sibling.name.Substring(TaskRowPrefix.Length);
                }
                break;
            }
        }

        if (hoveredTarget != nestCandidate)
        {
            ClearNestCandidate();
            nestCandidate = hoveredTarget;
            nestTargetTaskID = hoveredTaskID;
        }
    }

    /// <summary>
    /// Returns the task Task_Back() would return to (second to last in taskPath),
    /// or null when the current task is the first one in the path.
    /// </summary>
    private string GetParentTaskID()
    {
        var taskPath = localDataBase.taskPath;
        if (taskPath == null || taskPath.Count < MinTaskPathCountForParent) return null;
        return taskPath[taskPath.Count - ParentTaskPathOffset];
    }

    /// <summary>Resets the hover target, its highlight, and the hold timer.</summary>
    private void ClearNestCandidate()
    {
        if (nestCandidate != null) nestCandidate.localScale = Vector3.one;
        nestCandidate = null;
        nestTargetTaskID = null;
        nestHoldTimer = 0f;
        nestArmed = false;
    }

    /// <summary>Moves this component's data into the armed target task and removes its row.</summary>
    private bool TryNestIntoCandidate()
    {
        string targetTaskID = nestTargetTaskID;
        ClearNestCandidate();

        if (string.IsNullOrEmpty(targetTaskID)) return false;
        if (!localDataBase.TaskComponent_MoveToTask(gameObject.name, targetTaskID)) return false;

        taskComponentManager.complist.Remove(gameObject); // so ReorderOff doesn't touch a destroyed row
        Destroy(placeholder);
        placeholder = null;
        placeholderLayout = null;
        draggingAllowed = false;
        Destroy(gameObject);
        return true;
    }
}
