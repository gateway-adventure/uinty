
using UnityEngine;

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System.IO;
using TMPro;
using UnityEngine.UI;
using UnityEngine.Networking;
using System;
using UnityEngine.Events;
//using System.Security.Cryptography;
//using UnityEditor.Experimental.GraphView;
using NUnit.Framework.Constraints;
using UnityEngine.EventSystems;
using UnityEngine.Animations;
using System.Linq;
using static UnityEngine.Rendering.DebugUI;
using UnityEngine.Rendering;
using UnityEditor;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Net.NetworkInformation;


public class PageManager : MonoBehaviour
{
   #region refs
   // [Header("scripts")]

   public DevNav devNav;
   public HamburgerMenu hamburgerMenu;
   public Local local;
   /// <summary>Used to resolve button link IDs through the Supabase AppLinks table.</summary>
   public Supabase supabase;
   public CellSizerController cellSizerController;
   public UserManager userManager;
   public AdventureScript adventureScript;
 
   public TaskComponentManager taskComponentManager;
   public QRGenerator qrGenerator;
   public SlideshowManager slideshowManager;
   public GameObjectPngExporter gameObjectPngExporter;
   public NativeGalleryManager nativeGalleryManager;

   [Header("Menu list")]
   public List<GameObject> DevPageIconList;
   public List<GameObject> HomePageIconList;
   public List<GameObject> AdvnetureBoardPageIconList;
   public List<GameObject> AdvnetureBoardfilterIconList;
   public List<GameObject> InfoPageIconList;
   public List<GameObject> TaskMenuPageIconList;
   public List<GameObject> TaskMenuPageEditIconList;
   public List<GameObject> TaskPageIconList;
   public List<GameObject> TaskPageEditIconList;
   public List<GameObject> TaskConponentsIconList;
   public List<GameObject> SettingPageIconList;
   public List<GameObject> SignInPageIconList;
   public List<GameObject> ProfilePageIconList;
   public List<GameObject> SignUpPageIconList;
   public List<GameObject> VColorThemeIconList;
   public List<GameObject> HColorThemeIconList;
   public List<GameObject> LegalityPageIconList;

   [Header("Pages")]
   public static List<GameObject> gamescreenChild = new List<GameObject>();
   public string ActivePageString = "HomePage";
   public GameObject ActivePages;
   public GameObject activePage;


   public Image MainBackground;

   public Image TaskMenuBackground;
   public Image TaskBackground;

   // public GameObject activePage;
  


   [Header("other")]
   public GameObject goolgesigninbutton;

   [Header("HambergerMenu")]
   public GameObject HambergerMenu;
   public GameObject slideShowexit;
   public GameObject iconContainer;
   public List<GameObject> activeIconList;
   public List<GameObject> lastIconList;
   public List<GameObject> lastvertactiveIconList;
   public List<GameObject> lasthorzactiveIconList;
   public List<GameObject> vertactiveIconList;
   public List<GameObject> horzactiveIconList;
   private IconComp iconComp;
   private bool lastB1;
   private bool lastB2;
   private int lastI1;
   private bool B1;
   private bool B2;
   private int I1;









   [SerializeField] public Canvas parentCanvas;

   public List<GameObject> LegalityTextList;

 public TMP_InputField taskHeader;

 public TMP_InputField taskIDHeader;





 public BackgroundManager homebackround;




   #endregion
   #region ChangePages
   public void ChangePage(GameObject page)
   {

      ActivePageString = (page.name);
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, HomePageIconList, null, null); //if using hamberger menu
   }
   public void ChangeDevPage()
   {

      ActivePageString = ("Dev Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, DevPageIconList, null, null);
   }

   public void ChangeHomePage()
   {

      ActivePageString = ("Home Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, HomePageIconList, null, null);
   }

   public void SettingPage()
   {

      ActivePageString = ("Setting Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, SettingPageIconList, null, null);
   }

   public void ChangeInfoPage()
   {

      ActivePageString = ("Info Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, InfoPageIconList, null, null);
   }

   public void ChangeSignInPage()
   {

      SignInOrUpPopUp.SetActive(true);


   }



   public void ChangeSignUpPage()
   {

      ActivePageString = ("Sign Up Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, SignUpPageIconList, null, null);
   }



   public void ChangeProfilePage()
   {

      ActivePageString = ("Profile Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, ProfilePageIconList, null, null);
   }


   public void ChangeAdventureBoardPage()
   {

      ActivePageString = ("Adventure Board Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, AdvnetureBoardPageIconList, null, null);
   }




   public void ChangeTaskMenuPage()
   {
   
      ActivePageString = ("Task Menu Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();
      if (PlayerPrefs.HasKey("editing"))
      {
         refreshIconMenu(true, false, 0, TaskMenuPageEditIconList, null, null);
      }
      else
      {
         refreshIconMenu(true, false, 0, TaskMenuPageIconList, null, null);
      }

   }

   public void ChangeTaskPage()
   {
      taskComponentManager.hamburgerMenuPadding();
      ActivePageString = ("Task Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();
      RefreshTaskPageIconMenu();

   }

   /// <summary>Rebuilds the Task Page icon menu from the current edit state and editor permission.</summary>
   public void RefreshTaskPageIconMenu()
   {
      if (PlayerPrefs.HasKey("editing"))
      {
         refreshIconMenu(false, false, 3, null, TaskPageEditIconList, TaskConponentsIconList);
      }
      else
      {
         refreshIconMenu(true, false, 0, TaskPageIconList, null, null);
      }
   }

   public void ChangeLegalityPage(string s)
   {

      if (s != "")
      {
         if (s != null)
         {
            LegalityText(s);
         }

      }



      ActivePageString = ("Legality Page");
      updateActivePageToActivePageFab();
      TurnOffAllPagesButOne();

      refreshIconMenu(true, false, 0, LegalityPageIconList, null, null);
   }

   public void LegalityText(string s)
   {
      foreach (GameObject g in LegalityTextList)
      {
         g.SetActive(false);
      }

      LegalityTextList.Find(g => g.name == s).SetActive(true);
   }

   public ThemeController borderThemeC;
   private void TurnOffAllPagesButOne()
   {

      if (devNav.PageControllerDebuger)
      {
         Debug.Log("Opened: " + ActivePageString);
      }
      deactivatePages();
      activePage.SetActive(true);


   }
   private void deactivatePages()
   {
      //   if (devNav.PageControllerDebuger)
      //   {
      //       Debug.Log("deactivatePages()");
      //   }
      FindAllPagesUnderGamescreen();
      // if (devNav.PageControllerDebuger){Debug.Log(gamescreenChild.Count);}
      for (int i = 0; i < (ActivePages.transform.childCount); i++)
      {
         gamescreenChild[i].SetActive(false);
         //if (devNav.PageControllerDebuger){Debug.Log(gamescreenChild.Count);}
         // if (devNav.PageControllerDebuger){Debug.Log(gamescreenChild[i]);}
      }
   }
   private void FindAllPagesUnderGamescreen()
   {
      // screenInt = (ActivePage.transform.childCount);
      // if (devNav.PageControllerDebuger){Debug.Log(screenInt);}
      gamescreenChild.Clear();

      for (int i = 0; i < (ActivePages.transform.childCount); i++)
      {
         gamescreenChild.Add(ActivePages.transform.GetChild(i).gameObject);
         //if (devNav.PageControllerDebuger){Debug.Log(gamescreenChild[i]);}
      }
      //Transform[] gamescreenChild = ActivePage.GetComponentsInChildren<Transform>(true);
      // for(int i = 0; i < gamescreenChild.Length; i++)
      //{
      //   if (devNav.PageControllerDebuger){Debug.Log(gamescreenChild[i]);}
      //}
   }

   private void updateActivePageToActivePageFab()
   {


      activePage = ActivePages.transform.Find(ActivePageString).gameObject;
      if (activePage == null)
      {
         Debug.LogError("one or more as ocurred not found,spelled incorrectly,caps,spaces");
      }
      // if (SetActiveBackground(ActivePageString.Replace(" Page", "")))
      // {

      // }
   }
   #endregion
   #region OpenURL
#if UNITY_WEBGL && !UNITY_EDITOR
[DllImport("__Internal")]
private static extern void SafariOpenURL(string url);
#endif

   public void OpenURL(string url)
   {
#if UNITY_WEBGL && !UNITY_EDITOR
    SafariOpenURL(url);
#else
      Application.OpenURL(url);
#endif
   }





   public void Adventures_ShareURL()
   {
      OpenURL("https://gatewayadventure.app/?adventure/open/" + advIDInfo.text);
   }





   /// <summary>
   /// Button entry point: opens the URL stored in the Supabase AppLinks table under this link ID.
   /// Falls back to the legacy local URLs.json lookup when the ID is not in AppLinks.
   /// </summary>
   public void OpenURLFromJson(string linkId)
   {
      string linkUrl = supabase != null ? supabase.AppLink_Get_URL(linkId) : null;
      if (string.IsNullOrEmpty(linkUrl) && File.Exists(local.filePathURLs))
         linkUrl = local.URLs_Pull_URL(linkId);

      if (string.IsNullOrEmpty(linkUrl))
      {
         Debug.LogWarning($"⚠️ No app link found for ID: {linkId}");
         return;
      }
      OpenURL(linkUrl);
   }
   //     public void OpenURL(string s)
   //   {
   //     pageManager.OpenURL(s);

   //    }
   /// <summary>
   /// Button entry point for URL input fields (e.g. URL task components).
   /// Gateway Adventure links (https://gatewayadventure.app/?...) run in-app through the
   /// DeepLinkManager, like scanned QR codes; any other URL opens in a browser tab.
   /// </summary>
   public void OpenURLInputField(TMP_InputField f)
   {
      if (f == null) return;
      OpenURLOrDeepLink(f.text);
   }

   /// <summary>Routes Gateway Adventure links in-app; opens all other URLs in a browser tab.</summary>
   public void OpenURLOrDeepLink(string url)
   {
      DeepLinkManager deepLinkManager = local != null ? local.deepLinkManager : null;
      if (deepLinkManager != null && deepLinkManager.TryHandleScannedText(url)) return;
      OpenURL(url);
   }

   #endregion
   #region changeiconlist


   public void ChangeTaskMenuPageList()
   {

      refreshIconMenu(true, false, 0, TaskMenuPageIconList, null, null);
   }


   public void ChangeAdvnetureBoardfilterIconList()
   {

      refreshIconMenu(true, false, 0, AdvnetureBoardfilterIconList, null, null);
   }

   public void ChangeAdvnetureBoardPageIconList()
   {

      refreshIconMenu(true, false, 0, AdvnetureBoardPageIconList, null, null);
   }


   public void ChangeTaskMenuPageEditList()
   {

      refreshIconMenu(true, false, 0, TaskMenuPageEditIconList, null, null);
   }
   public void ChangeTaskPageEditList()
   {
      refreshIconMenu(false, true, 3, null, TaskPageEditIconList, TaskConponentsIconList);

   }
   public TMP_InputField taskComponentSearch;
   public void SearchTaskPageIcon()
   {
      vertactiveIconList = new List<GameObject>();
      // string targetStrings = taskComponentSearch.text;
      List<GameObject> results = TaskConponentsIconList
          .Where(
              s =>
                  s.name.IndexOf(
                      taskComponentSearch.text,
                      System.StringComparison.OrdinalIgnoreCase
                  ) >= 0
          )
          .ToList();

      // Print the results
      Debug.LogError(taskComponentSearch.text);
      foreach (GameObject result in results)
      {
         //  Debug.LogError(result);
         vertactiveIconList.Add(result);
      }

      refreshVertIconMenu();
   }


   public void ChangeProfileOrLoginPage()
   {

      if (userManager.ID == "0")
      {
         ChangeSignInPage();
      }
      else
      {
         ChangeProfilePage();
      }
   }
   public void changeTaskPageList()
   {

      refreshIconMenu(true, false, 0, TaskPageIconList, null, null);
   }
  
  
  
     public void ChangeColorThemeList()
   {
      refreshIconMenu(false, true, 3, null, HColorThemeIconList, VColorThemeIconList);

   }
  
  
  
  
  
  
   #endregion
   #region IconMenu


   public void refreshIconMenu(bool same, bool open, int active, List<GameObject> l1, List<GameObject> l2, List<GameObject> l3)
   {

      lastB1 = B1;
      lastB2 = B2;
      lastI1 = I1;

      B1 = same;
      B2 = open;
      I1 = active;

      lasthorzactiveIconList = horzactiveIconList;
      lastvertactiveIconList = vertactiveIconList;
      lastIconList = activeIconList;

      activeIconList = l1;
      horzactiveIconList = l2;
      vertactiveIconList = l3;


      deleteIconMenu(hamburgerMenu.containerH);
      deleteIconMenu(hamburgerMenu.containerV);


      if (!same)
      {

         instantiateIconMenu(hamburgerMenu.containerH, horzactiveIconList);
         instantiateIconMenu(hamburgerMenu.containerV, vertactiveIconList);
      }
      else
      {


         instantiateIconMenu(hamburgerMenu.containerH, activeIconList);
         instantiateIconMenu(hamburgerMenu.containerV, activeIconList);

      }



      if (active == 0)
      {


         if (hamburgerMenu.VStable & hamburgerMenu.HStable)
         {
            if (PlayerPrefs.HasKey("MenuHorz"))
            {
               hamburgerMenu.vView.SetActive(false);
               hamburgerMenu.VStable.SetActive(false);
            }
            else
            {
               hamburgerMenu.hView.SetActive(false);
               hamburgerMenu.HStable.SetActive(false);
            }


         }
         hamburgerMenu.HVactive = false;

      }
      else if (active == 1)
      {
         //open just horz


         if (hamburgerMenu.VStable.activeSelf)
         {
            // hamburgerMenu.vMenuAnimator.Play("Closing");
            hamburgerMenu.HStable.SetActive(true);

            hamburgerMenu.vView.SetActive(false);
            hamburgerMenu.VStable.SetActive(false);
            if (open)
            {

               if (!hamburgerMenu.hView.activeSelf)
               {
                  hamburgerMenu.hView.SetActive(true);
                  hamburgerMenu.hMenuAnimator.Play("Opening");
               }

            }




         }
         else
         {
            if (open)
            {


               if (!hamburgerMenu.hView.activeSelf)
               {
                  hamburgerMenu.hView.SetActive(true);
                  hamburgerMenu.hMenuAnimator.Play("Opening");
               }

            }
         }
         PlayerPrefs.SetInt("MenuHorz", 1);
         hamburgerMenu.MenuActive = true;
         hamburgerMenu.HVactive = false;
         lastIconList = activeIconList;

      }
      else if (active == 2)
      {
         //open just vert

         if (hamburgerMenu.HStable.activeSelf)
         {
            // hamburgerMenu.vMenuAnimator.Play("Closing");
            hamburgerMenu.VStable.SetActive(true);
            hamburgerMenu.hView.SetActive(false);
            hamburgerMenu.HStable.SetActive(false);

            if (open)
            {

               if (!hamburgerMenu.vView.activeSelf)
               {
                  hamburgerMenu.vView.SetActive(true);
                  hamburgerMenu.vMenuAnimator.Play("Opening");
               }

            }




         }
         else
         {
            if (open)
            {

               if (!hamburgerMenu.vView.activeSelf)
               {
                  hamburgerMenu.vView.SetActive(true);
                  hamburgerMenu.vMenuAnimator.Play("Opening");
               }

            }

         }
         PlayerPrefs.DeleteKey("MenuHorz");
         hamburgerMenu.MenuActive = true;
         hamburgerMenu.HVactive = false;

      }
      else if (active == 3)
      {

         //open both

         if (hamburgerMenu.MenuActive)
         {


            if (!hamburgerMenu.VStable.activeSelf)
            {
               hamburgerMenu.VStable.SetActive(true);
               hamburgerMenu.vView.SetActive(true);
               hamburgerMenu.vMenuAnimator.Play("Opening");

            }
            if (!hamburgerMenu.HStable.activeSelf)
            {
               hamburgerMenu.HStable.SetActive(true);
               hamburgerMenu.hView.SetActive(true);
               hamburgerMenu.hMenuAnimator.Play("Opening");
            }
         }
         hamburgerMenu.HVactive = true;


      }




   }

   public void refreshVertIconMenu()
   {
      deleteIconMenu(hamburgerMenu.containerV);


      instantiateIconMenu(hamburgerMenu.containerV, vertactiveIconList);
   }

   public void refreshhorzIconMenu()
   {
      deleteIconMenu(hamburgerMenu.containerV);

      instantiateIconMenu(hamburgerMenu.containerH, horzactiveIconList);

   }

   public void deleteIconMenu(GameObject container)
   {
      // Loop through all children in the container
      foreach (Transform child in container.transform)
      {
         Destroy(child.gameObject); // Destroy each child
      }
   }
   void instantiateIconMenu(GameObject container, List<GameObject> iconList)
   {
      // Loop through the icon names in the list
      //if (iconList.Count == 0)
      // return;
      foreach (GameObject iconGO in iconList)
      {
         if (userManager.DevMode)
         {
            GameObject o = Instantiate(iconGO, container.transform);



            if (o.GetComponent<IconComp>())
            {
               iconComp = o.GetComponent<IconComp>();
               if (iconComp.rotate)
               {
                  iconComp.Rotate();
               }
            }



         }
         else if (userManager.EditorMode)
         {

            if (iconGO.name.StartsWith(";"))
            {

            }
            else
            {
               GameObject o = Instantiate(iconGO, container.transform);



               if (o.GetComponent<IconComp>())
               {
                  iconComp = o.GetComponent<IconComp>();
                  if (iconComp.rotate)
                  {
                     iconComp.Rotate();
                  }
               }
            }


         }
         else
         {
            if (iconGO.name.StartsWith(";"))
            {

            }

            else if (iconGO.name.StartsWith("E;"))
            {

            }
            else
            {
               GameObject o = Instantiate(iconGO, container.transform);



               if (o.GetComponent<IconComp>())
               {
                  iconComp = o.GetComponent<IconComp>();
                  if (iconComp.rotate)
                  {
                     iconComp.Rotate();
                  }
               }
            }

         }


      }







   }


   #endregion
   #region background

   //   public GameObject backgrounds;
   // public GameObject activeBackground;
   // private bool SetActiveBackground(string backgroundName)
   // {
   //    activeBackground.SetActive(false);
   //    if (backgrounds == null)
   //    {
   //       Debug.LogError("Backgrounds parent object is not assigned.");
   //       return false;
   //    }

   //    Transform foundTransform = backgrounds.transform.Find(backgroundName);
   //    if (foundTransform == null)
   //    {
   //       Debug.LogError($"Background '{backgroundName}' not found. Check spelling, casing, and hierarchy.");
   //       return false;
   //    }

   //    activeBackground = foundTransform.gameObject;
   //    activeBackground.SetActive(true);
   //    return true;
   // }

   #endregion
   #region adventure bord
   public TMP_Text advIDInfo;
   public void AdventureScreenshot()
   {

      gameObjectPngExporter.target = local.currentAdventureScript.gameObject;
      gameObjectPngExporter.CaptureToPng();

   }

   // public void AdventureInfoOpenSnapshot(TMP_Text ID)
   // {

   //    AdventureInfoOpen(ID.text);

   // }
   // public void AdventureInfoOpenTaskMenu()
   // {

   //    AdventureInfoOpen(local.activeAdventureID);


   // }
   // public void AdventureInfoOpen(String ID)
   // {




   //    advIDInfo.text = ID;
   //    local.activeAdventureID = ID;
   //    var adventure = local.Adventure_Pull(ID);
  
   //    Adventureinfoname.text = adventure.Name;
   //    AdventureInfoPopUp.SetActive(true);

   //    qrGenerator.GenerateQRCodeImage("https://gatewayadventure.app/?adventure/open/" + ID, qrImageAdventure);
   //    ThemeController ThemeC = AdventureInfoPopUp.GetComponent<ThemeController>();


   //    if (adventure.ColorTheme != null && adventure.ColorTheme.Count > 0)
   //    {
   //       ThemeC.colors =
   //          adventure.ColorTheme.Select((hex, i) =>
   //              UnityEngine.ColorUtility.TryParseHtmlString(hex, out var c)
   //                  ? c
   //                  : i == 0 ? Color.white : Color.black
   //          ).ToArray();

   //       ThemeC.ChangeTheme();
   //    }




   //    nativeGalleryManager.Pull_ImageToUI(adventure.ImageID, Adventureinfo);
   // }
   public void setEditorMode()
   {
      if (userManager.DevMode)
      {
         return;
      }
      if (userManager.ID != "0")
      {
         userManager.EditorMode = true;
      }
   }

   public void OpenlocationURL()
   {

     // print ("https://www.google.com/maps/search/?api=1&query=" + local.currentAdventureLocation);
      OpenURL("https://www.google.com/maps/search/?api=1&query=" + local.currentAdventureLocation);
   }
   public RawImage qrImagepopup;
   public Image qrImageAdventure;
   public TMP_Text Adventureinfoname;
   public Image Adventureinfo;

   public void AdventureIDToggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();

         if (adventure != null && adventure.Footer != null)
         {
            adventure.Footer.SetActive(enabled);
         }
      }
   }
   public void AdventureQRIDToggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.QR.SetActive(enabled);

      }
   }


   public void AdventuretrashToggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.trash.SetActive(enabled);

      }
   }


   public void Adventure_Completed_Toggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.Completedholder.SetActive(enabled);

      }
   }

   public void Adventure_Delete_Toggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.Delete.SetActive(enabled);

      }
   }



   public void Adventure_shadow_Toggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.Shadow.SetActive(enabled);

      }
   }

   public void Adventure_alloff()
   {
      bool enabled = false;
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.Shadow.SetActive(enabled);
         adventure.Completedholder.SetActive(enabled);
         adventure.trash.SetActive(enabled);
         adventure.QR.SetActive(enabled);
         adventure.Footer.SetActive(enabled);
         adventure.info.SetActive(enabled);

      }
   }



   public void AdventureInfoToggle(bool enabled)
   {
      foreach (Transform child in local.AdventuresContaner)
      {
         AdventureScript adventure = child.GetComponent<AdventureScript>();


         adventure.info.SetActive(enabled);

      }
   }
   public void SearchAdventures0(TMP_Text search)
   {


      string query = search.text.Trim();

      foreach (Transform child in local.AdventuresContaner)
      {
         if (string.IsNullOrEmpty(query))
         {
            child.gameObject.SetActive(true);
            continue;
         }

         bool match = child.name.Contains(query, System.StringComparison.OrdinalIgnoreCase);
         child.gameObject.SetActive(match);
      }



   }
   public void SearchAdventures(TMP_InputField search)
   {
      print(search.text);
      string s = search.text.TrimEnd(' ');
      print(s);
      if (s == search.text)
      {
         print("yes");
      }
      foreach (Transform child in local.AdventuresContaner)
      {
         bool containsH = child.name.IndexOf(search.text, System.StringComparison.OrdinalIgnoreCase) >= 0;
         child.gameObject.SetActive(containsH);
      }
   }

   #endregion
   #region slide show



   // public async void SlideshowLoop()
   // {
   //     while (isSlideshowRunning)
   //     {
   //         ChangeHomePage();
   //  qRGenerator.qrImage.gameObject.SetActive(true);
   //         await Task.Delay(2000);

   //         // Stop immediately if requested during the delay
   //         if (!isSlideshowRunning)
   //             break;

   //         AdventureDirectPopUp.SetActive(true);
   //         local.Adventure_Open_ByID("0-0");
   //         qRGenerator.GenerateQRCode("https://gatewayadventure.app/?adventure/open/"+"0-0");
   //         await Task.Delay(2000);

   //         // Repeat...
   //     }
   // }

   // public void EndSlideshow()
   // {
   //     isSlideshowRunning = false;
   //     slideShowexit.SetActive(false);
   //     HambergerMenu.SetActive(true);
   //     qRGenerator.qrImage.gameObject.SetActive(false);
   //     ChangeDevPage();

   // }


   #endregion
   #region ToSort

   public void UNeedtoSave()
   {

      //turn on when read to making login







      //   var user0 = local.User_pull("0");
      //        if (null!=user0.CompletedTasks)
      //       {

      //        MergePopUp.active = true;
      //       }

   }

   public int PushtologinInt = 3;
   public void pushUsertoLoginTriger()
   {
      //turn on when read to making login










      //     int LoginPromt = PlayerPrefs.GetInt("LoginPromt");


      //        if (LoginPromt%PushtologinInt == 0)
      //   {

      //      LoginToSavePopUp.SetActive(true);
      //   }
      //    PlayerPrefs.SetInt("LoginPromt",LoginPromt+1);
   }




   #endregion
    #region Popup
 [Header("PopUps")]
   public GameObject MergePopUp;
   public GameObject waverPopUp;
   public GameObject namechangePopUp;
   public GameObject AdventureDirectPopUp;
   public GameObject AdventureInfoPopUp;
   public GameObject SignInOrUpPopUp;
   public GameObject LoginToSavePopUp;
    public GameObject ShareAdventurePopUp;
   public TMP_Text AdventureInfoPopUpTime;
   public TMP_Text AdventureInfoPopUpLocation;





public Image QRShareAdventure;
public void PopUpShareAdventure()
   {
      
qrGenerator.GenerateQRCodeImage($"https://gatewayadventure.app/?adventure/open/{local.activeAdventureID}",QRShareAdventure);

      ShareAdventurePopUp.SetActive(true);


   }












    #endregion
   
   public void SetActiveObject(GameObject g)
   {

   }


    public GameObject loading_Spinner;
   public GameObject googleSigninPopUp;





public GameObject CompleteContaner;
public GameObject Completetag;

public void OpenMergePopUp()
{
      var user0 = local.User_pull("0");
     if (null!=user0.Completed)
            {

 

    MergePopUp.SetActive(true);

    foreach (CompletedEntry entry in user0.Completed)
    {
        GameObject row = Instantiate(Completetag, CompleteContaner.transform);

        row.GetComponent<TMP_InputField>().text = entry.Type+entry.Id;
    }
            }
}



}

