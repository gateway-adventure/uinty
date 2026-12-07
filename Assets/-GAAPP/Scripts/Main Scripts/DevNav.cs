using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class DevNav: MonoBehaviour
{



  public TMP_InputField devcode;
  
  //public bool DevMode;
 
    [Header("De-bug")]
    public bool PageControllerDebuger;


    public GameObject ActivePages;
    public GameObject MenuIcons;
    public GameObject ActivePage;// any child that is active that screen is curently being displayed
    public GameObject OverlayPage;// main menu and popup with be displayed here
    public List<GameObject> shotcuts;



  public void DestroyGameObject(GameObject G)
  {
   Destroy(G);
  }


public void DeleteChildern(GameObject parent)
    {

    foreach (Transform child in parent.transform)
    {
        Destroy(child.gameObject);
    }
    }

  public void devToggle()
  {


    // if ("d3vc0d3"== devcode.text.ToString())
    // {
    //   if (DevMode == true)
    //   {
    //     DevMode = false;
    //   }
    //   else
    //   {
    //     DevMode = true;
    //   }
    // }
  }


  public void debug(string s)
  {
    Debug.Log(s);
  }

    /* LDB_AdventureTaskLoaderandPageChanger()  read offline adventure
    GAAPPQureyStarter()
     UpdateNewscanTag
     Taskcomplet()
    saveadventure()
    taskCompledted
    GetGroupTagsTaskDataToList() problems with pop
    LogedInDiverterChecker()


    changeLoginPage() fix when profile screen is ready 



    Category Buttons






    if(PlayerPrefs.GetString("LDB_GT_" + // // .GTDocName)!="")
            {
                PlayerPrefs.SetInt("Key:"+// // .GTDocName+"_int_to_keep", PlayerPrefs.GetInt("Key:" + // // .GTDocName + "_int_to_keep")+1);
            }







      UTT = UserTaskTime

    */
}
