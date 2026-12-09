using UnityEngine;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

public class DeepLinkManager : MonoBehaviour
{ 
     public Supabase supabase;
    public PageManager pageManager;
  public Local local;
public string[] slug;

    #if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern string GetURLPath();
    #endif

    void Start()
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        ProcessDeepLink();
        #endif
    }

    void ProcessDeepLink()
    {
        #if UNITY_WEBGL && !UNITY_EDITOR
        string suffix = GetURLPath();
        
        if (!string.IsNullOrEmpty(suffix) && !IsAuthCallbackQuery(suffix))
        {
            slug = SplitSlug(suffix);
            HandleDeepLink(slug[0]);
        }
        #endif
    }

    // Supabase Auth redirects return to the app with these query parameters; SupabaseAuth handles them.
    private static readonly string[] AuthCallbackQueryKeys = { "code=", "error=", "error_description=", "access_token=" };

    /// <summary>True when the URL query is a Supabase Auth callback rather than an app deep link.</summary>
    private static bool IsAuthCallbackQuery(string query) =>
        AuthCallbackQueryKeys.Any(key => query.StartsWith(key, System.StringComparison.Ordinal) ||
                                         query.Contains("&" + key));

  /// <summary>Routes an in-app deep link such as "adventure/task/open/ADV_ID/TASK_ID".</summary>
  public void testDeepLink(string suffix)
    {
      if (string.IsNullOrWhiteSpace(suffix)) return;
      slug = SplitSlug(suffix);
      HandleDeepLink(slug[0]);
    }

    /// <summary>Splits a deep link into segments, trimming stray whitespace/newlines from every ID.</summary>
    private static string[] SplitSlug(string suffix) =>
        suffix.Trim().Split('/').Select(segment => segment.Trim()).ToArray();

    // Host used by all Gateway Adventure deep link URLs, e.g. https://gatewayadventure.app/?adventure/open/<ID>
    private const string AppHost = "gatewayadventure.app";

    /// <summary>
    /// Handles text decoded from a QR code. If it is a Gateway Adventure link, the URL prefix is
    /// stripped and the remaining deep link (e.g. "adventure/open/ID") is routed in-app instead of
    /// opening a web page. Returns false when the text is not a valid app deep link.
    /// </summary>
    public bool TryHandleScannedText(string scannedText)
    {
        if (string.IsNullOrWhiteSpace(scannedText)) return false;
        if (!System.Uri.TryCreate(scannedText.Trim(), System.UriKind.Absolute, out System.Uri uri)) return false;
        if (!uri.Host.EndsWith(AppHost, System.StringComparison.OrdinalIgnoreCase)) return false;

        string deepLinkSuffix = System.Uri.UnescapeDataString(uri.Query.TrimStart('?')).Trim('/');
        print(deepLinkSuffix);
        if (string.IsNullOrEmpty(deepLinkSuffix)) return false;

        testDeepLink(deepLinkSuffix);
        return true;
    }

    // Returns true when the current slug has at least the requested number of segments.
    private bool HasSlugSegments(int requiredCount)
    {
        if (slug != null && slug.Length >= requiredCount) return true;
        Debug.LogWarning($"Deep link is missing segments (needs {requiredCount}): {string.Join("/", slug ?? new string[0])}");
        return false;
    }



    void HandleDeepLink(string prefix)
    {
        Debug.Log($"Deep link activated: {prefix}");
        
        switch (prefix)
        {

             case "page":
                if (pageManager != null && HasSlugSegments(2))
                {
                    Pages(slug[1]);

                }
                break;

            case "adventure":
             if (HasSlugSegments(2)) Adventures(slug[1]);
                break;


                
            default:
                Debug.Log($"Unknown page: {prefix}");
                break;
        }
    }


    void Pages(string page)
    {
        Debug.Log($"Deep link activated: {page}");
        
        switch (page)
        {

             case "Privacy":
                if (pageManager != null)
                {
                    pageManager.ChangeLegalityPage("Privacy Policy");

                }
                break;

            case "Terms":
                if (pageManager != null)
                {
                    pageManager.ChangeLegalityPage("Terms of Service");
            
                }
                break;
        case "adventureboard":
                if (pageManager != null)
                {
                    pageManager.ChangeAdventureBoardPage();

                }
                break;
                  case "home":
                if (pageManager != null)
                {
                    pageManager.ChangeHomePage();

                }
                break;
                  case "setting":
                if (pageManager != null)
                {
                    pageManager.SettingPage();

                }
                break;

            
            default:

            
                Debug.Log($"Unknown page: {page}");
                break;
        }
    }

//https://gatewayadventure.app/?adventure/snapshot/0-0


    public void Adventures(string action)
    {
        Debug.Log($"Deep link activated: {action}");
       if (!HasSlugSegments(3)) return;
       string ID = slug[2];
        switch (action)
        {

             case "snapshot":       
        _=  supabase.Adventure_Download_Snapshots_Async(new List<string> { ID });
                break;

            case "download":
            
               
                break;
            case "open":
             //https://gatewayadventure.app/?adventure/snapshot/0-0
              pageManager.AdventureDirectPopUp.SetActive(true);
               local.Adventure_Open_ByID(ID);
                break;

            case "task":
            //https://gatewayadventure.app/?adventure/task/open/0-0/0-0
             Task(slug[2]);

                break;
            
            default:
                Debug.Log($"Unknown action: {action} try snapshot,download,open,task");
                break;
        }
    }

     public async Task Task(string action)
    {
        Debug.Log($"Deep link activated: {action}");
       if (!HasSlugSegments(5)) return;
       string adventureID = slug[3];
       string taskID = slug[4];
        switch (action)
        {

          

            case "open":
             pageManager.AdventureDirectPopUp.SetActive(true);
             await local.Adventure_Open_ByID_Async(adventureID);
              pageManager.ChangeTaskPage();
               local.TaskComponents_Pull_ID_Type(taskID);
                break;


            
case "justdownlaodTask":
   
   var adventure = local.Adventure_Pull(adventureID);
                // Only download when the info task or one of its child tasks is missing locally.
                if (!supabase.IsTaskTreeStoredLocally(taskID))
                {
                    pageManager.AdventureDirectPopUp.SetActive(true);
                    await supabase.TasksAndComponents_Download_Async(new List<string> { taskID });
                    pageManager.AdventureDirectPopUp.SetActive(false);
                }
                 print("good999999999999"+taskID);
  
      pageManager.ChangeTaskPage();
   

         if (string.IsNullOrEmpty(adventure.ImageID))
    {
  
       
        pageManager.TaskBackground.sprite=local.gatewaylogo;
      
    }
    else
    {
    
        local.nativeGalleryManager.Pull_ImageToUI(adventure.ImageID, pageManager.TaskBackground);
    }
     if (adventure.ColorTheme != null && adventure.ColorTheme.Count > 0)
            {
                 local.taskComponentManager.themeController.colors =
                  adventure.ColorTheme.Select((hex, i) =>
                      UnityEngine.ColorUtility.TryParseHtmlString(hex, out var c)
                          ? c
                          : i == 0 ? Color.white : Color.black
                  ).ToArray();

                local.taskComponentManager.themeController.ChangeTheme();
            }



    local.TaskComponents_Pull_ID_Type(taskID);
    

    break;
    default:
                Debug.Log($"Unknown action: {action} try");
                break;
        }
    }

 







#if UNITY_WEBGL && !UNITY_EDITOR
[DllImport("__Internal")]
private static extern void SafariOpenURL(string url);
#endif











    
}

   