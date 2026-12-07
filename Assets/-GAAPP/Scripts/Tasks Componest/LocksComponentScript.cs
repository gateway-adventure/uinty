using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Which task condition list a <see cref="LocksComponentScript"/> edits.</summary>
public enum ConditionListKind
{
    /// <summary>Task is locked until the conditions are met.</summary>
    Lock,
    /// <summary>Task is hidden until the conditions are met.</summary>
    Hidden
}

/// <summary>
/// Editor component for a task condition list (Locks or Hidden), with AND/OR support.
/// The same script drives both the Lock and the Hidden component; set <see cref="listKind"/> on the template.
/// </summary>
public class LocksComponentScript : MonoBehaviour, InTaskComponent
{
    private const string EntryPlaceholder = "-Task-ID-";
    private const string OrToken = "OR";
    private const string AndToken = "AND";

    public Local localDataBase;
    TaskComponentScript taskComponentScript;
    public GameObject somthing;

    [Tooltip("Which condition list of the task this component edits.")]
    public ConditionListKind listKind = ConditionListKind.Lock;

    public GameObject TasksContaner;
    public GameObject LocksContaner;
    public GameObject editBar;

    public TMP_InputField Lock;
    public TMP_Text IDt;

    [Tooltip("Button that opens the entry list; entries are loaded when it is clicked.")]
    public Button openButton;

    public string ID;

    /// <summary>Entries currently shown in this component, in display order.</summary>
    private List<string> activeEntries = new List<string>();

    void Awake()
    {
        if (openButton != null)
            openButton.onClick.AddListener(PullEntries);

        ReorderableList reorderableList = LocksContaner != null ? LocksContaner.GetComponent<ReorderableList>() : null;
        if (reorderableList != null)
            reorderableList.onReordered.AddListener(SaveEntryOrder);
    }

    /// <summary>Rebuilds the entry list from the current field order and saves it (after a drag-reorder).</summary>
    public void SaveEntryOrder()
    {
        activeEntries.Clear();
        foreach (Transform child in LocksContaner.transform)
        {
            TMP_InputField entryField = child.GetComponent<TMP_InputField>();
            if (entryField != null)
                activeEntries.Add(entryField.text.Trim());
        }
        SaveEntries();
    }

    void Start()
    {
        if (listKind == ConditionListKind.Lock)
            localDataBase.locksComponentScript = this;
    }

    public void EditOn()
    {
        somthing.SetActive(true);
        editBar.SetActive(true);
    }
    public void EditOff()
    {
        somthing.SetActive(false);
        editBar.SetActive(false);
    }

    /// <summary>Loads the active task's condition list and rebuilds the entry fields.</summary>
    public void PullEntries()
    {
        ClearEntryFields();
        var entries = localDataBase.Task_Pull_ConditionList(localDataBase.activeTaskID, listKind);
        activeEntries = entries != null ? new List<string>(entries) : new List<string>();

        foreach (string entry in activeEntries)
            SpawnEntryField(entry);
    }

    /// <summary>Saves the edited text of an entry field (called from the field's On End Edit).</summary>
    /// <param name="entryField">The edited entry field.</param>
    public void PushEntry(TMP_InputField entryField)
    {
        int index = entryField.transform.GetSiblingIndex();
        if (index < 0 || index >= activeEntries.Count) return;

        activeEntries[index] = entryField.text.Trim();
        SaveEntries();
    }

    /// <summary>Legacy hook: appends an entry straight to the task's Locks list.</summary>
    public void updateLocks_TasksJson(TMP_InputField TMP)
    {
        localDataBase.AppendLocks_TasksJson(TMP.text);
    }

    /// <summary>Removes an entry field and its entry (called from the entry's Remove button).</summary>
    /// <param name="G">The entry field GameObject.</param>
    public void DeleteTask(GameObject G)
    {
        int index = G.transform.GetSiblingIndex();
        if (index >= 0 && index < activeEntries.Count)
            activeEntries.RemoveAt(index);

        Destroy(G);
        SaveEntries();
    }

    /// <summary>Adds a new condition entry.</summary>
    public void AddLock(GameObject G)
    {
        AddEntry(EntryPlaceholder);
    }

    /// <summary>Adds an OR token.</summary>
    public void AddOr(GameObject G)
    {
        AddEntry(OrToken);
    }

    /// <summary>Adds an AND token.</summary>
    public void AddAnd(GameObject G)
    {
        AddEntry(AndToken);
    }

    public void Delete()
    {
        if (listKind == ConditionListKind.Hidden)
            localDataBase.TC_Hidden_Delete(ID);
        else
            localDataBase.TC_Lock_Delete(ID);
    }

    /// <summary>Detaches this component from the active task without clearing its conditions.</summary>
    public void Remove()
    {
        if (listKind == ConditionListKind.Hidden)
            localDataBase.TC_Hidden_Delete_in_Task(ID);
        else
            localDataBase.TC_Lock_Delete_in_Task(ID);
    }

    string InTaskComponent.GetID()
    {
        return ID;
    }

    private void AddEntry(string entry)
    {
        activeEntries.Add(entry);
        SaveEntries();
        SpawnEntryField(entry);
    }

    private void SaveEntries()
    {
        localDataBase.Task_Push_ConditionList(localDataBase.activeTaskID, listKind, activeEntries);
    }

    private void SpawnEntryField(string entry)
    {
        TMP_InputField field = Instantiate(Lock, LocksContaner.transform);
        field.gameObject.name = entry;
        field.SetTextWithoutNotify(entry);
    }

    private void ClearEntryFields()
    {
        Transform container = LocksContaner.transform;
        for (int i = container.childCount - 1; i >= 0; i--)
            DestroyImmediate(container.GetChild(i).gameObject);
    }
}
