using System;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Threading.Tasks;
using System.Collections.Generic;

public class TaskScript : MonoBehaviour, InTaskComponent
{
    #region ref
     public TaskComponentManager taskComponentManager;
    public Local localDataBase;
      public PageManager pageManager;
    
      public DraggableLayoutGroup draggableLayoutGroup;
      public Supabase supabase;


       public string ID;
       public String Name;
       public String Time;
       public Image tbackground;
       public Image cbackground;
       public bool Completed;
       public GameObject CompletedG;
       public GameObject editBar;
      
      public GameObject button;
    
      public GameObject Task;
        public GameObject LockImage;
      public TMP_InputField NameTMP;
      public TMP_InputField IDTMP;
      public TMP_InputField Header;



          public bool reorder;


   // public Drag drag;
    public GameObject dragBox;

    public List<string> Locks;
    #endregion
    #region main


    
      string InTaskComponent.GetID()
    {
         return ID;
    }

    public void Relock()
    {
        if (LockImage.activeSelf)
        {
            button.GetComponent<Button>().interactable = false;
        }

    }
    public void Editlock()
    {
        if (LockImage.activeSelf)
        {
             
        button.GetComponent<Button>().interactable=true;
        }
      
     }
   
    public void Lock()
    {
        LockImage.SetActive(true);
      // NameTMP.gameObject.SetActive(false);
        button.GetComponent<Button>().interactable = false;
    }
    public void  Unlock()
    {
        LockImage.SetActive(false);
      //   NameTMP.gameObject.SetActive(true);
        button.GetComponent<Button>().interactable=true;
    }
  


    public void Hide()
    {
        Task.SetActive(false);

    }
    public void  Unhide()
    {
       Task.SetActive(true);
       
    }
   
    public void EditOn()
    {
        button.SetActive(false);
        editBar.SetActive(true); 
      
       
    }
     public void EditOff()
    {
        button.SetActive(true);
         editBar.SetActive(false);
       
    }
   
    public void delete()
    {
         localDataBase.Task_Delete(ID);
        localDataBase.Task_Delete_in_Task(ID);
      // tasksManager.taskList.Remove(Task);
        Destroy(Task);
      
      //  localDataBase.Task_Delete(ID);
      //  localDataBase.Adventure_Delete_Task(localDataBase.activeAdventureID, ID);
       
    }
  
    public void ReorderOn()
    {
        reorder = true;
        dragBox.active = true;
    }
    public void ReorderOff()
    {
      dragBox.active = false;
    reorder = false;
    }
  
    public void OpenTask()
    {
     
         // cbackground.sprite =  tbackground.sprite; 
        
         localDataBase.activeTaskID = ID;
         Header.text = Name;
         taskComponentManager.taskID.text = ID;
       
        pageManager.ChangeTaskPage();
         localDataBase.taskScript = this;
       localDataBase.TaskComponents_Pull_ID_Type(ID);
            localDataBase.taskPath.Add(ID);
    

    }

     public void SetTaskScript()
    {
      localDataBase.taskScript = this;

    }

    public void populatTaskInfo()
    {
        // print("teset");
        NameTMP.text = Name;
        IDTMP.text = ID;
    }
    public void Push_Name()
    {
        Name = NameTMP.text;
       // ID = name;
        //   localDataBase.UpdateTaskToTasksFile(this);

     
        localDataBase.Task_Push_Name(ID, Name);
        
    }

    public void Delete()
    {

        localDataBase.Task_Delete(ID);

       // throw new NotImplementedException();
    }

    /// <summary>Detaches this sub-task from the active task without deleting the sub-task itself.</summary>
    public void Remove()
    {
        localDataBase.Task_Delete_in_Task(ID);
    }
 public void Complete()
    {
          Completed =  true;
       CompletedG.SetActive(true);
    }


 public void Task_Upload() => _=Task_Upload_Async();
 public void Task_And_Components_Upload() => _= Task_And_Components_Upload_Async();
 public void Task_And_Components_Recursive_Upload() => _= Task_And_Components_Recursive_Upload_Async();

    /// <summary>Uploads only this task row and marks its adventure as updated.</summary>
    public async Task Task_Upload_Async()
    {
        pageManager.loading_Spinner.SetActive(true);
        try { await supabase.Task_Snapshot_Upload_And_Mark_Adventure_Async(new List<string> { ID }); }
        finally { pageManager.loading_Spinner.SetActive(false); }
    }

    /// <summary>Uploads this task, all nested child tasks and their components, and marks the adventure as updated.</summary>
    public async Task Task_And_Components_Recursive_Upload_Async()
    {
        pageManager.loading_Spinner.SetActive(true);
        try
        {
            List<string> ids = supabase.GetAllTasks(ID);
            ids.Add(ID);
            await supabase.Task_Upload_And_Mark_Adventure_Async(ids);
        }
        finally { pageManager.loading_Spinner.SetActive(false); }
    }

    /// <summary>Uploads this task with its components and marks the adventure as updated.</summary>
    public async Task Task_And_Components_Upload_Async()
    {
        pageManager.loading_Spinner.SetActive(true);
        try { await supabase.Task_Upload_And_Mark_Adventure_Async(new List<string> { ID }); }
        finally { pageManager.loading_Spinner.SetActive(false); }
    }

 
     


    #endregion
}
