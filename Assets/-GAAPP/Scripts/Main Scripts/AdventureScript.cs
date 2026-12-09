using System;
using UnityEngine;
using TMPro;
using System.Threading.Tasks;
using System.Collections.Generic;

using UnityEngine.UI;
using System.Net.NetworkInformation;

public class AdventureScript : MonoBehaviour
{
  public Local local;
    public Supabase supabase;
  public NativeGalleryManager nativeGalleryManager;
  public PageManager pageManager;
 public TaskComponentManager taskComponentManager;
public GameObjectPngExporter gameObjectPngExporter;

  public UserManager userManager;
  public String ID;
  public String Name;
  public String access;
  public String ImageID;
  public Image Image;


  public GameObject Footer;
  public String InfoTaskID;
  public Image Code;
  public GameObject spiner;
  public ThemeController themeController;

  public bool Completed;
  public String Time;
  public int AdventureTime;
  public GameObject CompletedG;
  public List<string> Editors; 
  public List<string> ToComplete; 
  public TMP_Text NameTMP;
  public TMP_InputField IDTMP;
  //public TMP_InputField Header;
  public long lastUpdateded;
  public bool DownLoaded;
   public GameObject downloadimage;
    public GameObject  Shadow;

   public GameObject info;
   public GameObject QR;
   public GameObject Delete;
   public  string QURL=null;
   public GameObject trash;
   public GameObject Completedholder;

  public void populatAdventureInfo()
  {

    NameTMP.text = Name;
    IDTMP.text = ID;
    

  }
public void Complete()
  {
    SetCompleted(true);
  }

  /// <summary>Shows or hides the completed mark of this adventure card.</summary>
  /// <param name="isCompleted">True when the active user has completed this adventure.</param>
  public void SetCompleted(bool isCompleted)
  {
    if (CompletedG != null)
      CompletedG.SetActive(isCompleted);
    Completed = isCompleted;
  }


public void OpenAdventure()
  {
    if (userManager.DevMode)
    {
       gameObjectPngExporter.target=this.gameObject;
    }
   

  //  if (QURL == null || QURL == "")
   //{
      OpenAdventure0();
    // }
    // else
    // {
    //    pageManager.OpenURL(QURL);
       
    // }
  
  }
public async Task OpenAdventure0()
  {
   

   
    if (DownLoaded==false)
    {
       spiner.SetActive(true);
     //await supabase.Adventure_Pull_Full0(ID);
   print(ID);
     await supabase.TasksAndComponents_Download_Async(new List<string> { local.Adventure_RootTaskID(ID) });
        spiner.SetActive(false);
        DownLoaded=true;
         var adventure= local.Adventure_Pull(ID);
      adventure.DownLoaded=true;
        local.Adventures_Push();
      downloadimage.SetActive(true);



    }
    else
    {
   
    
      //local.
     
      OpenDownloadAdventure();
      
    }


 

    
  }
public void Adventure_info()
  {
    local.Adventure_info(ID,InfoTaskID);
  }


   public async void OpenDownloadAdventure()
  {
  

    local.currentAdventureScript = this;
    local.Adventure_Open(ID);

   
  }
 
 
  public void togelwaverPopUp()
  {
    PlayerPrefs.SetInt("waverPopUp",1);

  }

  public void Push_Name()
    {
       // NameTMP.text = pageManager.taskHeader.text;
       // Name = pageManager.taskHeader.text;
       
       
        local.Adventure_Push_Name_Simple(ID,Name);
    }



  public void removeAdventure()
  {
    local.NullifyTasksAndRemoveFromSecondary(ID);
    downloadimage.SetActive(false);
    lastUpdateded = 0;
   }

  public void setScript()
 
  {
    local.currentAdventureScript=this;
  }

}
