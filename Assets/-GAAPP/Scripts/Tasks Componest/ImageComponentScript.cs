
using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.UI;

public class ImageComponentScript : MonoBehaviour, InTaskComponent
{

    public Local localDataBase;
    public TaskComponentScript taskComponentScript;
     public Image image;
    public GameObject editBar;
    public TMP_InputField ID_TMP;
    public string ID;
    public GameObject ImageIDG;
    public TMP_Text ImageID;
    public GameObject Cover;
    public GameObject bar;
    public GameObject photofind;
    public GameObject regular;
     public GameObject completeImage;

      public String type;
                
  


  public void Regular()
    {
      type="Image";
    localDataBase.TC_Image_Push_type(this);
    Cover.GetComponent<Button>().enabled = false;
     regular.GetComponent<Button>().interactable = false;
      photofind.GetComponent<Button>().interactable = true;
    }

  public void Photofind()
    {
       type="PhotoFind";
      localDataBase.TC_Image_Push_type(this);
     Cover.GetComponent<Button>().enabled = true;
      regular.GetComponent<Button>().interactable = true;
      photofind.GetComponent<Button>().interactable = false;
      
    }


public void AddToCompleteList()
  {
        var targetTask = localDataBase.Task_Pull(localDataBase.activeTaskID);

if(targetTask.ToComplete == null)
        {
             targetTask.ToComplete = new List<string>();
        }

           targetTask.ToComplete.Add("PhotoFind"+","+ID);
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

           targetTask.ToComplete.Remove("PhotoFind"+","+ID);
           print(" RemoveToCompleteList()");
           localDataBase.Tasks_Push();
  }

  public void typechange()
    {
     switch (type)
        {
               case "Image":
               Regular();
                break;
           
            case "PhotoFind":
            Photofind();
                break;
          
            default:
                Regular();
                break;
        }
    }


    public void EditOn()
    {
        print("EditOn()  URLComponentScript ");
        Cover.SetActive(false);
        editBar.SetActive(true);
      ImageIDG.SetActive(true);
      bar.SetActive(true);
    }
    public void EditOff()
    {
        print("EditOff()  URLComponentScript ");
        Cover.SetActive(true);
        editBar.SetActive(false);
       ImageIDG.SetActive(false);
        bar.SetActive(false);


    }
    public void UpdateURL()
    {
      // localDataBase.TC_Image_Push_ImageID(this);
    }
    public void OpenURL()
    {

      //pageManager.OpenURL(URLG.GetComponent<TMP_InputField>().text);

    }

    public void Delete()
    {
    if (type=="PhotoFind")
    {
      RemoveToCompleteList();
    }
        localDataBase.TC_Image_Delete(ID);
        localDataBase.TC_Image_Delete_in_Task(ID);
     
    }
  public void Remove()
    {
    if (type=="PhotoFind")
    {
      RemoveToCompleteList();
    }
       // localDataBase.TC_Image_Delete(ID);
       localDataBase.TC_Image_Delete_in_Task(ID);
     
    }



public void Complete()
  {
      localDataBase.User_completed_Push("PhotoFind",ID);
    localDataBase.ToCompleteTaskChecker(localDataBase.Task_Pull(localDataBase.activeTaskID));
  }
public void UnComplete()
  {
       localDataBase.Users_Delete_ToCompleted("PhotoFind"+","+ID);
  }

    

    string InTaskComponent.GetID()
    {
         return ID;
    }

}
