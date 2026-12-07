using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


public class TaskComponentScript : MonoBehaviour
{
    private const string MissingComponentRefError =
        "TaskComponentScript on '{0}' has no componentRef assigned that implements InTaskComponent!";

    public List<GameObject> editList;
    public TaskComponentManager taskComponentManager;
    public Local LocalDataBase;
    public GameObject ComponentG;
    public bool reorder;


    // public Drag drag;
    public GameObject dragBox;


    // private MonoBehaviour componentRef; // Assign in Inspector
    [SerializeField] public MonoBehaviour componentRef; // Assign in Inspector

    private InTaskComponent cachedTaskComponent;

    /// <summary>
    /// The task behaviour behind <see cref="componentRef"/>. Resolved lazily on first access so it is
    /// available even when this object is instantiated while inactive, in which case Awake is deferred
    /// by Unity until the object becomes active.
    /// </summary>
    public InTaskComponent _inTaskComponent
    {
        get
        {
            if (cachedTaskComponent == null)
            {
                cachedTaskComponent = componentRef as InTaskComponent;
            }

            return cachedTaskComponent;
        }
    }


    private void Awake()
    {
        if (_inTaskComponent == null)
        {
            Debug.LogError(string.Format(MissingComponentRefError, name), this);
        }
    }


    /// <summary>Turns edit mode on for the underlying task component.</summary>
    public void EditOn()
    {
        if (!TryGetTaskComponent(out InTaskComponent taskComponent))
        {
            return;
        }

        taskComponent.EditOn();
    }

    /// <summary>Turns edit mode off for the underlying task component.</summary>
    public void EditOff()
    {
        if (!TryGetTaskComponent(out InTaskComponent taskComponent))
        {
            return;
        }

        taskComponent.EditOff();
    }

    /// <summary>Deletes the underlying task component and drops it from the manager's list.</summary>
    public void Delete()
    {
        if (TryGetTaskComponent(out InTaskComponent taskComponent))
        {
            taskComponent.Delete();
        }

        taskComponentManager.complist.Remove(ComponentG);
        Destroy(ComponentG);
    }

    /// <summary>Detaches the underlying component from the task and destroys its UI, keeping its data.</summary>
    public void Remove()
    {
        if (TryGetTaskComponent(out InTaskComponent taskComponent))
        {
            taskComponent.Remove();
        }

        taskComponentManager.complist.Remove(ComponentG);
        Destroy(ComponentG);
    }

    /// <summary>Resolves the underlying task component, logging a descriptive error when it is missing.</summary>
    private bool TryGetTaskComponent(out InTaskComponent taskComponent)
    {
        taskComponent = _inTaskComponent;

        if (taskComponent == null)
        {
            Debug.LogError(string.Format(MissingComponentRefError, name), this);
            return false;
        }

        return true;
    }


    /// <summary>Shows the drag handle so this component can be reordered.</summary>
    public void ReorderOn()
    {
        reorder = true;
        dragBox.SetActive(true);
    }

    /// <summary>Hides the drag handle and stops reordering this component.</summary>
    public void ReorderOff()
    {
        dragBox.SetActive(false);
        reorder = false;
    }
}
