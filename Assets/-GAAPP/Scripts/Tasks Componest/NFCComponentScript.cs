
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.UI;

public class NFCComponentScript : MonoBehaviour, InTaskComponent
{

    public Local localDataBase;
    public TaskComponentScript taskComponentScript;

    public NativeGalleryManager nativeGalleryManager;
    public UserManager userManager;

    public string ID;

    public TMP_Text ID_TMP;   
    public TMP_InputField NFC_TMP;
 public GameObject editBar;

  public void Regular()
    {
    //   type="Image";
    // localDataBase.TC_Image_Push_type(this);
    // Cover.GetComponent<Button>().enabled = false;
    //  regular.GetComponent<Button>().interactable = false;
    //   photofind.GetComponent<Button>().interactable = true;
    }

  public void Photofind()
    {
    //    type="PhotoFind";
    //   localDataBase.TC_Image_Push_type(this);
    //  Cover.GetComponent<Button>().enabled = true;
    //   regular.GetComponent<Button>().interactable = true;
    //   photofind.GetComponent<Button>().interactable = false;
      
    }


public void AddToCompleteList()
  {
        var targetTask = localDataBase.Task_Pull(localDataBase.activeTaskID);

if(targetTask.ToComplete == null)
        {
             targetTask.ToComplete = new List<string>();
        }

           targetTask.ToComplete.Add("NFC"+","+ID);
              print("AddToCompleteList()");

localDataBase.Tasks_Push();

  }
    
public void RemoveToCompleteList()
  {
        var targetTask = localDataBase.Task_Pull(localDataBase.activeTaskID);

if(targetTask.ToComplete == null)
        {
             targetTask.ToComplete = new List<string>();
        }

           targetTask.ToComplete.Remove("NFC"+","+ID);
           print(" RemoveToCompleteList()");
           localDataBase.Tasks_Push();
  }



    public void EditOn()
    {
        print("EditOn()  NFCComponentScript ");
    
      

    }
    public void EditOff()
    {
        print("EditOff()  NFCComponentScript ");
     //   Cover.SetActive(true);
        editBar.SetActive(false);
       

    }
    public void UpdateNFC()
    {
      // localDataBase.TC_Image_Push_ImageID(this);
    }
    public void OpenNFC()
    {

      //pageManager.OpenNFC(NFCG.GetComponent<TMP_InputField>().text);

    }

    public void Delete()
    {
  
      RemoveToCompleteList();
    
        localDataBase.TC_NFC_Delete(ID);
        localDataBase.TC_NFC_Delete_in_Task(ID);
     
    }

    /// <summary>Detaches this NFC component from the active task without deleting its data.</summary>
    public void Remove()
    {
        RemoveToCompleteList();
        localDataBase.TC_NFC_Delete_in_Task(ID);
    }


public void Complete()
  {
      localDataBase.User_completed_Push("NFC",ID);
  }
public void UnComplete()
  {
       localDataBase.Users_Delete_ToCompleted("NFC"+","+ID);
        localDataBase.ToCompleteTaskChecker(localDataBase.Task_Pull(localDataBase.activeTaskID));
  }

    

    string InTaskComponent.GetID()
    {
         return ID;
    }











  }











