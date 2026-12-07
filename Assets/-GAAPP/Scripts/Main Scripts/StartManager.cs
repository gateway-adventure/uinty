using System;
using UnityEngine;
using System.Collections.Generic;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI;
using UnityEngine.EventSystems;
using TMPro;
using System.IO;
using System.Threading.Tasks;

public class StartManager : MonoBehaviour
{
    #region ref
    public Supabase supabase;
    public Local localDataBase;
    public PageManager pageManager;
    public UserManager userManager;
    public CellSizerController cellSizerController;
    public Slider AspectRatioSlider;
    public PlatformManager platformManager;
    public DeepLinkManager deepLinkManager;

    public UnityEngine.UI.Button button;
    #endregion

    void Awake()
    {
           if (!PlayerPrefs.HasKey("Downloaded"))
        {

         pageManager.MainBackground.gameObject.SetActive(false);

        }
      
    }

    async Task Start()
    {
      


        button.onClick.Invoke();

        localDataBase.SetFilePaths();
        localDataBase.pull_All_jsons();
        _ = supabase.AppLinks_Download_Async();
      
        //if (!PlayerPrefs.HasKey("Downloaded"))




        if (!File.Exists(localDataBase.filePathUsers))
        {
            PlayerPrefs.SetInt("IconLable", 1);
          
            ///hasura.Users_Pull_All0();
            //  hasura.URLs_Pull("0");

            PlayerPrefs.SetString("Platform", Application.platform.ToString());
            platformManager.SaveWhatAmIRunningOn();
            pageManager.homebackround.Reset();
          
            PlayerPrefs.SetString("ActiveUserID", "0");

            userManager.GenerateUserJsonAsArray();
            //  supabase.DownloadKeyboard();



            //     if (PlayerPrefs.HasKey("VirtualKeyboard"))
            //     {

            //    //    virtualKeyboardsManager.LoadKeyboardFromFile(virtualKeyboardsManager.filePathEnglishKeyboard);


            //     }  
             supabase.Adventure_Download_Snapshots_ByTags("Main");
        }
        else
        {
                if (!PlayerPrefs.HasKey("waverPopUp"))
        {
           // supabase.Adventures_Sync();      
        }

        }
        AspectRatioSlider.value = PlayerPrefs.GetInt("referenceResolution");
        LoadUserPrefs();
        // pageManager.ChangeTaskPage();
       
        // Start as Guest. The stored ActiveUserID is NOT trusted: the signed-in profile is loaded by
        // AuthFlowController.StartupAsync() below, only after the Supabase session is restored and linked.
        userManager.LoadLocalUser(GuestUserId);
        pageManager.refreshIconMenu(true, false, 0, pageManager.HomePageIconList, null, null);
        localDataBase.AdventuresJson = localDataBase.PullListFromFile<AdventuresTableData>(localDataBase.filePathAdventures);
        // localDataBase.InstantiateAllAdventuresForAdventureBoard();
        localDataBase.Users_pull();
  

        localDataBase.Adventure_Pull_All();

        localDataBase.currentUserIDValue = PlayerPrefs.GetString("currentUserIDValue");
        localDataBase.SignInUserIDList = localDataBase.ListToString(PlayerPrefs.GetString("SignInUserIDs"));
        localDataBase.InstantQuickSignIn();

    

        if (!PlayerPrefs.HasKey("Downloaded"))
        {

         pageManager.MainBackground.gameObject.SetActive(true);
            // supabase.Adventure_Download_Snapshots("0");
            PlayerPrefs.SetString("Downloaded", GetPreciseUtcTimestamp());
        }

        await RestoreAuthenticatedUserAsync();

    }

    private const string GuestUserId = "0";

    /// <summary>
    /// Restores the Supabase session (or completes an OAuth/email redirect), resolves the linked GAAPP
    /// user and loads it. Failures (offline, expired session, missing profile) leave the app usable as Guest.
    /// </summary>
    private async Task RestoreAuthenticatedUserAsync()
    {
        try
        {
            await supabase.AuthFlow.StartupAsync();
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ Auth: startup authentication failed: " + ex.Message);
        }
    }

    string GetPreciseUtcTimestamp()
    {
        DateTime now = DateTime.UtcNow;
        long microseconds = now.Ticks % TimeSpan.TicksPerSecond / 10; // 1 tick = 100ns → 10 = 1μs

        string formatted = now.ToString("yyyy-MM-ddTHH:mm:ss");
        string micro = microseconds.ToString("D6"); // Pad to 6 digits
        return $"{formatted}.{micro}+00:00";
    }
    public void LoadUserPrefs()
    {
        // Always applies the grid layout, even when the saved value equals the slider's current value.
        cellSizerController.SetSliderValue(PlayerPrefs.GetFloat(CellSizerController.SliderValuePrefKey));
    }



    public static TMP_InputField GetCurrentSelectedTMPInputField()
    {
        GameObject selected = EventSystem.current.currentSelectedGameObject;

        if (selected == null)
            return null;

        return selected.GetComponent<TMP_InputField>();
    }


}
