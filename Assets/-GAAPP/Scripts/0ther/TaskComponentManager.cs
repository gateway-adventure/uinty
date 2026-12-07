using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TaskComponentManager : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    public bool deleting;
  // public bool Editing;
    public GameObject component;
    public HamburgerMenu hamburgerMenu;
    public List<GameObject> complist; // Assign this in Inspector or dynamically
  public   TaskComponentScript taskComponentScript;
   public ThemeController themeController;
    public Local local;
   public PageManager pageManager;
   public Supabase supabase;
  public GameObject headercover;
    public GameObject taskIDG;
    public TMP_InputField taskID;
    public VerticalLayoutGroup verticalLayoutGroup;

    [Tooltip("Task page header; holding a dragged component over it moves the component to the parent task (taskPath).")]
    public RectTransform taskHeader;






    //internal object mainCamera;
    public bool reorder;






    public void ReorderOn()
    {
       reorder=true;
        foreach (GameObject G in complist)
        {
              G.GetComponent<DraggableLayoutGroup>().enabled = true;
            taskComponentScript = G.GetComponent<TaskComponentScript>();
            taskComponentScript.ReorderOn();
            
        }
      

    }
    public void ReorderOff()
    {
        reorder = false;
        foreach (GameObject G in complist)
        {
            taskComponentScript = G.GetComponent<TaskComponentScript>();
            taskComponentScript.ReorderOff();
              G.GetComponent<DraggableLayoutGroup>().enabled = false;
        }
        local.TasksComponentReorderUpdate(this);
        

    }






















    public void EditOn()
    {

            // verticalLayoutGroup.padding.top = 10;
        taskIDG.SetActive(true);
headercover.SetActive(false);
     //   Editing = true;
        foreach (GameObject G in complist)
        {
            taskComponentScript = G.GetComponent<TaskComponentScript>();
            taskComponentScript.EditOn();
        }


    }
    public void EditOFF()
    {
     //   Editing=false;

      //  verticalLayoutGroup.padding.top = 0;
        taskIDG.SetActive(false);
        headercover.SetActive(true);
        foreach (GameObject G in complist)
        {
            taskComponentScript = G.GetComponent<TaskComponentScript>();
            taskComponentScript.EditOff();
        }


    }
























    public void refreshCompList()
    {


        foreach (Transform child in component.transform)
        {
            complist.Add(child.gameObject);
        }
    }

 public void hamburgerMenuPadding()
    {

        hamburgerMenu.onHtoggleOn.AddListener(paddingOn);
        hamburgerMenu.onHtoggleOff.AddListener(paddingOff);

    }

    public void paddingOn()
    {
        component.GetComponent<VerticalLayoutGroup>().padding.bottom = 100;
    }

    
    public void paddingOff()
    {
        component.GetComponent<VerticalLayoutGroup>().padding.bottom = 0;
    }





 public void Task_Snapshot_Upload() => _=Task_Snapshot_Upload_Async();
 public void Task_And_Components_Upload() => _= Task_And_Components_Upload_Async();
 public void Task_And_Components_Recursive_Upload() => _= Task_And_Components_Recursive_Upload_Async();
 public void Adventure_Snapshot_Upload() => _=Adventure_Snapshot_Upload_Async();
 public void Adventure_Upload() => _=Adventure_Upload_Async();



    /// <summary>Uploads only the open task row and marks its adventure as updated.</summary>
    public async Task Task_Snapshot_Upload_Async()
    {
        pageManager.loading_Spinner.SetActive(true);
        try { await supabase.Task_Snapshot_Upload_And_Mark_Adventure_Async(new List<string> { taskID.text.Trim() }); }
        finally { pageManager.loading_Spinner.SetActive(false); }
    }

    /// <summary>Uploads the open task, all nested child tasks and their components, and marks the adventure as updated.</summary>
    public async Task Task_And_Components_Recursive_Upload_Async()
    {
        pageManager.loading_Spinner.SetActive(true);
        try
        {
            string rootTaskID = taskID.text.Trim();
            List<string> ids = supabase.GetAllTasks(rootTaskID);
            ids.Add(rootTaskID);
            await supabase.Task_Upload_And_Mark_Adventure_Async(ids);
        }
        finally { pageManager.loading_Spinner.SetActive(false); }
    }

    /// <summary>Uploads the open task with its components and marks the adventure as updated.</summary>
    public async Task Task_And_Components_Upload_Async()
    {
        pageManager.loading_Spinner.SetActive(true);
        try { await supabase.Task_Upload_And_Mark_Adventure_Async(new List<string> { taskID.text.Trim() }); }
        finally { pageManager.loading_Spinner.SetActive(false); }
    }

 

  public async Task Adventure_Upload_Async()
    {
           pageManager.loading_Spinner.SetActive(true);
        await supabase.Adventure_Upload_Async( local.activeAdventureID );
         pageManager.loading_Spinner.SetActive(false);
    }
      public async Task Adventure_Snapshot_Upload_Async()
    {
           pageManager.loading_Spinner.SetActive(true);
         await supabase.Adventure_Snapshot_Upload_Async( local.activeAdventureID);
           pageManager.loading_Spinner.SetActive(false);
            
    }

    
}
