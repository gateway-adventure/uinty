using UnityEngine;
using System.IO;
using Newtonsoft.Json;
using System.Threading.Tasks;
using System;
using System.Linq;
using System.Collections.Generic;
using TMPro;
using System.Globalization;

using NUnit.Framework;
using UnityEngine.Rendering;
using System.Collections;
using Unity.Collections;
using UnityEngine.Assertions.Must;
using UnityEngine.UI;
using UnityEditor;




public class Local : MonoBehaviour
{
    /// <summary>Passed as the required completion time when a task has no timing requirement.</summary>
    private const string NoRequiredCompletionTime = "";

    #region ref
    [Header("scripts")]
    public NativeGalleryManager nativeGalleryManager;
    public Supabase supabase;
    public PageManager pageManager;
    public TaskComponentManager taskComponentManager;
    public DevNav davNav;
    public TaskScript taskScript;
    public AdventureScript adventureScript;
    public AdventureScript currentAdventureScript;
    public string currentAdventureLocation;
    public UserManager userManager;
    public TaskComponentScript taskComponentScript;
    public NotificationManager notificationManager;
    public URLComponentScript uRLComponentScript;
    public NFCComponentScript nfcComponentScript;
    public QRGenerator qrGenerator;
    public ParticleDotMover particleDotMover;
    public ParticleDotMover firework;

    public DeepLinkManager deepLinkManager;
    public DragNDropComponentScript dragNDropComponentScript;
    public ImageComponentScript imageComponentScript;
    public TextBoxComponentScript textBoxComponentScript;
    public PasswordComponentScript passwordComponentScript;
    public LocksComponentScript locksComponentScript;
    public GameObject AdventuretoCompleteContaner;
    public string passTaskID;
    public GameObject LockTaskG;
    public Sprite gatewaylogo;

    [Header("filePath")]
    public string filePathAdventures;
    public string filePathTasks;
    public string filePathUsers;
    public string filePathURLs;
    public string filePathTC_NFC;
    public string filePathTC_DragNDrop;
    public string filePathTC_Image;
    public string filePathTC_URL;
    public string filePathTC_Password;
    public string activeAdventureID;
    public string filePathTC_TextBox;
    public string filePathTC_Lock;
    public string filePathImages;
    public string activeTaskID;
    public string filePathAdventure;
    public string filePathTasksComponents;
    public string filePathSlideshows;

    [Header("to sort")]

    public PinSpawner pinSpawner;
    public List<string> SignInUserIDList = new List<string>();
    public GameObject QuickSignInG;

    public TMP_Text QuickSignInName;
    public TMP_Text QuickSignInID;
    public RectTransform QuickSignInContaner;
    public RectTransform ToCompleteContaner;
    public GameObject ToCompleteComponent;
    public InTaskComponent tempTaskComponent;
    public TMP_Text ActiveAdventureImageID;
    #region Adventure Board
    public CellSizerController cellSizerController;
    public GameObject adventurePrefab;
    public Transform AdventuresContaner;

    #endregion
    #region Task Menu
    #region Task 
    public GameObject TasksPrefab;
    public Transform TasksContaner;
    public Transform TasksComponentContaner;
    #endregion
    #region Task Components GameObjects / TCG
    public GameObject ComponentsContaner;

    public GameObject TCG_DragNDrop;
    public GameObject TCG_Image;
    public GameObject TCG_URL;
    public GameObject TCG_Password;
    public GameObject TCG_Locks;
    /// <summary>Template for the Hidden component (a LocksComponentScript with listKind = Hidden).</summary>
    public GameObject TCG_Hidden;
    public GameObject TCG_TextBox;
    public GameObject TCG_NFC;
    public GameObject TCG_Task;
    #endregion
    #endregion
    #endregion
    #region Local
    #region URLs


    public string URLs_Pull_URL(string Name)
    {
        List<URLsTableData> urlsList = PullListFromFile<URLsTableData>(filePathURLs);

        foreach (var urlData in urlsList)
        {
            if (urlData.Names != null && urlData.URLs != null)
            {
                int index = urlData.Names.IndexOf(Name);

                if (index >= 0 && index < urlData.URLs.Count)
                {
                    return urlData.URLs[index];
                }
            }
        }

        Debug.LogWarning($"⚠️ No URL found for name: {Name}");
        return null;
    }


    public List<URLsTableData> URLsJson;
    #endregion
    #region Users
    [Header("Users")]
    public List<UsersTableData> UsersJson;
    public void Users_pull()
    {
        UsersJson = PullListFromFile<UsersTableData>(filePathUsers);
    }
    public UsersTableData User_pull(string id)
    {
        return UsersJson.Find(t => t.ID == id);
    }


    public void Users_Push()
    {
        PushListToFile(filePathUsers, UsersJson);
    }







    // public GameObject ProfileContaner;
    public GameObject UserSnapshot;
    public TMP_Text UserSnapshot_Name;
    public TMP_Text UserSnapshot_ID;
    public TMP_Text UserMasterFolderID;


    public Image UserSnapshot_Image;
    /// <summary>Adds a user ID to the quick sign-in list if it isn't already present, then refreshes the UI.</summary>
    public void SignInUserIDList_Update(string userId)
    {
        if (!SignInUserIDList.Contains(userId))
        {
            SignInUserIDList.Add(userId);
            PlayerPrefs.SetString("SignInUserIDs", string.Join(", ", SignInUserIDList));
        }
        InstantQuickSignIn();
    }
    public void InstantQuickSignIn()
    {
        ClearQuickSignIn();
        foreach (string ID in SignInUserIDList)
        {
            QuickSignInID.text = ID;
            GameObject go = Instantiate(QuickSignInG, QuickSignInContaner);
            go.name = ID;
        }
    }
    /// <summary>Removes all quick sign-in entries, keeping the first child (index 0) of the container.</summary>
    public void ClearQuickSignIn()
    {
        const int keptChildCount = 1;

        for (int childIndex = QuickSignInContaner.childCount - 1; childIndex >= keptChildCount; childIndex--)
        {
            DestroyImmediate(QuickSignInContaner.GetChild(childIndex).gameObject);
        }
    }
    public void SignInUserIDList_Delete()
    {
        SignInUserIDList.Remove(userManager.ID);
        PlayerPrefs.SetString("SignInUserIDs", string.Join(", ", SignInUserIDList));
        InstantQuickSignIn();
    }
    public void User_Download_Snapshot()
    {
        var users = PullListFromFile<UsersTableData>(filePathUsers);
        ClearAdventures();
        foreach (var user in users)
        {
            if ("0" != user.ID)
            {
                UserSnapshot_Name.text = user.Name;
                UserSnapshot_ID.text = user.ID;
              //  UserMasterFolderID.text = user.GoogleSheetID;
                nativeGalleryManager.Pull_ImageToUI(user.ID, UserSnapshot_Image);
                print($"ID: {user.ID}, Name: {user.Name}");
                GameObject G = Instantiate(UserSnapshot, AdventuresContaner.transform);
                G.name = user.ID;
                // G.GetComponentInChildren<TMP_Text>().text = user.Name;
            }
        }
    }
    public bool Users_Pull_Exist_ID(string id)
    {
        var users = PullListFromFile<UsersTableData>(filePathUsers);
        var targetID = users.FirstOrDefault(adv => adv.ID == id);
        if (users.Contains(targetID))
        {
            return true;
        }
        return false;
    }
    public void Users_Delete(string userID)
    {
        var users = PullListFromFile<UsersTableData>(filePathUsers);
        if (users == null || users.Count == 0)
        {
            Debug.LogError($"⚠️ No users found in file: {filePathUsers}");
            return;
        }
        var user = users.FirstOrDefault(u => u.ID == userID);
        if (user == null)
        {
            Debug.LogWarning($"⚠️ No user found with ID: {userID}");
            return;
        }
        users.Remove(user);
        PushListToFile(filePathUsers, users);
        Debug.Log($"🗑️ User with ID '{userID}' has been deleted from Users.json.");
    }
    public void Users_Delete_ActiveUser()
    {
        Users_Delete(PlayerPrefs.GetString("ActiveUserID"));
        SignInUserIDList_Delete();
    }

    public string Users_Pull_ID_By_Email(string emailToCheck)
    {
        Users_pull();

        if (UsersJson == null || UsersJson.Count == 0)
        {
            Debug.LogWarning("No users found in local database.");
            return null;
        }

        var user = UsersJson.FirstOrDefault(user =>
            !string.IsNullOrEmpty(user.Email) &&
            user.Email.Trim().Equals(emailToCheck.Trim(), StringComparison.OrdinalIgnoreCase)
        );

        return user?.ID;
    }




    public void Users_Delete_ToCompleted(String TaskComponent)
    {
        Users_pull();
        var user = User_pull(userManager.ID);

        if (user?.Completed == null) return;

        // Find all matching components
        var toRemove = user.Completed
            .Where(c => c != null && c.Reference.StartsWith(TaskComponent))
            .ToList();

        // Remove them
        foreach (var item in toRemove)
        {
            user.Completed.Remove(item);
        }

        // Save back to JSON
        Users_Push();

    }



    // public void User_Push_ToUpLoadList(string s)
    // {
    //     Users_pull();
    //     var user = User_pull(userManager.ID);
    //     if (user.ToUpload == null)
    //     {
    //         user.ToUpload = new List<string>();
    //     }



    //     if (!user.ToUpload.Contains(s))
    //     {
    //         user.ToUpload.Add(s);
    //         Users_Push();
    //     }



    // }





    public void User_Merge_Guest()
    {
        User_Merge("0", userManager.ID);
        supabase.User_Sync_Completed_IfPending();

    }

    //                           1 is mergeing in to 2 
    public void User_Merge(string ID1, string ID2)
    {
        Users_pull();
        var user1 = User_pull(ID1);
        var user2 = User_pull(ID2);

        // Add null checks for users
        if (user1 == null || user2 == null)
        {
            Debug.LogError($"User_Merge failed: user1 or user2 is null (ID1: {ID1}, ID2: {ID2})");
            return;
        }

        // Initialize Completed lists if they are null
        if (user1.Completed == null)
            user1.Completed = new List<CompletedEntry>();
        if (user2.Completed == null)
            user2.Completed = new List<CompletedEntry>();

        // Initialize ToUpload list if needed
        if (user2.ToUpload == null)
            user2.ToUpload = new List<string>();

        // Move each of user1's entries into user2, keeping the newest entry per Type,ID
        foreach (CompletedEntry entry in user1.Completed.ToList())
        {
            if (entry == null) continue;

            CompletedEntry existing = user2.Completed
                .Where(t => t != null && t.IsSameCompletion(entry))
                .OrderByDescending(t => t.Timestamp)
                .FirstOrDefault();
            if (existing != null)
            {
                if (entry.Timestamp < existing.Timestamp)
                    continue;

                user2.Completed.RemoveAll(t => t != null && t.IsSameCompletion(entry));
            }

            user2.Completed.Add(entry);
            user2.ToUpload.Add(entry.Reference);
            user1.Completed.Remove(entry);
        }




        Users_Push();
    }

    public void User_completed_Push(string type, string id)
    {

        // if(!PlayerPrefs.HasKey("editing"))
        //         {



        Users_pull();
        var user = User_pull(userManager.ID);

        // Find the user by ID

        if (user == null)
        {
            Debug.LogWarning($"⚠️ User with ID '{userManager.ID}' not found.");
            return;
        }
        // Initialize Completed if null
        if (user.Completed == null)
            user.Completed = new List<CompletedEntry>();

        // Completing the root task of the active adventure is saved as an "Adventure" entry
        if (type == CompletedEntry.TaskType && IsActiveAdventureRootTask(id))
            type = CompletedEntry.AdventureType;

        // Remove any previous entries for this Type,ID so only the latest timestamp is kept
        // (Task and Adventure entries of the same ID replace each other, including legacy "Task" saves)
        if (CompletedEntry.IsTaskOrAdventureType(type))
            user.Completed.RemoveAll(entry => entry == null || entry.MatchesTask(id));
        else
            user.Completed.RemoveAll(entry => entry == null || entry.Matches(type, id));

        // Add the updated entry with the current timestamp
        CompletedEntry newEntry = new CompletedEntry(type, id, StanderTimeStamp());
        user.Completed.Add(newEntry);

        // Signed-in users: queue the completion so it survives a failed / offline upload
        bool isSignedIn = Supabase.IsSignedInUser(user.ID);
        if (isSignedIn)
        {
            if (user.ToUpload == null)
                user.ToUpload = new List<string>();
            if (!user.ToUpload.Contains(newEntry.Reference))
                user.ToUpload.Add(newEntry.Reference);
        }
   
       




        // if (userManager.ID != "0")
        // {
        // //          if (id.StartsWith("0"))
        // // {
        // //     string toUploadKey = "Adventure_" + activeAdventureID;
        // //     if (user.ToUpload == null) user.ToUpload = new List<string>();
        // //     if (!user.ToUpload.Contains(toUploadKey))
        // //         user.ToUpload.Add(toUploadKey);

        // // }

        // //    if (id.StartsWith("0"))
        // // {
        // //      user.ToUpload.Add(newCompletedEntry);   
        // // }

        // }
        // else
        // {
        //    // pageManager.pushUsertoLoginTriger();
        // }





        // if (type.StartsWith("TC_"))
        // {
        //     string[] parts = type.Split('_');
        //     type = parts[0];
        // }

        // switch (type)
        // {
        //     case "Task":




            //     if (activeTaskID == activeAdventureID)
            //     {
            //         firework.SpawnAndMoveDot();
            //         currentAdventureScript.Complete();
            //     }
            //     else
            //     {
            //         particleDotMover.SpawnAndMoveDot();
            //     }

            //     break;
            // // case "TC":

            // //     particleDotMover.SpawnAndMoveDot();
            // //     break;

            // default:


               // Debug.LogError($"❌ Unknown type: {type}");
                // break;
      // }
    if (type.StartsWith(CompletedEntry.TaskType) || type == CompletedEntry.AdventureType)
        {
              if (IsActiveAdventureRootTask(activeTaskID))
                {
                    firework.SpawnAndMoveDot();
                    currentAdventureScript.Complete();
                }
                else
                {
                    particleDotMover.SpawnAndMoveDot();
                }
        }
        else
        {
              particleDotMover.SpawnAndMoveDot();
        }


        Users_Push();

        // Unlock / reveal sub-tasks in the open task whose conditions are now met
        RefreshOpenSubTaskConditions(user);

        // Upload right away; if it fails the entry stays in ToUpload and is retried later
        if (isSignedIn)
            _ = supabase.User_Sync_Completed_async();


        // }





    }

    /// <summary>
    /// Re-evaluates Locks and Hidden conditions of every sub-task row currently shown in the open task,
    /// so completing a component (e.g. a Password) unlocks or reveals sub-tasks without reopening the task.
    /// </summary>
    /// <param name="user">User whose completed list is used for the checks.</param>
    public void RefreshOpenSubTaskConditions(UsersTableData user)
    {
        if (user == null || taskComponentManager == null || taskComponentManager.complist == null) return;

        foreach (GameObject componentObject in taskComponentManager.complist)
        {
            if (componentObject == null) continue;

            TaskComponentScript componentScript = componentObject.GetComponent<TaskComponentScript>();
            if (componentScript == null || componentScript.ComponentG == null) continue;

            TaskScript subTaskScript = componentScript.ComponentG.GetComponent<TaskScript>();
            if (subTaskScript == null) continue;

            TasksTableData subTask = Task_Pull(subTaskScript.ID);
            if (subTask == null) continue;

            bool isLockShown = subTaskScript.LockImage != null && subTaskScript.LockImage.activeSelf;
            if (isLockShown && TC_Locks_Test(subTask, user))
                subTaskScript.Unlock();

            if (conditionHiddenTaskObjects.Contains(componentObject) && !TC_Hidden_Test(subTask, user))
            {
                conditionHiddenTaskObjects.Remove(componentObject);
                componentObject.SetActive(true);
            }
        }
    }


    /// <summary>Condition-list token: passes when either side passes.</summary>
    private const string ConditionOrToken = "OR";
    /// <summary>Condition-list token: passes only when both sides pass. Adjacent entries with no token are also AND.</summary>
    private const string ConditionAndToken = "AND";

    /// <summary>
    /// Evaluates a condition list such as [A, AND, B, OR, C] as (A AND B) OR C.
    /// AND binds tighter than OR, tokens are case-insensitive, and adjacent entries
    /// without a token between them are treated as AND (backward compatible).
    /// </summary>
    /// <param name="conditions">Mixed list of condition entries and AND/OR tokens.</param>
    /// <param name="isConditionMet">Checks a single condition entry.</param>
    /// <param name="resultWhenEmpty">Returned when the list contains no condition entries.</param>
    public static bool EvaluateConditionList(List<string> conditions, Func<string, bool> isConditionMet, bool resultWhenEmpty)
    {
        if (conditions == null || conditions.Count == 0) return resultWhenEmpty;

        bool groupResult = true;
        bool groupHasEntries = false;
        bool listHasEntries = false;

        foreach (string rawToken in conditions)
        {
            string token = rawToken?.Trim();
            if (string.IsNullOrEmpty(token)) continue;

            if (token.Equals(ConditionOrToken, StringComparison.OrdinalIgnoreCase))
            {
                if (groupHasEntries && groupResult) return true;
                groupResult = true;
                groupHasEntries = false;
                continue;
            }

            if (token.Equals(ConditionAndToken, StringComparison.OrdinalIgnoreCase)) continue;

            // Skip further checks once the current AND group has already failed
            if (groupResult) groupResult = isConditionMet(token);
            groupHasEntries = true;
            listHasEntries = true;
        }

        if (!listHasEntries) return resultWhenEmpty;
        return groupHasEntries && groupResult;
    }

    /// <summary>
    /// Returns true when the task's ToComplete condition list (with AND/OR) is satisfied.
    /// A task with nothing to complete counts as complete.
    /// </summary>
    public bool Task_Check_Complete(TasksTableData task)
    {
        if (task == null) return false;
        if (task.ToComplete == null) return true;
        var user = User_pull(userManager.ID);
        return EvaluateConditionList(task.ToComplete, entry => IsComponentCompleted(user, entry), resultWhenEmpty: true);
    }





    #endregion
    #region Adventures
    [Header("Adventures")]
    public List<AdventuresTableData> AdventuresJson;
    public TMP_InputField ABHeader;


    public AdventuresTableData Adventure_Pull(string id)
    {
        return AdventuresJson.Find(t => t.ID == id);

    }

    /// <summary>Returns the root task ID of the adventure, or the adventure ID itself when it has no Task set or is not stored locally.</summary>
    public string Adventure_RootTaskID(string adventureID)
    {
        return Adventure_Pull(adventureID)?.GetRootTaskID() ?? adventureID;
    }

    /// <summary>True when the given task is the root task of the active adventure.</summary>
    public bool IsActiveAdventureRootTask(string taskID)
    {
        return !string.IsNullOrWhiteSpace(taskID) && taskID == Adventure_RootTaskID(activeAdventureID);
    }

    /// <summary>
    /// Returns the newest completion entry of the given task ID, whether it was saved as
    /// "Task" (regular task / legacy saves) or "Adventure" (adventure root task). Null when not completed.
    /// </summary>
    /// <param name="user">User whose completed list is searched.</param>
    /// <param name="taskId">Task ID to look up.</param>
    public CompletedEntry FindTaskCompletion(UsersTableData user, string taskId)
    {
        if (user?.Completed == null || string.IsNullOrWhiteSpace(taskId)) return null;

        return user.Completed
            .Where(entry => entry != null && entry.MatchesTask(taskId))
            .OrderByDescending(entry => entry.Timestamp)
            .FirstOrDefault();
    }

    /// <summary>
    /// Returns the newest completion entry of an adventure: its root task ("Adventure" or legacy "Task"),
    /// falling back to an entry saved under the adventure ID itself. Null when not completed.
    /// </summary>
    /// <param name="user">User whose completed list is searched.</param>
    /// <param name="adventureID">Adventure to look up.</param>
    public CompletedEntry FindAdventureCompletion(UsersTableData user, string adventureID)
    {
        if (string.IsNullOrWhiteSpace(adventureID)) return null;

        return FindTaskCompletion(user, Adventure_RootTaskID(adventureID))
               ?? FindTaskCompletion(user, adventureID);
    }
    public void Adventures_Push()
    {
        PushListToFile(filePathAdventures, AdventuresJson);
        Adventures_Pull();
    }
    public void Adventures_Pull()
    {
        AdventuresJson = PullListFromFile<AdventuresTableData>(filePathAdventures);
    }

    #region Adventure Export / Import

    /// <summary>Full path of the last exported adventure package (runtime, works in builds).</summary>
    [HideInInspector] public string lastExportedAdventurePath;

    /// <summary>Exports the active adventure to persistentDataPath/Exports. Hook this to a UI Button.</summary>
    public void Adventure_Export_Active() => Adventure_Export(activeAdventureID);

    /// <summary>Exports the adventure with the given ID. Returns the saved file path, or null on failure.</summary>
    public void Adventure_Export(string adventureID)
    {
        lastExportedAdventurePath = AdventurePackage.Export(adventureID);
        //return lastExportedAdventurePath;
    }

    /// <summary>Imports a package file and refreshes in-memory data. Returns the adventure ID, or null on failure.</summary>
   
   
    public void Adventure_Import0(string packageFilePath)=> Adventure_Import(packageFilePath);
    public string Adventure_Import(string packageFilePath)
    {
        string importedAdventureID = AdventurePackage.Import(packageFilePath);
        if (importedAdventureID == null) return null;

        Adventures_Pull();
        Tasks_Pull();

        // Rebuild the adventure board so the imported (or overwritten) adventure card appears.
        Adventure_Pull_All();
        if (cellSizerController != null) cellSizerController.refresh();

        return importedAdventureID;
    }

    /// <summary>Test helper: re-imports the last exported package. Hook this to a UI Button.</summary>
    public void Adventure_Import_LastExport()
    {
        if (string.IsNullOrEmpty(lastExportedAdventurePath))
        {
            Debug.LogWarning("No adventure has been exported this session.");
            return;
        }
        Adventure_Import(lastExportedAdventurePath);
    }

    #endregion

    public void Adventure_Open_ByID(String ID) => _ = Adventure_Open_ByID_Async(ID);

           

    public async Task Adventure_Open_ByID_Async(String ID)
    {

    // await supabase.Adventure_Download_By_ID_Async(ID);
    //   pageManager.AdventureDirectPopUp.SetActive(false);
    //                Adventure_Open(ID);

        try
        {
            var adventure = Adventure_Pull(ID);
            if (adventure ==null)
            {

                print("full adventure");
               

            //  if (await google.User_GID_Checker(ID));
            //     {
                      await supabase.Adventures_Download_Async(new List<string> { ID });
                   pageManager.AdventureDirectPopUp.SetActive(false);
                    Adventure_Open(ID);
         
               // }
               
                   
            }
            else
            {
                
            
            if (adventure.DownLoaded == false)
            {

                
                print("DownLoaded Task");

                await supabase.TasksAndComponents_Download_Async(new List<string> { adventure.GetRootTaskID() });
                adventure.DownLoaded = true;
                 pageManager.AdventureDirectPopUp.SetActive(false);
                   Adventure_Open(ID);
        
            }else

                {
                       print("nothing");

             pageManager.AdventureDirectPopUp.SetActive(false);
            Adventure_Open(ID);

                }
         


            }
                print("done");

        }
        catch (System.Exception e)
        {
            print("ERROR IN Adventure_pull: " + e);
            print("null");




        }




    }


  public void Adventure_Open(String ID)
    {
       

    // if (!userManager.DevMode)
    // {
    // //  pageManager.waverPopUp.SetActive(true);
    // }
  var adventure =  Adventure_Pull(ID);
    

     SetUserCompletedAdventureTime();

        //currentAdventureScript = this;



  // check if owner
        if (adventure.Owner == userManager.ID)
        {
              userManager.EditorMode = true;
        }
        else
        {

            // check if editor
          
            
           if (adventure != null &&
    adventure.Editers != null &&
    adventure.Editers.Contains(userManager.ID))

                {
                    userManager.EditorMode = true;
                }
                else
                {

  // check if admin
                if (userManager.DevMode)
                {
                     userManager.EditorMode = true;
                }
                else
                {
                     userManager.EditorMode = false;
                        PlayerPrefs.DeleteKey("editing");
                }
                 

                   
                }

             
        }

        adventureEditorPermission = userManager.EditorMode;

    
    

     








    // if (ID.StartsWith("0"))

    // {
    //   if(!userManager.DevMode)
    //   {
    //       if (PlayerPrefs.HasKey("editing"))
    //   {
    //     PlayerPrefs.DeleteKey("editing");
        
    //   }
    //   }
    
    //     userManager.EditorMode = false;
    // }
    // else
    // {
    //    if (ID.StartsWith(userManager.ID))
    // {
     
    //   userManager.EditorMode = true;
          
    // }
    // else
    // {
    //     PlayerPrefs.DeleteKey("editing");
    //    userManager.EditorMode = false;
       
    // }
    // }
     if (!PlayerPrefs.HasKey("waverPopUp"))
    {
       pageManager.waverPopUp.SetActive(true);
 
    }
  
  
    activeAdventureID = ID;
    string rootTaskID = adventure.GetRootTaskID();
     activeTaskID = rootTaskID;



    print (adventure.ImageID);
     
   if (string.IsNullOrEmpty(adventure.ImageID))
    {
  
       
        pageManager.TaskBackground.sprite=gatewaylogo;
      
    }
    else
    {
    
        nativeGalleryManager.Pull_ImageToUI(adventure.ImageID, pageManager.TaskBackground);
    }
  

     TaskComponents_Pull_ID_Type(rootTaskID);
     taskPath.Clear();
    pageManager.ChangeTaskPage();
    taskPath.Add(rootTaskID);
    activeTaskID = rootTaskID;
    taskComponentManager.taskID.text = rootTaskID;

     if (adventure.ColorTheme != null && adventure.ColorTheme.Count > 0)
            {
                 taskComponentManager.themeController.colors =
                  adventure.ColorTheme.Select((hex, i) =>
                      UnityEngine.ColorUtility.TryParseHtmlString(hex, out var c)
                          ? c
                          : i == 0 ? Color.white : Color.black
                  ).ToArray();

                taskComponentManager.themeController.ChangeTheme();
            }


    }

 public void Adventure_info(String adv ,String task )
    {
        if (string.IsNullOrWhiteSpace(task))
        {
            notificationManager.String("no info");
        }
        else
        {
            // deepLinkManager.testDeepLink ("adventure/task/open/"+task);
          deepLinkManager.testDeepLink ("adventure/task/justdownlaodTask/"+adv?.Trim()+"/"+task.Trim());
        }
      
    }
 public void Adventure_active_info( )
    {
       Adventures_Pull();
       var adventure = Adventure_Pull(activeAdventureID);
       deepLinkManager.testDeepLink ("adventure/task/open/"+activeAdventureID+"/"+adventure.InfoTaskID?.Trim());
    }






    public void Adventure_Pull_Tasks_Google(string adventureID)
    {
        var adventures = PullListFromFile<AdventuresTableData>(filePathAdventures);
        if (adventures.Count == 0)
        {
            Debug.LogWarning($"⚠️ No adventures found in: {filePathAdventures}");
            return;
        }
        var targetAdventure = adventures.FirstOrDefault(adv => adv.ID == adventureID);
        if (targetAdventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        adventureScript.ToComplete = targetAdventure.ToComplete;
        print(targetAdventure.GetRootTaskID());
    }
    public void Adventure_Pull_Tasks(string adventureID)
    {

        if (AdventuresJson.Count == 0)
        {
            Debug.LogWarning($"⚠️ No adventures found in: {filePathAdventures}");
            return;
        }
        var targetAdventure = AdventuresJson.FirstOrDefault(adv => adv.ID == adventureID);
        if (targetAdventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        // The adventure now has a single root Task (opened by Adventure_Open), so there is no task list to build here.
        adventureScript.ToComplete = targetAdventure.ToComplete;

        if (PlayerPrefs.HasKey("editing"))
        {
            //  tasksManager.EditOn();
        }
        else
        {
            //  tasksManager.EditOFF();
        }
    }
    public void Adventure_Pull_Task(string taskID)
    {
        if (string.IsNullOrWhiteSpace(taskID))
        {
            Debug.LogWarning("⚠️ Provided taskID is null or empty. Skipping.");
            return;
        }
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var matchedTask = tasks.FirstOrDefault(t => t.ID == taskID);
        if (matchedTask == null)
        {
            Debug.LogWarning($"⚠️ No task found with ID: {taskID}");
            return;
        }
        // Instantiate task prefab
        GameObject taskGO = Instantiate(TasksPrefab, TasksContaner);
        taskGO.name = matchedTask.ID;
        //  tasksManager.taskList.Add(taskGO);
        taskScript = taskGO.GetComponent<TaskScript>();
        taskScript.Name = matchedTask.Name;
        taskScript.ID = matchedTask.ID;
        taskScript.Locks = matchedTask.Locks;
        taskScript.populatTaskInfo();
        passTaskID = matchedTask.ID;
        // Handle locks
        if (taskScript.Locks != null && !CheckToLocksedTask(taskScript.Locks))
        {
            taskScript.Lock();
            Debug.Log("🔒 Task locked");
        }
        else
        {
            Debug.Log("🔓 Task unlocked");
        }
        // Handle completion
        taskScript.Completed = HasCompletedTask(taskScript.ID, taskScript.Time);
        if (taskScript.Completed)
            taskScript.CompletedG.SetActive(true);
        // Handle hidden
        if (IsAdventureTaskHidden(matchedTask))
        {
            RegisterConditionHiddenTask(taskGO);
            Debug.Log("🙈 Task hidden (visible in edit mode)");
        }
    }
    /// <summary>
    /// Updates the completed mark of every adventure card on the board for the active user.
    /// Called whenever a profile is loaded (sign-in, account switch, Guest).
    /// </summary>
    public void RefreshAdventureBoardCompletion()
    {
        if (AdventuresContaner == null)
            return;

        UsersTableData activeUser = User_pull(userManager.ID);
        foreach (Transform child in AdventuresContaner)
        {
            AdventureScript adventureCard = child.GetComponent<AdventureScript>();
            if (adventureCard == null || string.IsNullOrEmpty(adventureCard.ID))
                continue;

            adventureCard.SetCompleted(FindAdventureCompletion(activeUser, adventureCard.ID) != null);
        }
    }

    public void Adventure_Pull_All()
    {
        ClearAdventures();

        if (AdventuresJson == null || AdventuresJson.Count == 0)
        {
            Debug.Log("ℹ️ No adventures found in the file.");
            return;
        }
        foreach (var adv in AdventuresJson)
        {
            GameObject go = Instantiate(adventurePrefab, AdventuresContaner);
            go.name = adv.Name;

            //?? "Unnamed Adventure";
            currentAdventureScript = go.GetComponent<AdventureScript>();

            if (adv.ColorTheme != null && adv.ColorTheme.Count > 0)
            {
                currentAdventureScript.themeController.colors =
                  adv.ColorTheme.Select((hex, i) =>
                      UnityEngine.ColorUtility.TryParseHtmlString(hex, out var c)
                          ? c
                          : i == 0 ? Color.white : Color.black
                  ).ToArray();

                currentAdventureScript.themeController.ChangeTheme();
            }

            currentAdventureScript.Name = adv.Name;
            currentAdventureScript.ID = adv.ID;
            currentAdventureScript.ImageID = adv.ImageID;
            currentAdventureScript.lastUpdateded = adv.LastUpdated;
            currentAdventureScript.InfoTaskID = adv.InfoTaskID;
            nativeGalleryManager.Pull_ImageToUI(adv.ImageID, currentAdventureScript.Image);
            currentAdventureScript.QURL = adv.QURL;


            if (adv.QURL != null)
            {
                qrGenerator.GenerateQRCodeImage(adv.QURL, currentAdventureScript.Code);
            }
            else
            {
                qrGenerator.GenerateQRCodeImage("https://gatewayadventure.app/?adventure/open/" + adv.ID, currentAdventureScript.Code);

            }


            // if (adv.Tasks != null && adv.Tasks.Count > 0)
            if (adv.DownLoaded == true)
            {
                currentAdventureScript.downloadimage.SetActive(true);
                currentAdventureScript.DownLoaded = true;

            }
            else
            {
                currentAdventureScript.downloadimage.SetActive(false);
                currentAdventureScript.DownLoaded = false;

            }
            currentAdventureScript.populatAdventureInfo();

            if (HasCompletedAdventure(adv.ID))
            {

                currentAdventureScript.Complete();
            }


            //currentAdventureScript.CompletedG.SetActive(currentAdventureScript.Completed);
        }
    }






    //                public void PopulateTaskIDsByAdventureID(string adventureID)
    // {
    //     var adventures = PullListFromFile<AdventuresTableData>(filePathAdventures);
    //     if (adventures == null || adventures.Count == 0)
    //     {
    //         Debug.LogWarning("⚠️ No adventures found in the file.");
    //         return;
    //     }
    //     var targetAdventure = adventures.FirstOrDefault(adv => adv.ID == adventureID);
    //     if (targetAdventure == null)
    //     {
    //         Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
    //         return;
    //     }
    //     if (targetAdventure.Tasks == null || targetAdventure.Tasks.Count == 0)
    //     {
    //         Debug.Log($"ℹ️ Adventure '{adventureID}' has no tasks.");
    //         return;
    //     }
    //     adventureScript.ToComplete = targetAdventure.ToComplete;
    //     foreach (string taskID in targetAdventure.Tasks)
    //     {
    //         PopulateTasksNameFromID(taskID);
    //     }
    // }
    public void Adventure_Create()
    {

        if (userManager.DevMode)
        {
            Adventure_Push_New();
        }
        else
        {



            if (userManager.ID == "0")
            {
                pageManager.ChangeSignInPage();


            }
            else
            {
                Adventure_Push_New();
            }
        }
    }
    public void Adventure_Push_New()
    {
        // 1️⃣ Pull existing adventures

        // 2️⃣ Create new adventure

          
        long now = StanderTimeStamp();
        string newAdventureID = StanderTimeStamp().ToString();//IDGenerator
        var newAdventure = new AdventuresTableData
        {
            ID = newAdventureID,
            Name = "New Adventure",
            Access = "Private",
            Owner = userManager.ID == "0" ? null : userManager.ID ,
         
            LastUpdated = now,

            Task = newAdventureID,

            DownLoaded = true
        };
        AdventuresJson.Add(newAdventure);
        // 3️⃣ Push adventures back to file (null-skipping built in)
        Adventures_Push();

        // 4️⃣ Create Adventure UI
        GameObject g = Instantiate(adventurePrefab, AdventuresContaner);
        g.name = newAdventure.Name;
        AdventureScript adventureScript = g.GetComponent<AdventureScript>();
        adventureScript.Name = newAdventure.Name;
        adventureScript.ID = newAdventure.ID;
        adventureScript.access = newAdventure.Access;
        adventureScript.lastUpdateded = now;
        adventureScript.DownLoaded = true;
        adventureScript.downloadimage.SetActive(true);
        activeAdventureID = adventureScript.ID;
        adventureScript.Editors = adventureScript.Editors;
        adventureScript.populatAdventureInfo();
        // string newTaskID = StanderTimeStamp().ToString();//IDGenerator
        // 5️⃣ Add first task to adventure
        //Adventure_Push_Task(activeAdventureID, newTaskID);
        // 6️⃣ Update task completion
        // Adventure_Push_ToComplete(activeAdventureID, newTaskID);
        // Tasks_Push_Simple(newTaskID);
        Adventures_Push();
        cellSizerController.refresh();
        //Adventures_Pull();


        Tasks_Pull();
        //   string    newFirstTaskID = StanderTimeStamp().ToString();//IDGenerator
        //      var task = new TasksTableData
        //         {
        //             ID = newFirstTaskID,


        //         };

        // TasksJson.Add(task);







        var AdventureTask = new TasksTableData
        {
            ID = newAdventure.GetRootTaskID(),
            Owner = userManager.ID == "0" ? null : userManager.ID ,
            //  ToComplete = new List<string> { "Task"+","+newFirstTaskID },
            //   Components = new List<string> { "Task"+","+newFirstTaskID },

        };
        TasksJson.Add(AdventureTask);


        // TasksJson.Add(new TasksTableData { ID = adventureScript.ID });//,  Created = StanderTimeStamp() 



        Tasks_Push();




        //   Task_Push_Component(activeTaskID, adventureScript.ID, "Task");




    }
    /// <summary>Sets (swaps) the root task that the adventure opens with.</summary>
    public void Adventure_Push_Task(string adventureID, string taskID)
    {
        AdventuresTableData targetAdventure = Adventure_Pull(adventureID);
        if (targetAdventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        if (string.IsNullOrWhiteSpace(taskID))
        {
            Debug.LogWarning($"⚠️ Empty task ID. Root task of Adventure '{adventureID}' not changed.");
            return;
        }
        targetAdventure.Task = taskID.Trim();
        Debug.Log($"✅ Adventure '{adventureID}' root task set to '{targetAdventure.Task}'.");
        Adventures_Push();
    }
    public void Adventure_Push_Name_Simple(string adventureID, string Name)
    {

        if (string.IsNullOrWhiteSpace(Name))
        {
            Debug.LogWarning("⚠️ Provided name is null or empty. Cannot update adventure name.");
            return;
        }
        var targetAdventure = Adventure_Pull(adventureID);
        if (targetAdventure != null)
        {
            targetAdventure.Name = Name;
            Debug.Log($"✏️ Adventure '{adventureID}' name updated to '{Name}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        PushListToFile(filePathAdventures, AdventuresJson);
    }
    public void Adventure_Push_Access(string Type)
    {

        var adventure = Adventure_Pull(activeAdventureID);

        if (string.IsNullOrWhiteSpace(Type))
        {
            Debug.LogWarning("⚠️ Provided Access is null or empty. Cannot update adventure Access.");
            return;
        }

        if (adventure != null)
        {
            adventure.Access = Type;
            Debug.Log($"✏️ Adventure '{activeAdventureID}' Access updated to '{Type}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{activeAdventureID}' not found.");
            return;
        }
        Adventures_Push();
    }
    public void Adventure_Push_lastUpdated(string adventureID, long? stamp)
    {


        var targetAdventure = Adventure_Pull(adventureID);
        if (targetAdventure != null)
        {
            if (stamp != null)
            {
                targetAdventure.LastUpdated = stamp.Value;
                Debug.Log($"✏️ Adventure '{adventureID}' name updated to '{stamp}'.");
            }
            else
            {
                targetAdventure.DownLoaded = true;
            }
        }
        else
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        Adventures_Push();
    }
    public void Adventure_Push_LastUpdateded(string adventureID, long stamp)
    {

        var adventure = Adventure_Pull(adventureID);


        if (adventure != null)
        {

            adventure.LastUpdated = stamp;
            Debug.Log($"✏️ Adventure '{adventureID}' name updated to '{stamp}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        Adventures_Push();
        // PushListToFile(filePathAdventures, adventures);
    }
    public void Adventure_Push_ImageID(string ID)
    {

        var targetAdventure = Adventure_Pull(activeAdventureID);

        targetAdventure.ImageID = ID;

        PushListToFile(filePathAdventures, AdventuresJson);
    }
    public void Adventure_Push_Name()
    {
        currentAdventureScript.Push_Name();
    }
    /// <summary>
    /// Deletes the adventure snapshot (UI entry point) and returns to the adventure board page.
    /// Used by scene buttons; background sync should call <see cref="Adventure_Remove_Snapshot"/> instead.
    /// </summary>
    public void Adventure_Delete_Snapshot(string adventureID)
    {


        Adventure_Remove_Snapshot(adventureID);
        pageManager.ChangeAdventureBoardPage();
    }

    /// <summary>
    /// Removes the adventure snapshot from local data and its card from the adventure board,
    /// without changing the active page.
    /// </summary>
    public void Adventure_Remove_Snapshot(string adventureID)
    {
        Adventures_Pull();

        if (string.IsNullOrWhiteSpace(adventureID))
            adventureID = activeAdventureID;

        if (string.IsNullOrWhiteSpace(adventureID))
        {
            Debug.LogWarning("⚠️ Adventure_Remove_Snapshot: no adventure ID provided.");
            return;
        }

        string trimmedAdventureID = adventureID.Trim();

        int removedCount = AdventuresJson.RemoveAll(
            adventure => adventure.ID?.Trim() == trimmedAdventureID
        );

        if (removedCount > 0)
            Adventures_Push();
        else
            Debug.LogWarning($"⚠️ No adventure found with ID: {trimmedAdventureID}");

        // Always remove the card, even if the data entry was already gone
        Adventure_RemoveCardFromBoard(trimmedAdventureID);

        Debug.Log($"🗑️ Adventure snapshot deleted: {trimmedAdventureID}");
    }

    /// <summary>Removes the adventure card with the given ID from the adventure board, if present.</summary>
    public void Adventure_RemoveCardFromBoard(string adventureID)
    {
        if (string.IsNullOrWhiteSpace(adventureID) || AdventuresContaner == null)
            return;

        string trimmedAdventureID = adventureID.Trim();

        for (int childIndex = AdventuresContaner.childCount - 1; childIndex >= 0; childIndex--)
        {
            Transform card = AdventuresContaner.GetChild(childIndex);
            AdventureScript adventureCard = card.GetComponent<AdventureScript>();

            if (adventureCard == null || adventureCard.ID?.Trim() != trimmedAdventureID)
                continue;

            if (currentAdventureScript == adventureCard)
                currentAdventureScript = null;

            Destroy(card.gameObject);
        }
    }
    public void Adventure_Delete_Full(TMP_InputField adventureID) => Adventure_Delete_Full(adventureID.text);
    
    
    public void Adventure_Delete(string adventureID)
    {

        Task_Delete_Recursive(adventureID);

        Adventures_Pull();
        if (adventureID == "")
        {
            adventureID = activeAdventureID;
        }

        // 2️⃣ Find the adventure by ID
        var adventure = Adventure_Pull(adventureID);
        if (adventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        // 3️⃣ Check tasks and print


        adventure.DownLoaded = false;
        currentAdventureScript.DownLoaded = false;
        //   Adventure_Push_lastUpdated(adventureID,"0"+targetAdventure.LastUpdated);
        currentAdventureScript.downloadimage.SetActive(false);


        //    pageManager.ChangeAdventureBoardPage();
        //    Adventures_Push();
        // Adventure_Delete_Snapshot(activeAdventureID);
    }
    public void Adventure_Delete_Full(string id)
    {

        if (id == "")
        {
            id = activeAdventureID;
        }

       
        print("avd ggggggg ");
        Adventure_Delete_Snapshot(id);
       
         print("task gggggg");
        Adventure_Delete(id);
         print("done gggggg ");
    }




    public void PrintTasksInAdventure(string adventureID)
    {
        // 1️⃣ Load adventures from file
        if (!File.Exists(filePathAdventures))
        {
            Debug.LogError($"⚠️ Adventures file not found at: {filePathAdventures}");
            return;
        }
        string jsonContent = File.ReadAllText(filePathAdventures);
        var adventures = JsonConvert.DeserializeObject<List<AdventuresTableData>>(jsonContent);
        if (adventures == null || adventures.Count == 0)
        {
            Debug.LogWarning("⚠️ No adventures found in the file.");
            return;
        }
        // 2️⃣ Find the adventure by ID
        var targetAdventure = adventures.FirstOrDefault(a => a.ID == adventureID);
        if (targetAdventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        // 3️⃣ Print the root task
        Debug.Log($"📜 Root task of Adventure '{adventureID}': {targetAdventure.GetRootTaskID()}");
    }
    public void Adventure_Delete_Task(string adventureID, string taskID)
    {
        var adventures = PullListFromFile<AdventuresTableData>(filePathAdventures);
        var targetAdventure = adventures.FirstOrDefault(a => a.ID.Trim() == adventureID.Trim());
        if (targetAdventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        if (targetAdventure.Task != taskID)
        {
            Debug.Log($"ℹ️ Task '{taskID}' is not the root task of adventure '{adventureID}'. Nothing to remove.");
            return;
        }
        // Clearing Task makes the adventure fall back to its own ID as the root task.
        targetAdventure.Task = null;
        Debug.Log($"🗑️ Task '{taskID}' removed as root task of adventure '{adventureID}'.");
        PushListToFile(filePathAdventures, adventures);
        RemoveLockFromTask(taskID);
    }
    public void Adventure_Push_ToComplete(string adventureID, string taskID)
    {
        var targetAdventure = Adventure_Pull(adventureID);
        if (targetAdventure == null)
        {
            Debug.LogWarning($"⚠️ Adventure with ID '{adventureID}' not found.");
            return;
        }
        targetAdventure.ToComplete ??= new List<string>();
        if (!string.IsNullOrWhiteSpace(taskID))
        {
            if (!targetAdventure.ToComplete.Contains(taskID))
            {
                targetAdventure.ToComplete.Add(taskID);
                Debug.Log($"✅ Added task '{taskID}' to Adventure '{adventureID}' ToComplete list.");
            }
            else
            {
                Debug.Log($"ℹ️ Adventure '{adventureID}' already has task '{taskID}' in ToComplete list.");
            }
        }
        else
        {
            Debug.LogWarning("⚠️ Provided taskID is null or empty. Skipping.");
        }
        Adventures_Push();
    }
    public void AddTaskForToComplete(TMP_InputField tmpInput)
    {
        Adventure_Push_ToComplete(activeAdventureID, tmpInput.text);
    }
    public void AddOr(GameObject prefab)
    {
        Adventure_Push_ToComplete(activeAdventureID, "OR");
        GameObject newGO = Instantiate(prefab, AdventuretoCompleteContaner.transform);
        newGO.name = "OR";
        newGO.GetComponent<TMP_InputField>().text = "OR";
    }
    public void AddTask(GameObject prefab)
    {
        Adventure_Push_ToComplete(activeAdventureID, "");
        GameObject newGO = Instantiate(prefab, AdventuretoCompleteContaner.transform);
        newGO.name = "";
    }
    public void Adventure_Push_Task0(TMP_InputField taskID)
    {
        Adventure_Push_Task(activeAdventureID, taskID.text);
        Adventure_Pull_Task(taskID.text);
    }

    public void Adventure_Image_Push() => _ = Adventure_Image_Push_Async();
    public async Task Adventure_Image_Push_Async()
    {
        print("ddddddddddddddd");
        currentAdventureScript.ImageID = nativeGalleryManager.newimage_Pick(pageManager.TaskBackground, currentAdventureScript.ImageID);
        Adventure_Push_ImageID(currentAdventureScript.ImageID);
        print("aaaaaaaa" + currentAdventureScript.ImageID);

        await nativeGalleryManager.done.Task;
        print("dddddd11111ddddddddd");
        currentAdventureScript.Image.sprite = pageManager.TaskBackground.sprite;




    }
    public void Adventure_pick(Image i) => _ = Adventure_pick_async(i);

    public async Task Adventure_pick_async(Image i)
    {

        print("AAAAAAAaaaaaaaaaaaaaaaaaaa");
        string ID = ActiveAdventureImageID.text;
        if (string.IsNullOrEmpty(ID))
        {
            ID = StanderTimeStamp().ToString();//IDGenerator
            ActiveAdventureImageID.text = ID;
            Adventure_Push_ImageID(ID);
        }


        print("1111111");
        nativeGalleryManager.PickImage(ID, i);

        if (!nativeGalleryManager.enableCropping)
        {

            nativeGalleryManager.SaveTextureAsPng(ID, i);
        }

        await nativeGalleryManager.done.Task;
        currentAdventureScript.Image.sprite = i.sprite;

        print("22222222");
    }
    public void Adventure_Push_Name(string id, string newName)
    {
        Adventures_Pull();
        var adventure = Adventure_Pull(id);
        print(newName);
        print(id);
        if (adventure != null)
        {

            print(newName);
            adventure.Name = newName;

            Debug.Log($"✏️ Task '{id}' name updated to '{newName}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ adventure with ID '{id}' not found.");
            return;
        }
        Adventures_Push();


    }

    public void Adventure_Push_ColorTheme(string id, Color[] colors)
    {
        Adventures_Pull();
        var adventure = Adventure_Pull(id);
       
        print(id);
        if (adventure != null)
        {

         
            adventure.ColorTheme = colors.Select(c => "#" + ColorUtility.ToHtmlStringRGBA(c)).ToList();;

         
        }
        else
        {
            Debug.LogWarning($"⚠️ adventure with ID '{id}' not found.");
            return;
        }
        Adventures_Push();


    }
   public void Adventure_Push_Active_ColorTheme()
    {
      Adventure_Push_ColorTheme(activeAdventureID,taskComponentManager.themeController.colors);
      currentAdventureScript.themeController.colors = taskComponentManager.themeController.colors;
       currentAdventureScript.themeController.ChangeTheme();
    }
    public void Adventure_Push_Info_Task()
    {
        Adventures_Pull();
        var adventure = Adventure_Pull(activeAdventureID);
      string taskId = activeTaskID;
       
        if (adventure != null)
        {

            
            adventure.InfoTaskID = activeTaskID?.Trim();

           
        }
        else
        {
            Debug.LogWarning($"⚠️ adventure with ID '{activeTaskID}' not found.");
            return;
        }
        Adventures_Push();


    }

   public void Adventure_Push_Start_Task()
    {
        Adventures_Pull();
        var adventure = Adventure_Pull(activeAdventureID);
      string taskId = activeTaskID;
       
        if (adventure != null)
        {

            
            adventure.Task = activeTaskID;

           
        }
        else
        {
            Debug.LogWarning($"⚠️ adventure with ID '{activeTaskID}' not found.");
            return;
        }
        Adventures_Push();


    }

    public void Adventures_Open_Active_URL()
    {
       pageManager.OpenURL($"https://gatewayadventure.app/?adventure/open/{activeAdventureID}");
        
        
         }



    #endregion
    #region Tasks
    public List<string> taskPath;

    [Header("Tasks")]
    public List<TasksTableData> TasksJson;
    public void Tasks_Pull()
    {
        TasksJson = PullListFromFile<TasksTableData>(filePathTasks);
    }
    public TasksTableData Task_Pull(string id)
    {
        return TasksJson.Find(t => t.ID == id);
    }


    public void Tasks_Push()
    {
        PushListToFile(filePathTasks, TasksJson);
    }
    // public void Task_Push1()
    // {
    //     // 1️⃣ Create task object in UI
    //     GameObject g = Instantiate(TasksPrefab, TasksContaner);
    //     taskScript = g.GetComponent<TaskScript>();
    //     taskScript.EditOn();

    //     string newTaskID = StanderTimeStamp().ToString();//IDGenerator
    //     taskScript.ID = newTaskID;
    //     taskScript.populatTaskInfo();
    //     tasksManager.taskList.Add(g);

    //     // 2️⃣ Update adventure data (adventure → task relationship)
    //     Adventure_Push_Task(activeAdventureID, newTaskID);
    //     // 3️⃣ Push task into Tasks.json
    //     Tasks_Push_Simple(newTaskID);
    //     // 4️⃣ Update active task pointer
    //     activeTaskID = newTaskID;
    //     Debug.Log($"✅ Task '{newTaskID}' added to Adventure '{activeAdventureID}'.");
    //     Adventures_Push();
    // }
    public void Tasks_Push_Simple(string taskID)
    {
        // Check for duplicate
        if (TasksJson.Any(t => t.ID == taskID))
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' already exists in Tasks.json.");
            return;
        }
        // Create new task with only ID (nulls skipped automatically on save)
        var newTask = new TasksTableData
        {
            ID = taskID,
            Owner = userManager.ID == "0" ? null : userManager.ID ,
            //  Created = StanderTimeStamp()
        };
        TasksJson.Add(newTask);
        PushListToFile(filePathTasks, TasksJson);
        Debug.Log($"✅ Task '{taskID}' added to Tasks.json.");
    }
    public void Task_Push_Component(string componentID, string componentName)
    {

        // var targetTask = Task_Pull(componentName +","+componentID);
        // if (targetTask == null)
        // {
        //     Debug.LogWarning($"⚠️ Task with ID '{activeTaskID}' not found.");
        //     return;
        // }
        // targetTask.Components ??= new List<string>();

        // if (!targetTask.Components.Contains(componentName+","+componentName))
        // {
        //     targetTask.Components.Add(componentName);
        // }

        // PushListToFile(filePathTasks, TasksJson);
        Debug.Log($"✅ Task '{activeTaskID}' updated with component '{componentName}' (ID: '{componentID}').");
    }
    public void Task_Delete_Simple(string taskID)
    {
        var task = Task_Pull(taskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ No task found with ID: {taskID}");
            return;
        }
        TasksJson.Remove(task);
        Tasks_Push();
        Debug.Log($"🗑️ Task with ID '{taskID}' has been deleted from Tasks.json.");
    }
    public void Task_Delete(String id)
    {
        // Task_Delete_Components(id);
        //  Task_Delete_Simple(id);
        Tasks_Pull();
        var task = Task_Pull(id);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ No task found with ID: {id}");
            return;
        }
        TasksJson.Remove(task);
        Tasks_Push();
        Debug.Log($"🗑️ Task with ID '{id}' has been deleted from Tasks.json.");



    }
    public void Task_Push_(TaskScript taskScript)
    {
        var targetTask = Task_Pull(taskScript.ID);
        if (targetTask == null)
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskScript.ID}' not found. No update performed.");
            return;
        }
        targetTask.Name = taskScript.Name;
        Debug.Log($"✏️ Task '{taskScript.ID}' name updated to '{taskScript.Name}'.");
        PushListToFile(filePathTasks, TasksJson);
    }
    public void Task_Push_Name(string taskID, string newName)
    {
        Tasks_Pull();
        var task = Task_Pull(taskID);
        print(newName);
        print(taskID);
        if (task != null)
        {

            print(newName);
            task.Name = newName;

            Debug.Log($"✏️ Task '{taskID}' name updated to '{newName}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' not found.");
            return;
        }
        Tasks_Push();


    }
    public void Task_Push_curent_Name(TMP_InputField newName)
    {
        string taskID = activeTaskID;
        var targetTask = Task_Pull(taskID);
        if (targetTask != null)
        {
            targetTask.Name = newName.text;
            Debug.Log($"✏️ Task '{taskID}' name updated to '{newName}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' not found.");
            return;
        }
        Tasks_Push();


        if (IsActiveAdventureRootTask(taskID))
        {
            Adventure_Push_Name(activeAdventureID, newName.text);
            currentAdventureScript.NameTMP.text = newName.text;

        }

    }


    public void Task_Push_Component(string taskID, string componentID, string componentName)
    {
        var task = Task_Pull(taskID);

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' not found. Cannot add component.");
            return;
        }
        if (task.Components == null)
        {
            task.Components = new List<string>();
        }

        task.Components.Add(componentName + "," + componentID);

        // var settings = new JsonSerializerSettings
        // {
        //     NullValueHandling = NullValueHandling.Ignore,
        //     Formatting = Formatting.Indented
        // };
        //string updatedJson = JsonConvert.SerializeObject(TasksJson, settings);
        Tasks_Push();
        // SafeWriteAllText(filePathTasks, updatedJson);
        Debug.Log($"✅ Task '{taskID}' updated with component '{componentName}' and ID '{componentID}'.");
    }

    /// <summary>Component type name used for sub-task entries in a task's Components list.</summary>
    private const string TaskComponentTypeName = "Task";

    /// <summary>Separator between type and ID in a "Type,ID" component entry.</summary>
    private const char ComponentEntrySeparator = ',';

    /// <summary>
    /// Moves a component entry ("Type,ID") from the active task into another task,
    /// carrying over its ToComplete entry. Returns false if the move is invalid.
    /// </summary>
    public bool TaskComponent_MoveToTask(string componentEntry, string targetTaskID)
    {
        Tasks_Pull();
        TasksTableData sourceTask = Task_Pull(activeTaskID);
        TasksTableData targetTask = Task_Pull(targetTaskID);

        if (sourceTask == null || targetTask == null || sourceTask.ID == targetTask.ID)
        {
            Debug.LogWarning($"⚠️ Cannot move '{componentEntry}' into task '{targetTaskID}': source or target task invalid.");
            return false;
        }

        string[] entryParts = componentEntry.Split(ComponentEntrySeparator);
        bool isTaskEntry = entryParts.Length >= 2 && entryParts[0] == TaskComponentTypeName;

        // Block cycles: a task can't go into itself or into one of its own descendants.
        if (isTaskEntry &&
            (entryParts[1] == targetTaskID ||
             TaskContainsTaskRecursive(entryParts[1], targetTaskID, new HashSet<string>())))
        {
            Debug.LogWarning($"⚠️ Cannot move task '{entryParts[1]}' into '{targetTaskID}': it would create a loop.");
            return false;
        }

        sourceTask.Components?.Remove(componentEntry);
        targetTask.Components ??= new List<string>();
        if (!targetTask.Components.Contains(componentEntry))
        {
            targetTask.Components.Add(componentEntry);
        }

        if (sourceTask.ToComplete != null && sourceTask.ToComplete.Remove(componentEntry))
        {
            targetTask.ToComplete ??= new List<string>();
            if (!targetTask.ToComplete.Contains(componentEntry))
            {
                targetTask.ToComplete.Add(componentEntry);
            }
        }

        Tasks_Push();
        Debug.Log($"✅ Moved '{componentEntry}' from task '{sourceTask.ID}' into task '{targetTaskID}'.");
        return true;
    }

    /// <summary>Returns true if searchTaskID appears anywhere in rootTaskID's sub-task tree.</summary>
    private bool TaskContainsTaskRecursive(string rootTaskID, string searchTaskID, HashSet<string> visitedTaskIDs)
    {
        if (!visitedTaskIDs.Add(rootTaskID)) return false;

        TasksTableData rootTask = Task_Pull(rootTaskID);
        if (rootTask?.Components == null) return false;

        foreach (string entry in rootTask.Components)
        {
            string[] parts = entry.Split(ComponentEntrySeparator);
            if (parts.Length < 2 || parts[0] != TaskComponentTypeName) continue;

            if (parts[1] == searchTaskID ||
                TaskContainsTaskRecursive(parts[1], searchTaskID, visitedTaskIDs))
            {
                return true;
            }
        }
        return false;
    }

    public void Task_Delete_Components(string taskID)
    {
        ClearTaskComponents();
        var task = Task_Pull(taskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ No task found with ID: {taskID}");
            return;
        }
        if (task.Components != null && task.Components != null)
        {
            print("Task_Delete_Components");
            foreach (string component in task.Components)
            {
                string[] parts = component.Split(',');
                Debug.Log(parts[0] + "," + parts[1]);
                Component_Delete_Dynamic(parts[0], parts[1]);
            }
            // Clear the component lists

            task.Components.Clear();
        }
        else
        {
            Debug.Log("ℹ️ No components or IDs to remove.");
        }
        PushListToFile(filePathTasks, TasksJson);
        Debug.Log($"✅ Components of task '{taskID}' have been removed.");
    }
    public void Task_Delete_Component(string taskID, string componentID)
    {
        var task = Task_Pull(taskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{taskID}' not found.");
            return;
        }
        int index = task.Components.IndexOf(componentID);
        if (index == -1)
        {
            Debug.LogWarning($"⚠️ Component ID '{componentID}' not found in task '{taskID}'.");
            return;
        }
        string componentName = (index < task.Components.Count) ? task.Components[index] : "(unknown)";
        // Remove both entries at the same index
        task.Components.RemoveAt(index);
        
        if (index < task.Components.Count)
            task.Components.RemoveAt(index);
        Debug.Log($"✅ Removed component '{componentName}' (ID: '{componentID}') from task '{taskID}'.");
        // Optional: Persist changes
        PushListToFile(filePathTasks, TasksJson);
    }

    public void Task_Force_Complet()
    {
        User_completed_Push("Task", activeTaskID);
    }


    public void Task_Back()
    {
        print(taskPath.Count);
        if (taskPath.Count <= 1)
        {

            pageManager.ChangeAdventureBoardPage();
        }
        else
        {


            taskPath.RemoveAt(taskPath.Count - 1);
            activeTaskID = taskPath[taskPath.Count - 1];
            TaskComponents_Pull_ID_Type(taskPath[taskPath.Count - 1]);


            taskComponentManager.taskID.text = activeTaskID;
        }
    }

    public void Task_Push_ToComplete(string taskID, string componentID, string componentName)
    {
        var task = Task_Pull(taskID);

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' not found. Cannot add component.");
            return;
        }
        if (task.ToComplete == null)
        {
            task.ToComplete = new List<string>();
        }

        task.ToComplete.Add(componentName + "," + componentID);


        Tasks_Push();

        Debug.Log($"✅ Task '{taskID}' updated with component '{componentName}' and ID '{componentID}'.");
    }


    public void Task_Push_New(TaskScript taskScript)
    {

        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        taskScript.ID = newComponentID;
        taskScript.IDTMP.text = "Task" + "," + newComponentID;
      

        Tasks_Pull();

        TasksJson.Add(new TasksTableData 
        { ID = newComponentID, 
          Owner = userManager.ID = userManager.ID ,});//,  Created = StanderTimeStamp() 

        Tasks_Push();

        Users_pull();
        Task_Push_Component(activeTaskID, newComponentID, "Task");
        Task_Push_ToComplete(activeTaskID, newComponentID, "Task");
    InstantiateTaskConponent(TCG_Task, "Task" + "," + newComponentID);


    }

   public void Task_Delete_in_Task(TaskScript taskScript) => Task_Delete_in_Task(taskScript.ID);
    public void Task_Delete_in_Task(string taskID)
    {
        Tasks_Pull();
        var task = Task_Pull(activeTaskID);

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        task.Components?.Remove("Task," + taskID);
         task.ToComplete?.Remove("Task,"+taskID);
        Tasks_Push();
        Debug.Log($"✅ Task '{activeTaskID}' cleaned of TextBox component.");
    }

    // {

    //      Tasks_Pull();
    //     var task =  Task_Pull(taskScript.ID);



    //     if (task == null)
    //     {
    //         Debug.LogWarning($"⚠️ TextBox with ID '{task.ID}' not found.");
    //         return;
    //     }

    //    task.Name  = taskScript.Name;

    //     Debug.Log($"✏️ Task '{task.ID}' text updated.");
    // }
    public void Task_Delete_Recursive(string id)
    {
        List<string> ids = new List<string>();

        ids = supabase.GetAllTasks(id);
        ids.Add(id);
        foreach (string taskID in ids)
        {
            Task_Delete_Components(taskID);
            Task_Delete(taskID);
        }

    }





    #region To Complete Editor


public GameObject toCompleteEditor;
public GameObject toCompleteContaner;
public GameObject toCompletetag;


public void Task_ToComplete_Editor_Add()
    {
  

              GameObject g = Instantiate(toCompletetag, toCompleteContaner.transform);
      
    }


[Tooltip("Save button for the ToComplete list (shown when the editor is opened for ToComplete).")]
public GameObject toCompleteSaveButton;
[Tooltip("Save button for the Components list (shown when the editor is opened for Components).")]
public GameObject componentsSaveButton;

/// <summary>Opens the editor with the active task's ToComplete list.</summary>
public void Task_ToComplete_Editor_Open()
    {
        var task = Task_Pull(activeTaskID);
        if (task == null) { Debug.LogWarning($"To Complete Editor: task '{activeTaskID}' not found."); return; }

        OpenToCompleteEditor(task.ToComplete, showToCompleteSave: true);
    }

/// <summary>Opens the editor with the active task's Components list.</summary>
public void Task_Components_Editor_Open()
    {
        var task = Task_Pull(activeTaskID);
        if (task == null) { Debug.LogWarning($"To Complete Editor: task '{activeTaskID}' not found."); return; }

        OpenToCompleteEditor(task.Components, showToCompleteSave: false);
    }

/// <summary>Saves the editor rows (top to bottom) into the active task's ToComplete list.</summary>
public void Task_ToCompleteEditer_Save()
{
    var task = Task_Pull(activeTaskID);
    if (task == null) { Debug.LogWarning($"To Complete Editor: task '{activeTaskID}' not found, nothing saved."); return; }

    task.ToComplete = ReadToCompleteEditorRows();
    Tasks_Push();
}

/// <summary>Saves the editor rows (top to bottom) into the active task's Components list.</summary>
public void Task_ComponentsEditer_Save()
{
    var task = Task_Pull(activeTaskID);
    if (task == null) { Debug.LogWarning($"To Complete Editor: task '{activeTaskID}' not found, nothing saved."); return; }

    task.Components = ReadToCompleteEditorRows();
    Tasks_Push();
}

/// <summary>Shows the editor, rebuilds its rows and shows only the matching save button.</summary>
private void OpenToCompleteEditor(List<string> entries, bool showToCompleteSave)
{
    toCompleteEditor.SetActive(true);

    // Both save buttons share one spot; only the one for the opened list may be active.
    if (toCompleteSaveButton != null) toCompleteSaveButton.SetActive(showToCompleteSave);
    if (componentsSaveButton != null) componentsSaveButton.SetActive(!showToCompleteSave);

    davNav.DeleteChildern(toCompleteContaner);

    if (entries == null) return;
    foreach (string entry in entries)
    {
        GameObject row = Instantiate(toCompletetag, toCompleteContaner.transform);
        row.GetComponent<TMP_InputField>().text = entry;
    }
}

/// <summary>Reads the text of every row in the editor, in display order.</summary>
private List<string> ReadToCompleteEditorRows()
{
    List<string> rows = new List<string>();
    foreach (Transform child in toCompleteContaner.transform)
    {
        TMP_InputField inputField = child.GetComponent<TMP_InputField>();
        if (inputField != null) rows.Add(inputField.text.Trim());
    }
    return rows;
}







    

   
   
   
   
   
     #endregion

    #endregion
    #region TasksComponents

    #region URL
    [Header("URL")]
    public List<TC_URLTableData> TC_URLJson;
    public TC_URLTableData TC_URL_pull(string id)
    {

        return TC_URLJson.Find(t => t.ID == id);
    }
    public void TC_URL_Push()
    {
        PushListToFile(filePathTC_URL, TC_URLJson);
    }
    public void TC_URLs_Pull()
    {
        TC_URLJson = PullListFromFile<TC_URLTableData>(filePathTC_URL);

    }

    public void TC_URL_Push_New(URLComponentScript urlComponent)
    {

        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        urlComponent.ID = newComponentID;
        urlComponent.ID_TMP.text = newComponentID;
        var entries = PullListFromFile<TC_URLTableData>(filePathTC_URL);
        // ✅ CORRECT - checking if the new component ID already exists
        if (entries.Any(e => e.ID.Trim() == newComponentID.Trim()))
        {
            Debug.Log($"ℹ️ Image component with ID '{newComponentID}' already exists.");
            return;
        }

        entries.Add(new TC_URLTableData 
        { ID = newComponentID,
           Owner = userManager.ID == "0" ? null : userManager.ID ,});
        PushListToFile(filePathTC_URL, entries);
        Task_Push_Component(activeTaskID, newComponentID, "URL");
        InstantiateTaskConponent(TCG_URL, "URL" + "," + newComponentID);
    }
    public void TC_URL_Push_Label(URLComponentScript urlComponent)
    {
        var entries = PullListFromFile<TC_URLTableData>(filePathTC_URL);
        var target = entries.FirstOrDefault(t => t.ID == urlComponent.ID);
        if (target == null)
        {
            Debug.LogWarning($"⚠️ URL with ID '{urlComponent.ID}' not found.");
            return;
        }
        target.Lablel = urlComponent.LabelG.GetComponentInChildren<TMP_InputField>().text;
        PushListToFile(filePathTC_URL, entries);
        Debug.Log($"✏️ URL '{urlComponent.ID}' updated with new label '{target.Lablel}'.");
    }
    public void TC_URL_Push_URL(URLComponentScript urlComponent)
    {
        TC_URLs_Pull();
        var target = TC_URL_pull(urlComponent.ID);
        target.URL = urlComponent.URL_TMP.text;
        PushListToFile(filePathTC_URL, TC_URLJson);
        Debug.Log($"✏️ URL '{urlComponent.ID}' updated.");
    }

    /// <summary>Saves the default text/QR view of a URL component.</summary>
    public void TC_URL_Push_DisplayMode(URLComponentScript urlComponent)
    {
        var entries = PullListFromFile<TC_URLTableData>(filePathTC_URL);
        var target = entries.FirstOrDefault(t => t.ID == urlComponent.ID);
        if (target == null)
        {
            Debug.LogWarning($"⚠️ URL with ID '{urlComponent.ID}' not found.");
            return;
        }
        target.ShowAsQR = urlComponent.DefaultShowAsQR;
        PushListToFile(filePathTC_URL, entries);
        TC_URLJson = entries;
        Debug.Log($"✏️ URL '{urlComponent.ID}' default view set to {(target.ShowAsQR ? "QR" : "Text")}.");
    }





    public void TC_URL_Delete_in_Task(string urlComponentID)
    {
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var task = tasks.FirstOrDefault(t => t.ID.Trim() == activeTaskID.Trim());
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }
        task.Components?.Remove("URL" + "," + urlComponentID);

        PushListToFile(filePathTasks, tasks);
        Debug.Log($"✅ Task '{activeTaskID}' cleaned of URL component.");
    }
    // public void TC_URL_Delete0(string urlComponentID)
    // {
    //     var entries = PullListFromFile<TC_URLTableData>(filePathTC_URL);
    //     var target = entries.FirstOrDefault(t => t.ID.Trim() == urlComponentID.Trim());
    //     if (target == null)
    //     {
    //         Debug.LogWarning($"⚠️ URL component '{urlComponentID}' not found.");
    //         return;
    //     }
    //     entries.Remove(target);
    //     PushListToFile(filePathTC_URL, entries);
    //     Debug.Log($"✅ Deleted URL component '{urlComponentID}' from TC_URL.");
    // }

    public void TC_URL_Delete(string urlComponentID)
    {
        print("TC_URL_Delete");


        var task = Task_Pull(activeTaskID);

        task.Components.Remove("URL" + "," + urlComponentID);

        PushListToFile(filePathTasks, TasksJson);

        Component_Delete_Dynamic("URL", urlComponentID);
        // TC_Password_Delete_0(passwordComponentID);
    }




    #endregion
    #region Password
    [Header("Password")]

    public List<TC_PasswordTableData> TC_PasswordJson;
    public TC_PasswordTableData TC_Password_pull(string id)
    {

        return TC_PasswordJson.Find(t => t.ID == id);
    }
    public void TC_Password_Push()
    {
        PushListToFile(filePathTC_Password, TC_PasswordJson);
    }
    public void TC_Password_Pull()
    {
        TC_PasswordJson = PullListFromFile<TC_PasswordTableData>(filePathTC_Password);

    }


    public void TC_Password_Push_New(PasswordComponentScript passwordComponent)
    {
        TC_Password_Pull();
        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        passwordComponent.ID = newComponentID;
        passwordComponent.ID_TMP.text = newComponentID;



        // if (entries.Any(e => e.ID.Trim() == activeTaskID.Trim()))
        // {
        //     Debug.Log($"ℹ️ Password entry for task '{activeTaskID}' already exists.");
        //   //  return;
        // }
        TC_PasswordJson.Add(new TC_PasswordTableData 
        { ID = newComponentID, Tasks = new List<string> { activeTaskID }, 
          Owner = userManager.ID == "0" ? null : userManager.ID , }); //Created = StanderTimeStamp()});
                                                                                                                          // entries.Add(new TC_PasswordTableData {Tasks = {activeTaskID}});

        TC_Password_Push();
        Tasks_Pull();
        Task_Push_Component(activeTaskID, newComponentID, "Password");
        Task_Push_ToComplete(activeTaskID, newComponentID, "Password");
        Tasks_Push();
        InstantiateTaskConponent(TCG_Password, "Password" + "," + newComponentID);
    }

    public void TC_Password_Push_Answer(PasswordComponentScript passwordComponent)
    {
        var entries = PullListFromFile<TC_PasswordTableData>(filePathTC_Password);
        var target = entries.FirstOrDefault(t => t.ID == passwordComponent.ID);
        if (target == null)
        {
            Debug.LogWarning($"⚠️ Password with ID '{passwordComponent.ID}' not found.");
            return;
        }

        target.Answer = new List<string> { passwordComponent.AnswerG.GetComponentInChildren<TMP_InputField>().text };
        PushListToFile(filePathTC_Password, entries);
        Debug.Log($"✏️ Password '{target.ID}' updated with new answer.");
    }
    public void TC_Password_Push_AnswerList(PasswordComponentScript passwordComponent)
    {
        var entries = PullListFromFile<TC_PasswordTableData>(filePathTC_Password);
        var target = entries.FirstOrDefault(t => t.ID == passwordComponent.ID);
        if (target == null)
        {
            Debug.LogWarning($"⚠️ Password with ID '{passwordComponent.ID}' not found.");
            return;
        }

        target.Answer = passwordComponent.answerList;
        PushListToFile(filePathTC_Password, entries);
        Debug.Log($"✏️ Password '{target.ID}' updated with new answer.");
    }

    public void TC_Password_Push_capsSensitive(PasswordComponentScript passwordComponent)
    {
        var entries = PullListFromFile<TC_PasswordTableData>(filePathTC_Password);
        var target = entries.FirstOrDefault(t => t.ID == passwordComponent.ID);
        if (target == null)
        {
            Debug.LogWarning($"⚠️ Password with ID '{passwordComponent.ID}' not found.");
            return;
        }
        target.CapsSensitive = passwordComponent.capsSensitive;
        PushListToFile(filePathTC_Password, entries);
        Debug.Log($"✏️ Password '{target.ID}' updated with new capsSensitive.");
    }
    // public void TC_Password_Delete_0(string passwordComponentID)
    // {
    //     var entries = PullListFromFile<TC_PasswordTableData>(filePathTC_Password);
    //     var target = entries.FirstOrDefault(t => t.ID.Trim() == passwordComponentID.Trim());
    //     if (target == null)
    //     {
    //         Debug.LogWarning($"⚠️ Password component '{passwordComponentID}' not found.");
    //         return;
    //     }
    //     entries.Remove(target);
    //     PushListToFile(filePathTC_Password, entries);
    //     Debug.Log($"✅ Deleted Password component '{passwordComponentID}' from TC_Password.");
    // }
    public void TC_Password_Push_ContentType(PasswordComponentScript passwordComponent)
    {
        TC_Password_Pull();
        var target = TC_PasswordJson.FirstOrDefault(t => t.ID == passwordComponent.ID);
        if (target == null)
        {
            Debug.LogWarning($"⚠️ Password with ID '{passwordComponent.ID}' not found.");
            return;
        }
        target.ContentType = passwordComponent.ContentType;
        PushListToFile(filePathTC_Password, TC_PasswordJson);
        Debug.Log($"✏️ Password '{target.ID}' updated with new ContentType.");
    }


    public void TC_Password_Delete(string passwordComponentID)
    {
        print("TC_Password_Delete");


        TC_Password_Delete_in_Task(passwordComponentID);

        Component_Delete_Dynamic("Password", passwordComponentID);
        // TC_Password_Delete_0(passwordComponentID);
    }

    /// <summary>Removes a Password component from the active task's Components and ToComplete lists without deleting its data.</summary>
    public void TC_Password_Delete_in_Task(string passwordComponentID)
    {
        var task = Task_Pull(activeTaskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        string componentKey = "Password" + "," + passwordComponentID;
        task.Components?.Remove(componentKey);
        task.ToComplete?.Remove(componentKey);
        PushListToFile(filePathTasks, TasksJson);
    }
    #endregion
    #region Locks
    [Header("Locks")]

    public List<string> ActiveLockslist;

    public List<TC_LockTableData> TC_LockJson;
    public TC_LockTableData TC_Lock_pull(string id)
    {

        return TC_LockJson.Find(t => t.ID == id);
    }
    public void TC_Locks_Push()
    {
        PushListToFile(filePathTC_Lock, TC_LockJson);
    }
    public void TC_Locks_Pull()
    {
        TC_LockJson = PullListFromFile<TC_LockTableData>(filePathTC_Lock);

    }

    public void TC_Lock_Push_New(LocksComponentScript lockComponent)
    {
        TC_Locks_Pull();

        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        lockComponent.IDt.text = newComponentID;
        lockComponent.ID = newComponentID;

        TC_LockJson.Add(new TC_LockTableData {
             ID = newComponentID,
                Owner = userManager.ID == "0" ? null : userManager.ID , });//,  Created = StanderTimeStamp()
        TC_Locks_Push();
        Task_Push_Component(activeTaskID, newComponentID, "Lock");
        //  AppendToCompleteToSolve_TasksJson();
        Debug.Log($"✅ Added new Lock component with ID '{newComponentID}' for task '{activeTaskID}'.");
        InstantiateTaskConponent(TCG_Locks, "Lock" + "," + newComponentID);
    }
    public void TC_Lock_Delete(string componentID)
    {
        TC_Lock_Delete_in_Task(componentID);
        Component_Delete_Dynamic("Lock", componentID);
        // Component_Delete_Dynamic0();
    }

    /// <summary>Removes a Lock component from the active task's Components list without deleting its data.</summary>
    public void TC_Lock_Delete_in_Task(string lockComponentID)
    {
        var task = Task_Pull(activeTaskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        task.Components?.Remove("Lock" + "," + lockComponentID);
        PushListToFile(filePathTasks, TasksJson);
    }
    public void Task_Push_Locks(string taskID, List<string> newLock)
    {
        var targetTask = Task_Pull(taskID);
        if (targetTask != null)
        {
            targetTask.Locks = newLock;
            Debug.Log($"✏️ Task '{taskID}' name updated to '{newLock}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' not found.");
            return;
        }
        PushListToFile(filePathTasks, TasksJson);
    }

    public void Task_Delete_Locks(string componentID, string TaskID)
    {
        var task = Task_Pull(TaskID);

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task with ID '{TaskID}' not found. Cannot delete lock.");
            return;
        }

        if (task.Locks != null)
        {
            task.Locks.Clear();
            task.Components.Remove("Lock," + componentID);
        }

        Tasks_Push();
    }

    public List<string> Task_Pull_Locks(string taskID)
    {
        var targetTask = Task_Pull(taskID);


        return targetTask.Locks;
    }

    /// <summary>
    /// Legacy hook still wired to the Lock/Hidden "open" buttons. Loading is now done by
    /// <see cref="LocksComponentScript.PullEntries"/> (registered on the button in code), so this does nothing.
    /// </summary>
    public void Task_Pull_Locks_ActiveLockslist()
    {
    }
    public void Task_Push_Locks0()
    {
        Task_Push_Locks(activeTaskID, ActiveLockslist);
    }
    /// <summary>Legacy hook for entry fields: forwards the edit to the owning Lock/Hidden component.</summary>
    public void Task_Push_Locks0(TMP_InputField ID)
    {
        var owner = ID.GetComponentInParent<LocksComponentScript>();
        if (owner != null) owner.PushEntry(ID);
    }
    public void Clear_Locks()
    {
        Transform container = locksComponentScript.LocksContaner.transform;
        for (int i = container.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(container.GetChild(0).gameObject);
        }
    }


    /// <summary>
    /// Returns true when a task component's Locks condition list (with AND/OR) is satisfied for the given user.
    /// A list with no lock entries counts as unlocked.
    /// </summary>
    public bool TC_Locks_Test(TasksTableData task, UsersTableData user)
    {
        return EvaluateConditionList(task?.Locks, lockEntry => IsLockEntryCompleted(user, lockEntry), resultWhenEmpty: true);
    }

    /// <summary>
    /// Returns true when the user has completed the item a single lock entry points to.
    /// While re-adventuring, the completion must be newer than the previous adventure run.
    /// </summary>
    /// <param name="user">User whose completed list is checked.</param>
    /// <param name="lockEntry">Lock entry (prefix of a "Type,ID" reference).</param>
    private bool IsLockEntryCompleted(UsersTableData user, string lockEntry)
    {
        if (user?.Completed == null || string.IsNullOrWhiteSpace(lockEntry)) return false;

        // "Task,ID" / "Adventure,ID" locks match either type (adventure root tasks are saved as "Adventure");
        // other entries keep the original prefix match.
        CompletedEntry userTimeStamp = user.Completed
            .Where(t => t != null && (t.MatchesReference(lockEntry) || t.Reference.StartsWith(lockEntry)))
            .OrderByDescending(t => t.Timestamp)
            .FirstOrDefault();
        if (userTimeStamp == null) return false;

        if (PlayerPrefs.HasKey("Readventure"))
            return UserCompletedAdventureTime + 1 <= StampString2Int(userTimeStamp);

        return true;
    }

    #endregion
    #region Hidden
    /// <summary>Component type name used for Hidden entries in a task's Components list.</summary>
    public const string HiddenComponentTypeName = "Hidden";
    /// <summary>Component type name used for Lock entries in a task's Components list.</summary>
    public const string LockComponentTypeName = "Lock";
    /// <summary>PlayerPrefs key that is set while the app is in edit mode.</summary>
    private const string EditingPrefKey = "editing";
    /// <summary>User ID used for signed-out guests.</summary>
    private const string GuestUserID = "0";

    /// <summary>Editor permission granted by the active adventure (owner, editor or admin). Used only for tasks that have no Owner.</summary>
    private bool adventureEditorPermission;

    /// <summary>Returns true when the current user may edit the task: its owner, an admin (DevMode), or—for legacy tasks without an Owner—anyone allowed to edit the active adventure.</summary>
    /// <param name="task">Task to check.</param>
    public bool Task_Can_Edit(TasksTableData task)
    {
        if (task == null) return false;
        if (userManager.DevMode) return true;
        if (userManager.ID == GuestUserID) return false;
        if (string.IsNullOrWhiteSpace(task.Owner)) return adventureEditorPermission;
        return task.Owner == userManager.ID;
    }

    /// <summary>Enables editing on the Task Page only for users allowed to edit the task; otherwise forces edit mode off and hides the edit icons.</summary>
    /// <param name="task">Task being opened.</param>
    private void Task_Apply_Edit_Permission(TasksTableData task)
    {
        bool canEdit = Task_Can_Edit(task);
        userManager.EditorMode = canEdit;
        if (!canEdit)
        {
            PlayerPrefs.DeleteKey(EditingPrefKey);
        }
        pageManager.RefreshTaskPageIconMenu();
    }

    /// <summary>Returns the Locks or Hidden condition list of a task (may be null).</summary>
    /// <param name="taskID">Task to read.</param>
    /// <param name="listKind">Which condition list to read.</param>
    public List<string> Task_Pull_ConditionList(string taskID, ConditionListKind listKind)
    {
        var task = Task_Pull(taskID);
        if (task == null) return null;
        return listKind == ConditionListKind.Hidden ? task.Hidden : task.Locks;
    }

    /// <summary>Replaces the Locks or Hidden condition list of a task and saves the tasks file.</summary>
    /// <param name="taskID">Task to update.</param>
    /// <param name="listKind">Which condition list to write.</param>
    /// <param name="entries">New entries (condition entries and AND/OR tokens).</param>
    public void Task_Push_ConditionList(string taskID, ConditionListKind listKind, List<string> entries)
    {
        var task = Task_Pull(taskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskID}' not found.");
            return;
        }

        var copy = entries != null ? new List<string>(entries) : null;
        if (listKind == ConditionListKind.Hidden) task.Hidden = copy;
        else task.Locks = copy;

        PushListToFile(filePathTasks, TasksJson);
    }

    /// <summary>Adds a new Hidden component to the active task.</summary>
    /// <param name="hiddenComponent">Hidden component template (used for the ID label).</param>
    public void TC_Hidden_Push_New(LocksComponentScript hiddenComponent)
    {
        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        hiddenComponent.IDt.text = newComponentID;
        hiddenComponent.ID = newComponentID;

        Task_Push_Component(activeTaskID, newComponentID, HiddenComponentTypeName);
        Debug.Log($"✅ Added new Hidden component with ID '{newComponentID}' for task '{activeTaskID}'.");
        InstantiateTaskConponent(TCG_Hidden, HiddenComponentTypeName + "," + newComponentID);
    }

    /// <summary>Deletes a Hidden component: removes it from the active task and clears the task's Hidden list.</summary>
    public void TC_Hidden_Delete(string componentID)
    {
        var task = Task_Pull(activeTaskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found. Cannot delete Hidden component.");
            return;
        }

        task.Hidden?.Clear();
        task.Components?.Remove(HiddenComponentTypeName + "," + componentID);
        Tasks_Push();
    }

    /// <summary>Removes a Hidden component from the active task's Components list without clearing its conditions.</summary>
    public void TC_Hidden_Delete_in_Task(string componentID)
    {
        var task = Task_Pull(activeTaskID);
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        task.Components?.Remove(HiddenComponentTypeName + "," + componentID);
        PushListToFile(filePathTasks, TasksJson);
    }

    /// <summary>
    /// Returns true when a sub-task should be hidden: its Hidden conditions are not met yet.
    /// Hidden tasks are always shown in edit mode so they can still be edited.
    /// </summary>
    public bool TC_Hidden_Test(TasksTableData task, UsersTableData user)
    {
        if (task?.Hidden == null) return false;
        return !EvaluateConditionList(task.Hidden, entry => IsLockEntryCompleted(user, entry), resultWhenEmpty: true);
    }

    /// <summary>
    /// Returns true when an adventure-level task should be hidden: its Hidden conditions are not met yet.
    /// Uses the same entry format as adventure-level Locks.
    /// </summary>
    public bool IsAdventureTaskHidden(TasksTableData task)
    {
        if (task?.Hidden == null) return false;
        return !CheckToLocksedTask(task.Hidden);
    }

    /// <summary>Spawned task objects whose Hidden conditions are not met yet.</summary>
    private readonly List<GameObject> conditionHiddenTaskObjects = new List<GameObject>();

    /// <summary>True while the app is in edit mode.</summary>
    private static bool IsEditMode => PlayerPrefs.HasKey(EditingPrefKey);

    /// <summary>
    /// Tracks a task object whose Hidden conditions are not met and applies its visibility:
    /// hidden in play mode, visible in edit mode.
    /// </summary>
    /// <param name="taskObject">Spawned task GameObject.</param>
    public void RegisterConditionHiddenTask(GameObject taskObject)
    {
        if (taskObject == null) return;
        if (!conditionHiddenTaskObjects.Contains(taskObject)) conditionHiddenTaskObjects.Add(taskObject);
        taskObject.SetActive(IsEditMode);
    }

    /// <summary>Re-applies visibility to every tracked hidden task based on the current edit mode.</summary>
    public void RefreshConditionHiddenTasks()
    {
        conditionHiddenTaskObjects.RemoveAll(taskObject => taskObject == null);
        bool showHiddenTasks = IsEditMode;
        foreach (var taskObject in conditionHiddenTaskObjects)
            taskObject.SetActive(showHiddenTasks);
    }

    private void OnEnable()
    {
        TogglePrefs.PrefChanged += HandlePrefChanged;
    }

    private void OnDisable()
    {
        TogglePrefs.PrefChanged -= HandlePrefChanged;
    }

    /// <summary>Shows or re-hides hidden tasks when edit mode is toggled.</summary>
    private void HandlePrefChanged(string prefKey, bool isOn)
    {
        if (prefKey == EditingPrefKey) RefreshConditionHiddenTasks();
    }






    #endregion
    #region TextBox
    [Header("TextBox")]
    public List<TC_TextBoxTableData> TC_TextBoxJson;
    public TC_TextBoxTableData TC_TextBox_pull(string id)
    {

        return TC_TextBoxJson.Find(t => t.ID == id);
    }
    public void TC_TextBoxs_Push()
    {
        PushListToFile(filePathTC_TextBox, TC_TextBoxJson);
    }
    public void TC_TextBoxs_Pull()
    {
        TC_TextBoxJson = PullListFromFile<TC_TextBoxTableData>(filePathTC_TextBox);

    }

    public void TC_TextBox_Push_New(TextBoxComponentScript textBoxComponent)
    {

        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        textBoxComponent.ID = newComponentID;
        textBoxComponent.ID_TMP.text = newComponentID;

        TC_TextBoxs_Pull();

        TC_TextBoxJson.Add(new TC_TextBoxTableData { 
            ID = newComponentID,
              Owner = userManager.ID == "0" ? null : userManager.ID , });//,  Created = StanderTimeStamp() 
        TC_TextBoxs_Push();
        Task_Push_Component(activeTaskID, newComponentID, "TextBox");
        InstantiateTaskConponent(TCG_TextBox, "TextBox" + "," + newComponentID);
    }

    public void TC_TextBox_Push_Text(TextBoxComponentScript textBoxComponent)
    {
        var entries = PullListFromFile<TC_TextBoxTableData>(filePathTC_TextBox);
        var target = entries.FirstOrDefault(t => t.ID == textBoxComponent.ID);

        if (target == null)
        {
            Debug.LogWarning($"⚠️ TextBox with ID '{textBoxComponent.ID}' not found.");
            return;
        }

        target.Text = textBoxComponent.text.text;
        PushListToFile(filePathTC_TextBox, entries);
        Debug.Log($"✏️ TextBox '{textBoxComponent.ID}' text updated.");
    }

    public void TC_TextBox_Push_Size(TextBoxComponentScript textBoxComponent)
    {
        var entries = PullListFromFile<TC_TextBoxTableData>(filePathTC_TextBox);
        var target = entries.FirstOrDefault(t => t.ID == textBoxComponent.ID);

        if (target == null)
        {
            Debug.LogWarning($"⚠️ TextBox with ID '{textBoxComponent.ID}' not found.");
            return;
        }

        target.Size = textBoxComponent.slider.value;
        PushListToFile(filePathTC_TextBox, entries);
        Debug.Log($"✏️ TextBox '{textBoxComponent.ID}' text updated.");
    }

    public void TC_TextBox_Delete_in_Task(string textBoxComponentID)
    {
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var task = tasks.FirstOrDefault(t => t.ID.Trim() == activeTaskID.Trim());

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        task.Components?.Remove("TextBox" + "," + textBoxComponentID);

        PushListToFile(filePathTasks, tasks);
        Debug.Log($"✅ Task '{activeTaskID}' cleaned of TextBox component.");
    }

    public void TC_TextBox_Delete(string textBoxComponentID)
    {
        var entries = PullListFromFile<TC_TextBoxTableData>(filePathTC_TextBox);
        var target = entries.FirstOrDefault(t => t.ID.Trim() == textBoxComponentID.Trim());

        if (target == null)
        {
            Debug.LogWarning($"⚠️ TextBox component '{textBoxComponentID}' not found.");
            return;
        }

        entries.Remove(target);
        PushListToFile(filePathTC_TextBox, entries);
        Debug.Log($"✅ Deleted TextBox component '{textBoxComponentID}' from TC_TextBox.");
    }



    #endregion
    #region Image
    [Header("Image")]
    public List<TC_ImageTableData> TC_ImageJson;

    public TC_ImageTableData TC_Image_Pull(string id)
    {
        return TC_ImageJson.Find(t => t.ID == id);
    }

    public void TC_Image_Push()
    {
        PushListToFile(filePathTC_Image, TC_ImageJson);
    }

    public void TC_Images_Pull()
    {
        TC_ImageJson = PullListFromFile<TC_ImageTableData>(filePathTC_Image);
    }

    public void TC_Image_Push_New(ImageComponentScript imageComponent)
    {

        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        imageComponent.ID = newComponentID;
        imageComponent.ID_TMP.text = newComponentID;

        var entries = PullListFromFile<TC_ImageTableData>(filePathTC_Image);

        // ✅ CORRECT - checking if the new component ID already exists
        if (entries.Any(e => e.ID.Trim() == newComponentID.Trim()))
        {
            Debug.Log($"ℹ️ Image component with ID '{newComponentID}' already exists.");
            return;
        }


        entries.Add(new TC_ImageTableData
        {
            ID = newComponentID,
            Owner = userManager.ID == "0" ? null : userManager.ID ,
            // Created = StanderTimeStamp()
        });


        PushListToFile(filePathTC_Image, entries);
        Task_Push_Component(activeTaskID, newComponentID, "Image");
        InstantiateTaskConponent(TCG_Image, "Image" + "," + newComponentID);


    }



    public void TC_Image_change_type(string type)
    {
        imageComponentScript = (ImageComponentScript)taskComponentScript._inTaskComponent;
        imageComponentScript.type = type;
        imageComponentScript.typechange();

    }

    public void TC_Image_ToComplete_PhotoFind()
    {
        imageComponentScript.AddToCompleteList();
        print("TC_Image_ToComplete_PhotoFind()");

    }






    public void TC_Image_Push_ImageID(ImageComponentScript imageComponent)
    {
        TC_Images_Pull();
        var targetImage = TC_Image_Pull(imageComponent.ID);
        targetImage.ImageID = imageComponent.ImageID.text;


        TC_Image_Push();

    }
    public void TC_Image_Push_type(ImageComponentScript imageComponent)
    {
        TC_Images_Pull();
        var targetImage = TC_Image_Pull(imageComponent.ID);
        targetImage.Type = imageComponent.type;


        TC_Image_Push();

    }

    public void TC_Image_Push_Image(ImageComponentScript imageComponent)
    {
        TC_Images_Pull();
        var target = TC_Image_Pull(imageComponent.ID);

        target.ImageID = imageComponent.ImageIDG
             .GetComponent<TMP_InputField>().text;
        target.ID = imageComponent.editBar
      .GetComponent<TMP_InputField>().text;

        PushListToFile(filePathTC_Image, TC_ImageJson);
        Debug.Log($"✏️ Image '{imageComponent.ID}' updated.");
    }

    public void TC_Image_Delete_in_Task(string imageComponentID)
    {
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var task = tasks.FirstOrDefault(t => t.ID.Trim() == activeTaskID.Trim());

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        task.Components?.Remove("Image" + "," + imageComponentID);
        PushListToFile(filePathTasks, tasks);

        Debug.Log($"✅ Task '{activeTaskID}' cleaned of Image component.");
    }

    public void TC_Image_Delete(string imageComponentID)
    {
        print("TC_Image_Delete");

        var task = Task_Pull(activeTaskID);
        task.Components.Remove("Image" + "," + imageComponentID);

        PushListToFile(filePathTasks, TasksJson);

        Component_Delete_Dynamic("Image", imageComponentID);
    }




    public void Image_Delete()
    {
        string imagePath = Path.Combine(filePathImages, userManager.ID + ".png");

        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
            Debug.Log($"🗑️ Local profile image deleted: {imagePath}");
        }
        else
        {
            Debug.LogWarning($"⚠️ No local profile image found at: {imagePath}");
        }
    }





    #endregion
    #region DragNDrop
    [Header("DragNDrop")]
    public List<TC_DragNDropTableData> TC_DragNDropJson;

    public TC_DragNDropTableData TC_DragNDrop_Pull(string id)
    {
        return TC_DragNDropJson.Find(t => t.ID == id);
    }

    PinControler PinControler;
    public void TC_DragNDrop_Push()
    {
        PushListToFile(filePathTC_DragNDrop, TC_DragNDropJson);
    }

    public void TC_DragNDrops_Pull()
    {
        TC_DragNDropJson = PullListFromFile<TC_DragNDropTableData>(filePathTC_DragNDrop);
    }

    public void TC_DragNDrop_Push_New(DragNDropComponentScript dragNDropComponent)
    {
        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        dragNDropComponent.ID = newComponentID;
        dragNDropComponent.ID_TMP.text = newComponentID;

        TC_Images_Pull();

        // Check if the new component ID already exists
        if (TC_DragNDropJson.Any(e => e.ID.Trim() == newComponentID.Trim()))
        {
            Debug.Log($"ℹ️ DragNDrop component with ID '{newComponentID}' already exists.");
            return;
        }

        TC_DragNDropJson.Add(new TC_DragNDropTableData
        {
            ID = newComponentID,
            Owner = userManager.ID == "0" ? null : userManager.ID ,
          //  PinIDs = new List<string>(),
          //  PinImageIDs = new List<string>(),
           // Precisions = new List<string>(),
          //  Locks = new List<string>(),
          //  X = new List<float> { 0f },
          //  Y = new List<float> { 0f },
            // Created = StanderTimeStamp()
        });

        PushListToFile(filePathTC_DragNDrop, TC_DragNDropJson);
        Task_Push_Component(activeTaskID, newComponentID, "DragNDrop");
        Task_Push_ToComplete(activeTaskID, newComponentID, "DragNDrop");
        InstantiateTaskConponent(TCG_DragNDrop, "DragNDrop" + "," + newComponentID);
    }


    public void TC_DragNDrop_ToComplete()
    {
        dragNDropComponentScript.AddToCompleteList();
        print("TC_DragNDrop_ToComplete");
    }

    public void TC_DragNDrop_Push_ImageID(DragNDropComponentScript dragNDropComponent)
    {
        TC_DragNDrops_Pull();

        var targetDragNDrop = TC_DragNDrop_Pull(dragNDropComponent.ID);

        targetDragNDrop.BoardImageID = dragNDropComponent.BoardImageID.text;

        TC_DragNDrop_Push();
    }

    // public void TC_DragNDrop_Push_Point(DragNDropComponentScript dragNDropComponent)
    // {
    //     TC_DragNDrops_Pull();

    //     var targetDragNDrop = TC_DragNDrop_Pull(dragNDropComponent.ID);

    //     targetDragNDrop.Type = dragNDropComponent.type;

    //     TC_DragNDrop_Push();
    // }

    public void TC_DragNDrop_Push_Image(DragNDropComponentScript dragNDropComponent)
    {
        TC_DragNDrops_Pull();

        var target = TC_DragNDrop_Pull(dragNDropComponent.ID);

        target.BoardImageID = dragNDropComponent.ImageIDG
            .GetComponent<TMP_InputField>().text;

        target.ID = dragNDropComponent.editBar
            .GetComponent<TMP_InputField>().text;

        PushListToFile(filePathTC_DragNDrop, TC_DragNDropJson);

        Debug.Log($"✏️ DragNDrop '{dragNDropComponent.ID}' updated.");
    }

    // Saves the current anchored position of the DragNDropComponentScript's
    // Board RectTransform to the DragNDrop JSON so it can be restored later.
    public void TC_DragNDrop_Push_Position()
    {
        PinControler.placepoint();
    }




    public void TC_DragNDrop_Delete_in_Task(string dragNDropComponentID)
    {
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var task = tasks.FirstOrDefault(t => t.ID.Trim() == activeTaskID.Trim());

        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }

        task.Components?.Remove("DragNDrop" + "," + dragNDropComponentID);

        PushListToFile(filePathTasks, tasks);

        Debug.Log($"✅ Task '{activeTaskID}' cleaned of DragNDrop component.");
    }

    public void TC_DragNDrop_Delete(string dragNDropComponentID)
    {
        print("DragNDrop_Delete");

        var task = Task_Pull(activeTaskID);

        task.Components.Remove("DragNDrop" + "," + dragNDropComponentID);

        PushListToFile(filePathTasks, TasksJson);

        Component_Delete_Dynamic("DragNDrop", dragNDropComponentID);
    }

    public void DragNDrop_Delete()
    {
        string imagePath = Path.Combine(filePathImages, userManager.ID + ".png");

        if (File.Exists(imagePath))
        {
            File.Delete(imagePath);
            Debug.Log($"🗑️ Local profile image deleted: {imagePath}");
        }
        else
        {
            Debug.LogWarning($"⚠️ No local profile image found at: {imagePath}");
        }
    }

    #endregion
    #region NFC
    [Header("NFC")]
    public List<TC_NFCTableData> TC_NFCJson;
    public TC_NFCTableData TC_NFC_pull(string id)
    {

        return TC_NFCJson.Find(t => t.ID == id);
    }
    public void TC_NFC_Push()
    {
        PushListToFile(filePathTC_NFC, TC_NFCJson);
    }
    public void TC_NFCs_Pull()
    {
        TC_NFCJson = PullListFromFile<TC_NFCTableData>(filePathTC_NFC);

    }

    public void TC_NFC_Push_New(NFCComponentScript NFCComponent)
    {

        string newComponentID = StanderTimeStamp().ToString();//IDGenerator
        NFCComponent.ID = newComponentID;
        NFCComponent.ID_TMP.text = newComponentID;
        var entries = PullListFromFile<TC_NFCTableData>(filePathTC_NFC);
        // ✅ CORRECT - checking if the new component ID already exists
        if (entries.Any(e => e.ID.Trim() == newComponentID.Trim()))
        {
            Debug.Log($"ℹ️ Image component with ID '{newComponentID}' already exists.");
            return;
        }

        entries.Add(new TC_NFCTableData { ID = newComponentID,
           Owner = userManager.ID == "0" ? null : userManager.ID , });
        PushListToFile(filePathTC_NFC, entries);
        Task_Push_Component(activeTaskID, newComponentID, "NFC");
        InstantiateTaskConponent(TCG_NFC, "NFC" + "," + newComponentID);
    }

    public void TC_NFC_Push_NFC(NFCComponentScript NFCComponent)
    {
        TC_NFCs_Pull();
        var target = TC_NFC_pull(NFCComponent.ID);
        // target.NFC = NFCComponent.NFC_TMP.text;
        PushListToFile(filePathTC_NFC, TC_NFCJson);
        Debug.Log($"✏️ NFC '{NFCComponent.ID}' updated.");
    }


    public void TC_NFC_ToComplete()
    {
        dragNDropComponentScript.AddToCompleteList();
        print("TC_NFC_ToComplete");
    }



    public void TC_NFC_Delete_in_Task(string NFCComponentID)
    {
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var task = tasks.FirstOrDefault(t => t.ID.Trim() == activeTaskID.Trim());
        if (task == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' not found.");
            return;
        }
        task.Components?.Remove("NFC" + "," + NFCComponentID);

        PushListToFile(filePathTasks, tasks);
        Debug.Log($"✅ Task '{activeTaskID}' cleaned of NFC component.");
    }
    // public void TC_NFC_Delete0(string NFCComponentID)
    // {
    //     var entries = PullListFromFile<TC_NFCTableData>(filePathTC_NFC);
    //     var target = entries.FirstOrDefault(t => t.ID.Trim() == NFCComponentID.Trim());
    //     if (target == null)
    //     {
    //         Debug.LogWarning($"⚠️ NFC component '{NFCComponentID}' not found.");
    //         return;
    //     }
    //     entries.Remove(target);
    //     PushListToFile(filePathTC_NFC, entries);
    //     Debug.Log($"✅ Deleted NFC component '{NFCComponentID}' from TC_NFC.");
    // }

    public void TC_NFC_Delete(string NFCComponentID)
    {
        print("TC_NFC_Delete");


        var task = Task_Pull(activeTaskID);

        task.Components.Remove("NFC" + "," + NFCComponentID);

        PushListToFile(filePathTasks, TasksJson);

        Component_Delete_Dynamic("NFC", NFCComponentID);
        // TC_Password_Delete_0(passwordComponentID);
    }




    #endregion



    #region Example
    #endregion
    #endregion
    #region other


    public long StanderTimeStamp()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        //return DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.ffffff+00:00");
    }


    public void SafeWriteAllText(string filePath, string content)
    {
        File.WriteAllText(filePath, content);

#if UNITY_WEBGL && !UNITY_EDITOR
    RequestFilesystemSync();
#endif
    }

#if UNITY_WEBGL && !UNITY_EDITOR
    private Coroutine _syncCoroutine;

    /// <summary>Debounces FS.syncfs calls so only one fires after all rapid writes complete.</summary>
    private void RequestFilesystemSync()
    {
        if (_syncCoroutine != null)
            StopCoroutine(_syncCoroutine);
        _syncCoroutine = StartCoroutine(SyncFilesystemDelayed());
    }

    private System.Collections.IEnumerator SyncFilesystemDelayed()
    {
        yield return new UnityEngine.WaitForSeconds(0.5f);
        WebGLFileSystemSync.Sync();
        _syncCoroutine = null;
    }
#endif







    public Transform ToCompletContaner;
    public TMP_InputField ToCompletTask;
    public List<string> ActiveAdventureToCompletelist;
    public int UserCompletedAdventureTime;
    public void ToComplete_Clear_Contaner()
    {
        for (int i = ToCompletContaner.childCount - 1; i >= 0; i--)
        {
            DestroyImmediate(ToCompletContaner.GetChild(0).gameObject);
        }
    }
    public void Adventure_Pull_Tasks_ToComplete()
    {
        var targetAdventure = Adventure_Pull(activeAdventureID);
        ActiveAdventureToCompletelist = targetAdventure.ToComplete;
        if (ActiveAdventureToCompletelist != null)
        {
            ToComplete_Clear_Contaner();
            foreach (string s in ActiveAdventureToCompletelist)
            {
                ToCompletTask.text = s;
                GameObject go = Instantiate(ToCompletTask.gameObject, ToCompletContaner);
                go.name = s;
            }
        }
    }
    public void ToComplete_Replace_Task(TMP_InputField ID)
    {
        Transform parent = ID.transform.parent;
        ActiveAdventureToCompletelist[ID.transform.GetSiblingIndex()] = ID.text;
        Adventure_Push_ToComplete(activeAdventureID, ActiveAdventureToCompletelist);
    }
    public void ToComplete_Delete_Task(GameObject g)
    {
        Transform parent = g.transform.parent;
        Destroy(g);
        ActiveAdventureToCompletelist.RemoveAt(g.transform.GetSiblingIndex());
        Adventure_Push_ToComplete(activeAdventureID, ActiveAdventureToCompletelist);
    }
    public void ToComplete_Add_Task()
    {
        if (ActiveAdventureToCompletelist == null)
        {
            ActiveAdventureToCompletelist = new List<string>();
        }
        string filler = "-ID-";
        GameObject go = Instantiate(ToCompletTask.gameObject, ToCompletContaner);
        go.name = filler;
        ActiveAdventureToCompletelist.Add(filler);
        Adventure_Push_ToComplete(activeAdventureID, ActiveAdventureToCompletelist);
    }
    public void Adventure_Push_ToComplete(string AdventureID, List<string> newToCompletelist)
    {

        var targetAdventure = Adventure_Pull(AdventureID);
        if (targetAdventure != null)
        {
            targetAdventure.ToComplete = newToCompletelist;
            Debug.Log($"✏️ AdventureID '{AdventureID}' name updated to '{newToCompletelist}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{AdventureID}' not found.");
            return;
        }
        PushListToFile(filePathAdventures, AdventuresJson);
    }
    public void Component_Delete_Dynamic(string component, string componentID)
    {
        switch (component)
        {
            case "Task":

                //  TC_TextBox_Delete(componentID);
                //  Component_Delete_Dynamic0<TasksTableData>(component, componentID);
                break;

            case "URL":
                Component_Delete_Dynamic0<TC_URLTableData>(component, componentID);
                break;
            case "Password":
                Component_Delete_Dynamic0<TC_PasswordTableData>(component, componentID);
                break;
            case "TextBox":
                //  TC_TextBox_Delete(componentID);
                Component_Delete_Dynamic0<TC_TextBoxTableData>(component, componentID);
                break;
            case "Lock":
                Task_Delete_Locks(componentID, activeTaskID);
                Component_Delete_Dynamic0<TC_LockTableData>(component, componentID);
                break;
            case HiddenComponentTypeName:
                TC_Hidden_Delete(componentID);
                break;
            case "Image":
                TC_Images_Pull();
                var targetImage = TC_Image_Pull(componentID);

                if (targetImage != null && !string.IsNullOrEmpty(targetImage.ImageID))
                {
                    string path = Path.Combine(filePathImages, targetImage.ImageID + ".png");
                    if (File.Exists(path))
                    {
                        File.Delete(path);
                    }
                    Component_Delete_Dynamic0<TC_ImageTableData>(component, componentID);
                }
                else
                {
                    Debug.LogWarning($"⚠️ Image component '{componentID}' not found or has no ImageID, skipping file delete");
                    Component_Delete_Dynamic0<TC_ImageTableData>(component, componentID);
                }
                break;
            case "DragNDrop":
                //  TC_Images_Pull();
                // var targetImage = TC_Image_Pull(componentID);

                // if (targetImage != null && !string.IsNullOrEmpty(targetImage.ImageID))
                // {
                //     string path = Path.Combine(filePathImages, targetImage.ImageID+".png");
                //     if (File.Exists(path))
                //     {
                //         File.Delete(path);
                //     }
                //     Component_Delete_Dynamic0<TC_ImageTableData>(component, componentID);
                // }
                // else
                // {
                Debug.LogWarning($"⚠️ Image component '{componentID}' not found or has no ImageID, skipping file delete");
                Component_Delete_Dynamic0<TC_DragNDropTableData>(component, componentID);
                // }
                break;

            // ✅ Add more component types here as you define them
            default:
                Debug.LogError($"❌ Unknown component type: {component}");
                break;
        }
    }





    public void Component_Delete_Dynamic0<T>(string component, string componentID) where T : IHasID
    {
        string filePath = Path.Combine(filePathTasksComponents, $"{component + "s"}.json");
        if (!File.Exists(filePath))
        {
            Debug.LogError($"❌ {component}.json not found at: {filePath}");
            return;
        }
        string jsonContent = File.ReadAllText(filePath);
        List<T> entries;
        try
        {
            entries = JsonConvert.DeserializeObject<List<T>>(jsonContent) ?? new List<T>();
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Failed to parse TC_{component}.json: {ex.Message}");
            return;
        }
        var entry = entries.FirstOrDefault(e => (e as IHasID)?.ID == componentID);
        if (entry == null)
        {
            Debug.LogWarning($"⚠️ No entry found in TC_{component}.json with ID: {componentID}");
            return;
        }
        Debug.Log($"🗑️ Removing {component} entry with ID {componentID}");
        // Remove entry
        entries.Remove(entry);
        if (entries.Count == 0)
        {
            try
            {
                File.Delete(filePath);
                Debug.Log($"🧹 TC_{component}.json deleted because it became empty.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ Failed to delete empty TC_{component}.json: {ex.Message}");
            }
        }
        else
        {
            try
            {
                var settings = new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Ignore,
                    Formatting = Formatting.Indented
                };
                string updatedJson = JsonConvert.SerializeObject(entries, settings);
                SafeWriteAllText(filePath, updatedJson);
                Debug.Log($"✅ Entry with ID {componentID} removed from TC_{component}.json.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"❌ Failed to write updated TC_{component}.json: {ex.Message}");
            }
        }
    }
    // Pull JSON file into a strongly-typed list
    public List<T> PullListFromFile<T>(string filePath)
    {
        if (!File.Exists(filePath))
            return new List<T>();
        string json = File.ReadAllText(filePath);
        var list = JsonConvert.DeserializeObject<List<T>>(json) ?? new List<T>();
        // 🔹 Filter rules:
        // - Remove null
        // - Remove empty string
        // - Remove empty objects (like {}) if it's a class
        // - Remove empty collections (Count == 0)
        list = list
            .Where(e =>
            {
                if (e == null) return false;
                // If T is string, remove empty/whitespace
                if (e is string s && string.IsNullOrWhiteSpace(s))
                    return false;
                // If T is a collection, remove if empty
                if (e is System.Collections.ICollection col && col.Count == 0)
                    return false;
                // If T is a class, check if all properties are default/empty
                if (!(e is ValueType)) // only for reference types
                {
                    var props = e.GetType().GetProperties();
                    bool allDefault = props.All(p =>
                    {
                        var val = p.GetValue(e);
                        if (val == null) return true;
                        if (val is string str && string.IsNullOrWhiteSpace(str)) return true;
                        if (val is System.Collections.ICollection c && c.Count == 0) return true;
                        return false;
                    });
                    if (allDefault) return false;
                }
                return true;
            })
            .ToList();
        return list;
    }
    // Push list back into JSON file
    public void PushListToFile<T>(string filePath, List<T> list)
    {
        // Remove null entries
        list = list.Where(e => e != null).ToList();
        foreach (var item in list)
        {
            var props = item.GetType().GetProperties();
            foreach (var prop in props)
            {
                if (prop.PropertyType == typeof(string))
                {
                    string value = (string)prop.GetValue(item);
                    if (string.IsNullOrWhiteSpace(value))
                        prop.SetValue(item, null); // mark empty strings as null
                }
                else if (typeof(System.Collections.IEnumerable).IsAssignableFrom(prop.PropertyType) && prop.PropertyType != typeof(string))
                {
                    var enumerable = prop.GetValue(item) as System.Collections.IEnumerable;
                    if (enumerable != null && !enumerable.Cast<object>().Any())
                        prop.SetValue(item, null); // mark empty arrays as null
                }
            }
        }
        // If list is empty after cleaning → delete the file and return
        if (list.Count == 0)
        {
            if (File.Exists(filePath))
                File.Delete(filePath);
            Debug.Log($"🗑️ Deleted empty file: {filePath}");
            return;
        }
        var settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented
        };
        string directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
        {
            Directory.CreateDirectory(directory);
            Debug.Log($"📁 Created missing directory: {directory}");
        }

        string updatedJson = JsonConvert.SerializeObject(list, settings);
        SafeWriteAllText(filePath, updatedJson);

    }


    public void SetActiveAdventureID(AdventureScript adventureScript)
    {

        currentAdventureScript = adventureScript;
        activeAdventureID = currentAdventureScript.ID;

    }


    public void TaskComponents_Pull_ID_Type(string targetID)
    {
        print("ppppppppp"+targetID);
        Tasks_Pull();
        var user = User_pull(userManager.ID);

        ClearTaskComponents();
        if (!File.Exists(filePathTasks))
        {
            Debug.LogError($"File not found at: {filePathTasks}");
            return;
        }
        var task = Task_Pull(targetID);
        if (task == null)
        {
            Debug.LogWarning($"No task found with ID: {targetID}");
            return;
        }
           activeTaskID = targetID;
        Task_Apply_Edit_Permission(task);
        pageManager.taskHeader.text = task.Name;
       pageManager.taskIDHeader.text = targetID;               
        // print(task.ToComplete);
        // if (task.ToComplete != null)
        // {

        //     foreach (var component in task.ToComplete)
        //     {

        //         //  print(component);


        //     }

        //     // if (task.ToComplete.Contains("Solve"))
        //     // {
        //     //     Debug.Log("solve to complete.");
        //     // }
        // }
        // else
        // {
        //     Debug.Log("Nothing to complete.");
        //     // Completion is read from the saved user data instead of the task card, because the
        //     // card lives on the retired Task Menu Page and may never exist or already be destroyed.
        //     if (!HasCompletedTask(task.ID, NoRequiredCompletionTime))
        //     {



        //         User_completed_Push("Task", task.ID);

        //     }
        // }



        if (task.Components != null)
        {

            foreach (string component in task.Components)
            {

                string[] parts = component.Split(',');
                // string id = task.ComponentIDs[i] ?? "null";
                // string comp = task.Components[i] ?? "null";
                Debug.Log(component);
                TaskComponent_pull(parts[0], parts[1]);

            }
        }

        if (PlayerPrefs.HasKey("editing"))
        {
            taskComponentManager.EditOn();
        }
        else
        {
            taskComponentManager.EditOFF();
        }

        // else
        // {
        //     Debug.Log("No components or IDs found.");
        // }

        //    CheckHasCompletedTask(targetID);

        CompletedEntry userTimeStamp = FindTaskCompletion(user, targetID);
        if (userTimeStamp == null)
        {

            Task_check_Push(task, targetID);
        }
        else
        {

            if (PlayerPrefs.HasKey("Readventure"))
            {
                if (IsActiveAdventureRootTask(targetID))
                {




                    Task_check_Push(task, targetID);
                }
                else
                {
                    int userTimeStampInt = StampString2Int(userTimeStamp);

                    if (UserCompletedAdventureTime + 1 > userTimeStampInt)
                    {
                        Task_check_Push(task, targetID);
                    }

                }

            }

        }












    }



    public void Task_check_Push(TasksTableData task, string id)
    {
        if (Task_Check_Complete(task))
        {
            User_completed_Push("Task", id);
        }
    }



 
 public void TaskComponent_Pull(TMP_InputField component)
    {
         string[] parts = component.text.Split(',');
                Debug.Log(component.text);
                TaskComponent_pull(parts[0], parts[1]);
              
               Task_Push_Component(activeTaskID, parts[1],parts[0]);
        if (PlayerPrefs.HasKey("editing"))
        {
            taskComponentManager.EditOn();
        }
        else
        {
            taskComponentManager.EditOFF();
        }
                
    }
    

    public void TaskComponent_pull(string comp, string id)
    {
        Tasks_Pull();
        Users_pull();
        var user = User_pull(userManager.ID);
        switch (comp)
        {
            case "Image":
                var ImageData = Dynamic_Pull_Json<TC_ImageTableData>("Images.json", id);
                if (ImageData != null)
                {
                    GameObject G = Instantiate(TCG_Image, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    imageComponentScript = taskComponentScript.ComponentG.GetComponent<ImageComponentScript>();
                    imageComponentScript.ImageID.text = ImageData.ImageID;
                    imageComponentScript.ID_TMP.text = ImageData.Type+","+id;
                    imageComponentScript.ID = ImageData.ID;
                    nativeGalleryManager.Pull_ImageToUI(ImageData.ImageID, imageComponentScript.image);
                    imageComponentScript.type = ImageData.Type;

                    G.GetComponent<DraggableLayoutGroup>().enabled = false;
                    imageComponentScript.typechange();

                    if (imageComponentScript.type == "PhotoFind")
                    {
                        print("ads");



                        CompletedEntry stamp = user?.Completed?
                            .FirstOrDefault(component => component != null && component.Matches(CompletedEntry.PhotoFindType, id));



                        if (stamp != null)
                        {
                            if (PlayerPrefs.HasKey("Readventure"))
                            {
                                if (UserCompletedAdventureTime + 1 > StampString2Int(stamp))
                                {

                                }
                                else
                                {
                                    imageComponentScript.completeImage.SetActive(true);
                                }
                            }
                            else
                            {
                                imageComponentScript.completeImage.SetActive(true);
                            }

                        }












                    }


                }


                break;
            case "URL":
                var urlData = Dynamic_Pull_Json<TC_URLTableData>("URLs.json", id);
                if (urlData != null)
                {
                    GameObject G = Instantiate(TCG_URL, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    uRLComponentScript = taskComponentScript.ComponentG.GetComponent<URLComponentScript>();
                    uRLComponentScript.Label_TMP.text = urlData.Lablel;
                    uRLComponentScript.URL_TMP.text = urlData.URL;
                    uRLComponentScript.ID_TMP.text = G.name;;
                    uRLComponentScript.ID = urlData.ID;
                    uRLComponentScript.InitializeDisplay(urlData.ShowAsQR);
                    G.GetComponent<DraggableLayoutGroup>().enabled = false;

                }
                break;
            case "Password":
                var PasswordData = Dynamic_Pull_Json<TC_PasswordTableData>("Passwords.json", id);
                if (PasswordData != null)
                {
                    GameObject G = Instantiate(TCG_Password, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    passwordComponentScript = taskComponentScript.ComponentG.GetComponent<PasswordComponentScript>();
                    passwordComponentScript.editing = true;

                    if (float.TryParse(PasswordData.Cooldown, out float number))
                    {
                        Debug.Log(number);
                        passwordComponentScript.cooldown = number;
                        passwordComponentScript.timer.text = PasswordData.Cooldown;
                    }
                    else
                    {
                        Debug.Log("Invalid float");
                    }


                    // If there is at least one answer, set the TMP text
                    if (PasswordData.Answer != null && PasswordData.Answer.Count > 0)
                    {
                        passwordComponentScript.Answer_TMP.text = PasswordData.Answer[0];
                    }

                    // If there are multiple answers, build the list UI
                    if (PasswordData.Answer != null && PasswordData.Answer.Count > 1)
                    {
                        passwordComponentScript.answerList = PasswordData.Answer;
                        passwordComponentScript.InstantList();
                        passwordComponentScript.listTrue();
                        //  passwordComponentScript.list=true;
                        //  passwordComponentScript.liston.SetActive(true); 

                    }


                    if (PasswordData.ContentType != null)
                    {
                        passwordComponentScript.ContentTypetrue();
                    }



                    passwordComponentScript.editing = false;
                    passwordComponentScript.ID_TMP.text = G.name;;
                    passwordComponentScript.ID = PasswordData.ID;
                    passwordComponentScript.capsSensitive = PasswordData.CapsSensitive;
                    G.GetComponent<DraggableLayoutGroup>().enabled = false;



                    var stamp = user?.Completed?.FirstOrDefault(component => component != null && component.Matches(CompletedEntry.PasswordType, id));



                    if (stamp != null)
                    {
                        if (PlayerPrefs.HasKey("Readventure"))
                        {
                            if (UserCompletedAdventureTime + 1 > StampString2Int(stamp))
                            {

                            }
                            else
                            {
                                passwordComponentScript.completed();
                            }
                        }
                        else
                        {
                            passwordComponentScript.completed();
                        }

                    }

                }
                break;
            case "Lock":
                // var PasswordData = Dynamic_Pull_Json<TC_PasswordTableData>("Password.json", id);
                // if (PasswordData != null)
                {
                    GameObject G = Instantiate(TCG_Locks, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    locksComponentScript = taskComponentScript.ComponentG.GetComponent<LocksComponentScript>();
                    locksComponentScript.IDt.text = G.name;
                    locksComponentScript.ID = id;
                    taskComponentScript.EditOff();
                    G.GetComponent<DraggableLayoutGroup>().enabled = false;
                }
                break;
            case HiddenComponentTypeName:
                {
                    GameObject G = Instantiate(TCG_Hidden, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    var hiddenComponentScript = taskComponentScript.ComponentG.GetComponent<LocksComponentScript>();
                    hiddenComponentScript.IDt.text = G.name;
                    hiddenComponentScript.ID = id;
                    taskComponentScript.EditOff();
                    G.GetComponent<DraggableLayoutGroup>().enabled = false;
                }
                break;
            case "TextBox":
                var TextBoxData = Dynamic_Pull_Json<TC_TextBoxTableData>("TextBoxs.json", id);
                if (TextBoxData != null)
                {
                    GameObject G = Instantiate(TCG_TextBox, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    textBoxComponentScript = taskComponentScript.ComponentG.GetComponent<TextBoxComponentScript>();
                    // if (TextBoxData.Text != null && TextBoxData.Text != "​")
                    // {
                    textBoxComponentScript.contentSizeFitter.enabled = true;
                    textBoxComponentScript.fildtext.text = TextBoxData.Text;
                    textBoxComponentScript.slider.value = TextBoxData.Size;

                    textBoxComponentScript.text.ForceMeshUpdate(true);
                    //  print("asdawadsd"+textBoxComponentScript.text.textInfo.lineCount);
                    // textBoxComponentScript.sizeByLines.UpdateSizestart(textBoxComponentScript.text.textInfo.lineCount);

                    textBoxComponentScript.ID_TMP.text =  G.name;
                    textBoxComponentScript.ID = id;

                    G.GetComponent<DraggableLayoutGroup>().enabled = false;

                }
                break;
            case "Task":


                var task = Task_Pull(id);
                if (task != null)
                {
                    GameObject G = Instantiate(TCG_Task, ComponentsContaner.transform);
                    G.name = comp + "," + id;

                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    taskScript = taskComponentScript.ComponentG.GetComponent<TaskScript>();
                    taskScript.ID = id;
                    taskScript.Name = task.Name;
                    taskScript.NameTMP.text = task.Name;
                    taskScript.IDTMP.text = G.name;

                    var stamp = FindTaskCompletion(user, id);




                    if (stamp != null)
                    {
                        if (PlayerPrefs.HasKey("Readventure"))
                        {








                            if (UserCompletedAdventureTime + 1 > StampString2Int(stamp))
                            {

                                if (task.Locks != null)
                                {
                                    if (TC_Locks_Test(task, user))
                                    {

                                    }
                                    else
                                    {
                                        taskScript.Lock();
                                    }
                                }


                            }
                            else
                            {
                                taskScript.Complete();
                            }
                        }
                        else
                        {
                            taskScript.Complete();
                        }

                    }
                    else
                    {
                        //null

                        if (task.Locks != null)
                        {
                            if (TC_Locks_Test(task, user))
                            {

                            }
                            else
                            {
                                taskScript.Lock();
                            }
                        }
                    }

                    if (TC_Hidden_Test(task, user))
                    {
                        RegisterConditionHiddenTask(G);
                    }

                    G.GetComponent<DraggableLayoutGroup>().enabled = false;

                }
                break;
            case "DragNDrop":
                // 1. Pull the drag-and-drop specific data from its own JSON file
                var DragNDropData = Dynamic_Pull_Json<TC_DragNDropTableData>("DragNDrops.json", id);
                if (DragNDropData != null)
                {
                    // 2. Instantiate the DragNDrop prefab instead of the TextBox prefab
                    GameObject G = Instantiate(TCG_DragNDrop, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);

                    // 3. Get the core task component script attached to the base container
                    taskComponentScript = G.GetComponent<TaskComponentScript>();

                    // 4. Get the specific DragNDrop script from the internal visual object
                    dragNDropComponentScript = taskComponentScript.ComponentG.GetComponent<DragNDropComponentScript>();

                    // 5. Apply the specific properties loaded from your JSON data structure
                    // (Adjust these variable names to match the exact fields inside your DragNDropComponentScript)
                    //  DragNDropComponentScript.contentLabel.text = DragNDropData.LabelText;
                    // DragNDropComponentScript.allowedDropZoneID = DragNDropData.TargetZoneId;

                    // 6. Assign the trackable persistent ID to the UI and the script logic
                    dragNDropComponentScript.ID_TMP.text = G.name;
                    dragNDropComponentScript.ID = id;
                    dragNDropComponentScript.BoardImageID.text = DragNDropData.BoardImageID;



                    nativeGalleryManager.Pull_TaskImageToUI(DragNDropData.BoardImageID, dragNDropComponentScript.image);

                    //  7. Keep the DraggableLayoutGroup disabled during the initial setup phase
                    G.GetComponent<DraggableLayoutGroup>().enabled = false;


                    print("ads");



                    CompletedEntry stamp = user?.Completed?
                        .FirstOrDefault(component => component != null && component.Matches(CompletedEntry.DragNDropType, id));



                    if (stamp != null)
                    {
                        if (PlayerPrefs.HasKey("Readventure"))
                        {
                            if (UserCompletedAdventureTime + 1 > StampString2Int(stamp))
                            {

                            }
                            else
                            {
                                dragNDropComponentScript.completeImage.SetActive(true);
                            }
                        }
                        else
                        {
                            dragNDropComponentScript.completeImage.SetActive(true);
                        }

                    }

                    int i = 0;
                    

                    if (DragNDropData.PinIDs != null)
                        {
                            foreach (string P in DragNDropData.PinIDs)
                    {
                        // Older/partial JSON entries may have missing or shorter lists;
                        // fall back to defaults instead of throwing mid-setup.
                        string pinPrecision = GetListValueOrDefault(DragNDropData.Precisions, i, string.Empty);
                        string pinImageId = GetListValueOrDefault(DragNDropData.PinImageIDs, i, string.Empty);
                        float pinX = GetListValueOrDefault(DragNDropData.X, i, 0f);
                        float pinY = GetListValueOrDefault(DragNDropData.Y, i, 0f);

                        GameObject g;
                        // = Instantiate(dragNDropComponentScript.newPin, dragNDropComponentScript.pointBar.transform);
                        // g.name =P;
                        //   RectTransform rect = g.GetComponent<RectTransform>();

                        // rect.anchoredPosition = new Vector2(DragNDropData.X[i], DragNDropData.Y[i]);



                        if (dragNDropComponentScript.pinSpawnerBar.transform.Find(P) != null)
                        {
                            g = dragNDropComponentScript.pinSpawnerBar.transform.Find(P)?.gameObject;
                            pinSpawner = g.GetComponent<PinSpawner>();


                            pinSpawner.maxCount++;

                            // g = Instantiate(dragNDropComponentScript.newPin, dragNDropComponentScript.pointBar.transform);
                            //      RectTransform rect = g.GetComponent<RectTransform>();   
                            //          g.name =P;
                            //      rect.anchoredPosition = new Vector2(DragNDropData.X[i], DragNDropData.Y[i]);
                            //             PinControler pinControler= g.GetComponent<PinControler>();
                            //   pinControler.pinSpawner = pinSpawner;
                            //   pinSpawner.pointsSpawned.Add(pinControler);

                        }


                        else
                        {

                            g = Instantiate(dragNDropComponentScript.pinSpawnerO, dragNDropComponentScript.pinSpawnerBar.transform);

                            pinSpawner = g.GetComponent<PinSpawner>();
                            pinSpawner.Precision = pinPrecision;
                            pinSpawner.maxCount++;

                            g.name = P;
                            pinSpawner.pinImageID.text = pinImageId;

                            nativeGalleryManager.Pull_TaskImageToUI(pinImageId, pinSpawner.image);




                        }
                        g = Instantiate(dragNDropComponentScript.newPin, dragNDropComponentScript.pointBar.transform);
                        RectTransform rect = g.GetComponent<RectTransform>();
                        g.name = P;
                        rect.anchoredPosition = new Vector2(pinX, pinY);
                        PinControler pinControler = g.GetComponent<PinControler>();
                        pinControler.pinSpawner = pinSpawner; 
                        pinControler.Precision = pinPrecision;
                        pinControler.pinImageID.text = pinImageId;
                        nativeGalleryManager.Pull_TaskImageToUI(pinImageId, pinControler.Image);
                        pinSpawner.pointsSpawned.Add(pinControler);

                        i++;

                    }

                        }
                   
                    dragNDropComponentScript.RefreshPinLocks(DragNDropData, user?.Completed);





                }






                break;

             
            case "NFC":
                var NFCData = Dynamic_Pull_Json<TC_NFCTableData>("NFCs.json", id);
                if (NFCData != null)
                {
                    GameObject G = Instantiate(TCG_NFC, ComponentsContaner.transform);
                    G.name = comp + "," + id;
                    taskComponentManager.complist.Add(G);
                    taskComponentScript = G.GetComponent<TaskComponentScript>();
                    nfcComponentScript = taskComponentScript.ComponentG.GetComponent<NFCComponentScript>();
                    nfcComponentScript.ID_TMP.text = NFCData.ID;
                    nfcComponentScript.ID = NFCData.ID;
                    G.GetComponent<DraggableLayoutGroup>().enabled = false;

                }
                break;
            default:
                Debug.LogWarning($"Unknown component type: {comp}");
                break;
        }



    }

    public static bool HasCompletedComponentStartingWith(UsersTableData user, string prefix)
    {
        if (user == null || user.Completed == null || user.Completed.Count == 0)
            return false;

        return user.Completed.Any(component => component != null && component.Reference.StartsWith(prefix));
    }

    /// <summary>Returns the completion time of an entry in Unix seconds (0 when the entry is null).</summary>
    public int StampString2Int(CompletedEntry entry)
    {
        return entry?.TimestampSeconds ?? 0;
    }


    public int StampString2Int(string s)
    {
        //  print(s);
        if (string.IsNullOrWhiteSpace(s)) return 0;
        string h = s;
        if (s.Contains(","))
        {
            string[] parts = s.Split(',');
            h = parts[2];
        }

        // Unix ms (new format)
        if (long.TryParse(h, out long unixMs))
            return (int)(unixMs / 1000);

        // ISO string (old format / Google Sheets data)
        if (DateTime.TryParse(h, null, DateTimeStyles.RoundtripKind, out DateTime parsed))
            return (int)(parsed.Subtract(new DateTime(1970, 1, 1))).TotalSeconds;

        return 0;
    }


    public void pull_All_jsons()
    {

        Tasks_Pull();
        Users_pull();
    }
    #region package
    public void GenerateFullAdventureJSON(string adventureID, string adventureName)
    {
        // Path to save the combined adventure JSON
        string filePathAdventure = Path.Combine(
            Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Adventures")).FullName,
            adventureName + ".json"
        );
        var adventures = PullListFromFile<AdventuresTableData>(filePathAdventures);
        var tasks = PullListFromFile<TasksTableData>(filePathTasks);
        var adventure = adventures.Find(a => a.ID == adventureID);
        if (adventure == null)
        {
            Debug.LogError("Adventure ID not found!");
            return;
        }
        var adventureTasks = new List<TasksTableData>();
        var componentData = new Dictionary<string, IList>();
        // Load all TC component lists dynamically
        foreach (var kvp in tcFilePaths)
        {
            string typeName = this.GetType().Namespace + "." + kvp.Key + "TableData";
            Type compType = Type.GetType(typeName);
            if (compType == null)
            {
                Debug.LogError($"Component type not found: {typeName}");
                continue;
            }
            componentData[kvp.Key] = PullListFromFileGeneric(kvp.Value, compType);
        }
        var outputComponents = new Dictionary<string, IList>();
        // Find the root task and its components
        string rootTaskID = adventure.GetRootTaskID();
        {
            foreach (var taskID in new[] { rootTaskID })
            {
                var task = tasks.Find(t => t.ID == taskID);
                if (task != null)
                {
                    adventureTasks.Add(task);
                    if (task.Components != null)
                    {
                        foreach (string component in task.Components)
                        {
                            string[] parts = component.Split(',');

                            foreach (var kvp in componentData)
                            {
                                var compList = kvp.Value;
                                foreach (var compItem in compList)
                                {
                                    var idProp = compItem.GetType().GetProperty("ID");
                                    if (idProp != null)
                                    {
                                        var idValue = idProp.GetValue(compItem) as string;
                                        if (idValue == parts[1])
                                        {
                                            if (!outputComponents.ContainsKey(kvp.Key))
                                                outputComponents[kvp.Key] = (IList)Activator.CreateInstance(compList.GetType());
                                            if (!outputComponents[kvp.Key].Contains(compItem))
                                                outputComponents[kvp.Key].Add(compItem);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }
        // Build combined adventure object dynamically
        var fullAdventure = new Dictionary<string, object>
        {
            ["Adventure"] = adventure,
            ["Tasks"] = adventureTasks.Any() ? adventureTasks : null
        };
        foreach (var kvp in outputComponents)
        {
            fullAdventure[kvp.Key] = kvp.Value.Count > 0 ? kvp.Value : null;
        }
        // JSON settings
        var settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented
        };
        // Save the combined JSON file
        string combinedJson = JsonConvert.SerializeObject(fullAdventure, settings);
        SafeWriteAllText(filePathAdventure, combinedJson);
        Debug.Log($"✅ Full adventure JSON saved to: {filePathAdventure}");
    }
    private IList PullListFromFileGeneric(string filePath, Type itemType)
    {
        if (!File.Exists(filePath))
            return (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType));
        string json = File.ReadAllText(filePath);
        var listType = typeof(List<>).MakeGenericType(itemType);
        var list = JsonConvert.DeserializeObject(json, listType);
        return list as IList ?? (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(itemType));
    }
    public void SplitFullAdventureJSON(string adventureName)
    {
        string fullAdventurePath = Path.Combine(
            Directory.CreateDirectory(Path.Combine(Application.persistentDataPath, "Adventures")).FullName,
            adventureName + ".json"
        );
        if (!File.Exists(fullAdventurePath))
        {
            Debug.LogError($"❌ Full adventure file not found: {fullAdventurePath}");
            return;
        }
        string fullJson = File.ReadAllText(fullAdventurePath);
        var fullAdventure = JsonConvert.DeserializeObject<Dictionary<string, object>>(fullJson);
        var jsonSettings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented
        };
        // Save Adventures
        var adventures = PullListFromFile<AdventuresTableData>(filePathAdventures) ?? new List<AdventuresTableData>();
        var adventure = JsonConvert.DeserializeObject<AdventuresTableData>(fullAdventure["Adventure"].ToString());
        var existingAdventure = adventures.FirstOrDefault(a => a.ID == adventure.ID);
        if (existingAdventure != null)
            adventures[adventures.IndexOf(existingAdventure)] = adventure;
        else
            adventures.Add(adventure);
        SafeWriteAllText(filePathAdventures, JsonConvert.SerializeObject(adventures, jsonSettings));
        // Save Tasks
        if (fullAdventure.ContainsKey("Tasks"))
        {
            var tasks = JsonConvert.DeserializeObject<List<TasksTableData>>(fullAdventure["Tasks"].ToString());
            SafeWriteAllText(filePathTasks, JsonConvert.SerializeObject(tasks, jsonSettings));
        }
        // Save all TC components dynamically
        foreach (var kvp in tcFilePaths)
        {
            if (fullAdventure.ContainsKey(kvp.Key))
            {
                string typeName = this.GetType().Namespace + "." + kvp.Key + "TableData";
                Type compType = Type.GetType(typeName);
                if (compType == null)
                {
                    Debug.LogError($"Component type not found: {typeName}");
                    continue;
                }
                var listType = typeof(List<>).MakeGenericType(compType);
                var compList = JsonConvert.DeserializeObject(fullAdventure[kvp.Key].ToString(), listType);
                SafeWriteAllText(kvp.Value, JsonConvert.SerializeObject(compList, jsonSettings));
            }
            else if (File.Exists(kvp.Value))
            {
                File.Delete(kvp.Value);
            }
        }
        Debug.Log($"✅ Adventure '{adventureName}' split into local JSON files (dynamic TC components).");
    }
    public void CompressAdventureJson(string adventureName)
    {
        string filePathAdventure = Path.Combine(
            Application.persistentDataPath,
            "Adventures",
            adventureName + ".json"
        );
        if (!File.Exists(filePathAdventure))
        {
            Debug.LogError($"❌ Adventure file not found: {filePathAdventure}");
            return;
        }
        try
        {
            string json = File.ReadAllText(filePathAdventure);
            // Parse to object to ensure valid JSON
            var obj = JsonConvert.DeserializeObject<object>(json);
            if (obj == null)
            {
                Debug.LogWarning($"⚠️ Adventure JSON was empty: {filePathAdventure}");
                return;
            }
            // Compress JSON
            string compressedJson = JsonConvert.SerializeObject(obj, Formatting.None, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            });
            SafeWriteAllText(filePathAdventure, compressedJson);
            Debug.Log($"✅ Adventure JSON compressed: {filePathAdventure}");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Failed to compress JSON for {adventureName}: {ex.Message}");
        }
    }
    public class FullAdventureData
    {
        public AdventuresTableData Adventure { get; set; }
        public List<TasksTableData> Tasks { get; set; }
        public List<TC_TextBoxTableData> TC_TextBox { get; set; }
        public List<TC_PasswordTableData> TC_Password { get; set; }
        public List<TC_URLTableData> TC_URL { get; set; }
    }
    #endregion
    #endregion
    #endregion
    #region to sort
    #region populate
    public void ClearAdventures()
    {
        print(AdventuresContaner.childCount);
        int j = AdventuresContaner.childCount;
        for (int i = 1; i <= j; i++)
        {
            DestroyImmediate(AdventuresContaner.GetChild(0).gameObject);
        }
    }
    public void ClearTasks()
    {
        foreach (Transform child in TasksContaner.GetComponentsInChildren<Transform>(true))
        {
            if (child != TasksContaner) // Avoid deleting the container itself
            {
                Destroy(child.gameObject);
            }
        }
        // The cached card is about to be destroyed, so drop the reference instead of leaving it dangling.
        taskScript = null;
        //   Debug.Log("🧼 Cleared all adventure GameObjects.");
    }
    public void ClearTaskComponents()
    {
        while (ComponentsContaner.transform.childCount > 0)
        {
            DestroyImmediate(ComponentsContaner.transform.GetChild(0).gameObject);
        }
        taskComponentManager.complist.Clear();

        // Free board/pin textures that only the closed task was using.
        nativeGalleryManager.ReleaseTaskImages();
        Resources.UnloadUnusedAssets();
    }

    /// <summary>
    /// Returns list[index], or <paramref name="fallback"/> when the list is null or too short.
    /// </summary>
    private static T GetListValueOrDefault<T>(List<T> list, int index, T fallback)
    {
        return (list != null && index >= 0 && index < list.Count) ? list[index] : fallback;
    }
    private void SetInputFieldText(GameObject go, string value)
    {
        var inputField = go.GetComponent<TMP_InputField>();
        if (inputField != null)
        {
            inputField.text = value;
        }
        else
        {
            Debug.LogWarning("Missing TMP_InputField on GameObject.");
        }
    }
    private T Dynamic_Pull_Json<T>(string fileName, string targetID) where T : class
    {
        string filePath = Path.Combine(filePathTasksComponents, fileName);
        if (!File.Exists(filePath))
        {
            Debug.LogError($"File not found: {filePath}");
            return null;
        }
        try
        {
            string jsonContent = File.ReadAllText(filePath);
            T[] allData = JsonConvert.DeserializeObject<T[]>(jsonContent);
            foreach (var entry in allData)
            {
                var idProp = typeof(T).GetProperty("ID");
                if (idProp != null)
                {
                    string idValue = idProp.GetValue(entry) as string;
                    if (idValue == targetID)
                        return entry;
                }
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"Error reading {fileName}: {ex.Message}");
        }
        return null;
    }
    public List<UsersTableData> users;
    public bool HasCompletedAdventureold(string AdventureTime)
    {
        if (!File.Exists(filePathUsers))
        {
            Debug.LogError("Users.json file not found at: " + filePathUsers);
            return false;
        }
        string json = File.ReadAllText(filePathUsers);
        try
        {
            users = JsonConvert.DeserializeObject<List<UsersTableData>>(json);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to deserialize Users.json: " + ex.Message);
            return false;
        }
        if (users == null || users.Count == 0)
        {
            Debug.LogWarning("Users list is empty or null.");
            return false;
        }
        var user = users.Find(u => u.ID.Trim() == userManager.ID.Trim());
        if (user == null)
        {
            Debug.LogWarning($"User with ID {userManager.ID} not found.");
            return false;
        }
        if (user.Completed == null)
        {
            Debug.Log($"User {userManager.ID} has no completed Adventures.");
            return false;
        }
        // Find the matching task entry by prefix
        CompletedEntry matchedTask = user.Completed.FirstOrDefault(t => t != null && t.Reference.StartsWith(activeAdventureID));
        if (matchedTask == null)
        {
            Debug.Log($"Task starting with '{activeAdventureID}' not completed by user {userManager.ID}.");
            return false;
        }
        // Extract userTimeStamp from matched task
        //  string[] parts = matchedTask.Split('_');
        // string userTimeStamp = parts.Length > 1 ? parts[1] : "No userTimeStamp found";
        Debug.Log($"✅ Task '{activeAdventureID}' was completed by user {userManager.ID} at {matchedTask}. tasktime {AdventureTime}");
        int userTimeStampInt = StampString2Int(matchedTask);
        int adventureTimeInt;
        if (AdventureTime == "")
        {
            adventureTimeInt = 0;
        }
        else
        {
            adventureTimeInt = StampString2Int(AdventureTime);
        }
        adventureScript.AdventureTime = userTimeStampInt;
        Debug.Log($"RequiredTimeInt {adventureTimeInt} userTimeStamp: {userTimeStampInt}");
        if (adventureTimeInt <= userTimeStampInt)
        {
            Debug.Log($"Good");
            return true;
        }
        return false;
    }
    public bool HasCompletedAdventure(string AdventureID)
    {
        if (!File.Exists(filePathUsers))
        {
            Debug.LogError("Users.json file not found at: " + filePathUsers);
            return false;
        }

        string json = File.ReadAllText(filePathUsers);

        try
        {
            users = JsonConvert.DeserializeObject<List<UsersTableData>>(json);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to deserialize Users.json: " + ex.Message);
            return false;
        }

        if (users == null || users.Count == 0)
            return false;

        var user = users.Find(u => u.ID.Trim() == userManager.ID.Trim());

        if (user == null || user.Completed == null)
            return false;

        // Adventures are completed through their root task ("Adventure,<rootTaskID>"); legacy saves may use the adventure ID
        bool completed = FindAdventureCompletion(user, AdventureID) != null;

        // Debug.Log($"Adventure {activeAdventureID} completed: {completed}");

        return completed;
    }
    public bool HasUnLocksedTasks(string TaskIDandTime)
    {
        string[] parts1 = TaskIDandTime.Split('_');
        string taskId = parts1[0];
        string RequiredTime = parts1.Length > 1 ? parts1[1] : "0";
        string userId = userManager.ID;
        if (!File.Exists(filePathUsers))
        {
            Debug.LogError("Users.json file not found at: " + filePathUsers);
            return false;
        }
        string json = File.ReadAllText(filePathUsers);
        try
        {
            users = JsonConvert.DeserializeObject<List<UsersTableData>>(json);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to deserialize Users.json: " + ex.Message);
            return false;
        }
        if (users == null || users.Count == 0)
        {
            Debug.LogWarning("Users list is empty or null.");
            return false;
        }
        var user = users.Find(u => u.ID.Trim() == userId.Trim());
        if (user == null)
        {
            Debug.LogWarning($"User with ID {userId} not found.");
            return false;
        }
        if (user.Completed == null)
        {
            Debug.Log($"User {userId} has no completed tasks.");
            return false;
        }
        // Find the matching task entry by prefix
        CompletedEntry matchedTask = user.Completed.FirstOrDefault(t => t != null && t.Reference.StartsWith(taskId));
        if (matchedTask == null)
        {
            Debug.Log($"Task starting with '{taskId}' not completed by user {userId}.");
            return false;
        }
        // Extract userTimeStamp from matched task
        // string[] parts = matchedTask.Split('_');
        // string userTimeStamp = parts.Length > 1 ? parts[1] : "No userTimeStamp found";
        // Debug.Log($"✅ Task '{taskId}' was completed by user {userId} ");

        int userTimeStampInt = StampString2Int(matchedTask);

        int RequiredTimeInt;
        if (RequiredTime == "0")
        {
            RequiredTimeInt = 0;
        }
        else
        {
            RequiredTimeInt = StampString2Int(RequiredTime);
        }
        if (PlayerPrefs.HasKey("Readventure"))
        {
            RequiredTimeInt = UserCompletedAdventureTime + 1;
            // RequiredTimeInt = adventureScript.AdventureTime + 1;
        }
        Debug.Log($"RequiredTimeInt {RequiredTimeInt} userTimeStamp: {userTimeStampInt}");
        if (RequiredTimeInt <= userTimeStampInt)
        {
            Debug.Log($"Good");
            return true;
        }
        return false;
    }
    /// <summary>
    /// Returns true when the current user has completed the given task at or after the required time.
    /// The task ID is passed in explicitly so this never depends on UI state that may have been destroyed.
    /// </summary>
    /// <param name="taskId">ID of the task to check.</param>
    /// <param name="RequiredTime">Timestamp the completion must be at or after; empty means no requirement.</param>
    public bool HasCompletedTask(string taskId, string RequiredTime)
    {
        string userId = userManager.ID;
        if (string.IsNullOrWhiteSpace(taskId))
        {
            Debug.LogWarning("HasCompletedTask called without a task ID.");
            return false;
        }
        if (!File.Exists(filePathUsers))
        {
            Debug.LogError("Users.json file not found at: " + filePathUsers);
            return false;
        }
        string json = File.ReadAllText(filePathUsers);
        try
        {
            users = JsonConvert.DeserializeObject<List<UsersTableData>>(json);
        }
        catch (Exception ex)
        {
            Debug.LogError("Failed to deserialize Users.json: " + ex.Message);
            return false;
        }
        if (users == null || users.Count == 0)
        {
            Debug.LogWarning("Users list is empty or null.");
            return false;
        }
        var user = users.Find(u => u.ID.Trim() == userId.Trim());
        if (user == null)
        {
            Debug.LogWarning($"User with ID {userId} not found.");
            return false;
        }
        if (user.Completed == null)
        {
            Debug.Log($"User {userId} has no completed tasks.");
            return false;
        }
        // Find the matching task entry by prefix
        CompletedEntry matchedTask = FindTaskCompletion(user, taskId);
        if (matchedTask == null)
        {
            Debug.Log($"Task starting with '{taskId}' not completed by user {userId}.");
            return false;
        }
        Debug.Log($"✅ Task '{taskId}' was completed by user {userId} ");
        int userTimeStampInt = StampString2Int(matchedTask);
        int RequiredTimeInt;
        if (RequiredTime == "")
        {
            RequiredTimeInt = 0;
        }
        else
        {
            RequiredTimeInt = StampString2Int(RequiredTime);
        }


        if (PlayerPrefs.HasKey("Readventure"))
        {

            RequiredTimeInt = UserCompletedAdventureTime + 1;
            // RequiredTimeInt = adventureScript.AdventureTime + 1;
        }
        Debug.Log($"RequiredTimeInt {RequiredTimeInt} userTimeStamp: {userTimeStampInt}");
        if (RequiredTimeInt <= userTimeStampInt)
        {
            Debug.Log($"Good");
            return true;
        }
        return false;
    }
    // public static string ExtractTimestamp(string input)
    // {
    //     if (string.IsNullOrEmpty(input)) return "No userTimeStamp found";
    //     string[] parts = input.Split('_');
    //     return parts.Length > 1 ? parts[1] : "No userTimeStamp found";
    // }
    public bool CheckHasCompletedTask(string taskIdToComplete)
    {
        string userId = userManager.ID;
        if (!File.Exists(filePathUsers))
        {
            Debug.LogError("Users.json file not found at: " + filePathUsers);
            return false;
        }
        var user = User_pull(userManager.ID);
        // Find the matching task entry by prefix
        CompletedEntry userTimeStamp = FindTaskCompletion(user, taskIdToComplete);
        if (userTimeStamp == null)
        {
            Debug.Log($"Task starting with '{taskIdToComplete}' not completed by user {userId}.");
            return false;
        }
        Debug.Log($"✅ Task '{taskIdToComplete}' was completed by user {userId} at {userTimeStamp}. ");

        // The requirement defaults to the completion time itself (always satisfied unless re-adventuring)
        int userTimeStampInt = StampString2Int(userTimeStamp);
        int RequiredTimeInt = userTimeStampInt;
        if (PlayerPrefs.HasKey("Readventure"))
        {
            RequiredTimeInt = UserCompletedAdventureTime + 1;
            // RequiredTimeInt = adventureScript.AdventureTime + 1;
        }
        Debug.Log($"RequiredTimeInt {RequiredTimeInt} userTimeStamp: {userTimeStampInt}");
        if (RequiredTimeInt <= userTimeStampInt)
        {
            Debug.Log($"Good");
            return true;
        }
        return false;
    }
    /// <summary>
    /// Returns true when the task's Locks condition list (with AND/OR) is satisfied, i.e. the task is unlocked.
    /// A list with no lock entries counts as unlocked.
    /// </summary>
    public bool CheckToLocksedTask(List<string> LocksList)
    {
        return EvaluateConditionList(LocksList, HasUnLocksedTasks, resultWhenEmpty: true);
    }

    /// <summary>
    /// Returns true when the user has completed the given component/task reference ("Type,ID").
    /// While re-adventuring, the completion must be newer than the previous adventure run.
    /// </summary>
    /// <param name="user">User whose completed list is checked.</param>
    /// <param name="reference">Component reference from a ToComplete list.</param>
    private bool IsComponentCompleted(UsersTableData user, string reference)
    {
        if (user?.Completed == null) return false;

        CompletedEntry completedComponent = user.Completed
            .Where(x => x != null && x.MatchesReference(reference))
            .OrderByDescending(x => x.Timestamp)
            .FirstOrDefault();
        if (completedComponent == null) return false;

        if (PlayerPrefs.HasKey("Readventure"))
        {
            int userTimeStampInt = StampString2Int(completedComponent);
            return UserCompletedAdventureTime + 1 < userTimeStampInt;
        }
        return true;
    }


    /// <summary>
    /// Checks the task's ToComplete condition list (with AND/OR) and records the task as completed when satisfied.
    /// </summary>
    public bool ToCompleteTaskChecker(TasksTableData task)
    {
        if (task?.ToComplete == null) return false;

        Users_pull();
        if (!Task_Check_Complete(task)) return false;

        User_completed_Push("Task", task.ID);
        print("good");
        return true;
    }






    public void SetUserCompletedAdventureTime()
    {

        pull_All_jsons();


        var user = User_pull(userManager.ID);
        // if (user == null)
        // {
        //     Debug.LogError($"❌ User not found for Adventure ID: {activeAdventureID}");
        //     return;
        // }
        // if (user.Completed == null || user.Completed.Count == 0)
        // {
        //     Debug.LogWarning($"⚠️ No completed adventures found for user ID: {user.ID}");
        //     return;
        // }

        if (user.Completed == null || user.Completed.Count == 0)
        {
            Debug.LogWarning($"⚠️ No completed adventures found for user ID: {user.ID}");
            return;
        }


        CompletedEntry userTimeStamp = FindAdventureCompletion(user, activeAdventureID);
        if (userTimeStamp == null)
        {

            Debug.LogWarning($"⚠️ No matching adventure entry for ID: {activeAdventureID}");
            return;
        }
        //  string userTimeStamp = ExtractTimestamp(matchedTask);
        // if (userTimeStamp == "No userTimeStamp found")
        // {
        //     Debug.LogWarning($"⚠️ Timestamp missing in matched task: {matchedTask}");
        //     return;
        // }
        try
        {

            UserCompletedAdventureTime = StampString2Int(userTimeStamp);
            Debug.Log($"✅ Adventure time set: {UserCompletedAdventureTime} seconds since epoch");
        }
        catch (FormatException ex)
        {
            Debug.LogError($"❌ Failed to parse userTimeStamp: {userTimeStamp} — {ex.Message}");
        }
    }
    #endregion
    #region oldjsons
    #region Users
    // public void AddCompletedToUser()
    // {

    //     bool cancomplete = true;
    //     MarkActiveTaskScriptCompleted();
    //     // Load existing users
    //     Users_pull();
    //     if (File.Exists(filePathUsers))
    //     {
    //         string existingJson = File.ReadAllText(filePathUsers);
    //         users = JsonConvert.DeserializeObject<List<UsersTableData>>(existingJson) ?? new List<UsersTableData>();
    //     }
    //     // Find the user by ID
    //   //  UsersTableData targetCompleted = users.FirstOrDefault(a => a.ID == userManager.ID);
    //    var user = User_pull(userManager.ID);
    //     if (user == null)
    //     {
    //         Debug.LogWarning($"⚠️ User with ID '{userManager.ID}' not found.");
    //         return;
    //     }
    //     // Initialize Completed if null
    //     if (user.Completed == null)
    //     {
    //         user.Completed = new List<string>();
    //     }
    //     else
    //     {



    //         string found = user.Completed.FirstOrDefault(t => t.StartsWith(activeTaskID + "_"));

    //         if (!string.IsNullOrEmpty(found))
    //         {
    //             Debug.Log(found); // prints e.g. "1-0_20240101123045"

    //             if (PlayerPrefs.HasKey("Readventure"))
    //             {

    //                 if (UserCompletedAdventureTime + 1 > StampString2Int(found))
    //                 {

    //                 }
    //                 else
    //                 {

    //                     cancomplete = false;
    //                 }
    //             }
    //             else
    //             {

    //                 cancomplete = false;
    //             }

    //         }

    //     }
    //     // Remove any existing task with the same base ID
    //     if (cancomplete)
    //     {

    //         user.Completed.RemoveAll(t => t.StartsWith(activeTaskID + "_"));
    //         // Add updated task with userTimeStamp
    //         string newTaskEntry = activeTaskID + "_" + StanderTimeStamp();
    //         user.Completed.Add(newTaskEntry);
    //         if (userManager.ID != "0")
    //         {
    //             string toUploadKey = "Task_" + activeTaskID;
    //             if (user.ToUpload == null) user.ToUpload = new List<string>();
    //             if (!user.ToUpload.Contains(toUploadKey))
    //                 user.ToUpload.Add(toUploadKey);
    //         }
    //         else
    //         {
    //             pageManager.pushUsertoLoginTriger();

    //         }

    //         if (activeAdventureID == activeTaskID)
    //         {

    //             firework.SpawnAndMoveDot();
    //         }
    //         else
    //         {

    //            particleDotMover.SpawnAndMoveDot();
    //         }





    //         Debug.Log($"✅ Task '{activeTaskID}' updated for user ID '{userManager.ID}'.");
    //        Users_Push();







    //         // Save updated users and refresh
    //      //   string updatedJson = JsonConvert.SerializeObject(users, Formatting.Indented);
    //     //    SafeWriteAllText(filePathUsers, updatedJson);
    // //         if (checkTaskForcompletedAdventure())
    // //         {
    // //             AddcompletedAdventureToUser();
    // //         }
    // //      //  ClearTasks();
    // //    //    tasksManager.taskList.Clear();
    // //        Adventure_Pull_Tasks(activeAdventureID);
    // //         taskScript = tasksManager.taskList
    // //             .Find(g => g.GetComponent<TaskScript>().ID == activeTaskID)
    // //             ?.GetComponent<TaskScript>();

    //     }
    // }


    /// <summary>
    /// Flags the active task as completed in the UI. The task's GameObject may already have been
    /// destroyed by <see cref="ClearTaskComponents"/> when the opened task was itself a nested Task
    /// component, so the reference is validated first. The completed state is authoritative in the
    /// saved user data and is restored when the tasks are rebuilt by Adventure_Pull_Tasks.
    /// </summary>
    private void MarkActiveTaskScriptCompleted()
    {
        if (taskScript == null)
        {
            return;
        }

        taskScript.Completed = true;

        if (taskScript.CompletedG != null)
        {
            taskScript.CompletedG.SetActive(true);
        }
    }

    // public void User_completed_Push(string Type, String ID)
    // {
    //     string component = Type + "," + ID;
    //     bool cancomplete = true;



    //     // taskScript.Completed = true;
    //     // taskScript.CompletedG.SetActive(true);
    //     // Load existing users


    //     Users_pull();
    //     Tasks_Pull();
    //     var targettask = Task_Pull(activeTaskID);

    //     var targetuser = User_pull(userManager.ID);

    //     // Find the user by ID

    //     // Initialize Completed if null
    //     if (targetuser.Completed == null)
    //     {
    //         targetuser.Completed = new List<string>();
    //     }









    //     string found = targetuser.Completed.FirstOrDefault(t => t.StartsWith(component + "_"));
    //     if (!string.IsNullOrEmpty(found))
    //     {
    //         Debug.Log(found); // prints e.g. "1-0_20240101123045"

    //         if (PlayerPrefs.HasKey("Readventure"))
    //         {





    //             if (UserCompletedAdventureTime + 1 > StampString2Int(found))
    //             {

    //             }
    //             else
    //             {

    //                 cancomplete = false;
    //             }
    //         }
    //         else
    //         {

    //             cancomplete = false;
    //         }

    //     }






    //     if (cancomplete)
    //     {

    //         // Remove any existing task with the same base ID
    //         targetuser.Completed.RemoveAll(t => t.StartsWith(component + "_"));
    //         // Add updated task with userTimeStamp
    //         string stamp = component + "_" + StanderTimeStamp();
    //         targetuser.Completed.Add(stamp);
    //         if (userManager.ID != "0")
    //         {
    //             string toUploadKey = "TaskComponent_" + component;
    //             if (targetuser.ToUpload == null) targetuser.ToUpload = new List<string>();
    //             if (!targetuser.ToUpload.Contains(toUploadKey))
    //                 targetuser.ToUpload.Add(toUploadKey);
    //         }
    //         //notificationManager.String("Component Complete");
    //         particleDotMover.SpawnAndMoveDot();

    //         PushListToFile(filePathUsers, UsersJson);
    //         // string updatedJson = JsonConvert.SerializeObject(users, Formatting.Indented);
    //         // SafeWriteAllText(filePathUsers, updatedJson);
    //         if (ToCompleteTaskChecker(targettask))
    //         {

    //             AddCompletedToUser();

    //         }
    //         // tasksManager.taskList.Clear();




    //     }






    //     // ClearTasks();
    //     // Adventure_Pull_Tasks(activeAdventureID);
    // }




    public void RemoveCompletedTaskFromUser()
    {
        taskScript.Completed = false;
        taskScript.CompletedG.SetActive(false);
        // Load existing users
        List<UsersTableData> users = new List<UsersTableData>();
        if (File.Exists(filePathUsers))
        {
            string existingJson = File.ReadAllText(filePathUsers);
            users = JsonConvert.DeserializeObject<List<UsersTableData>>(existingJson) ?? new List<UsersTableData>();
        }
        // Find the user by ID
        UsersTableData targetUser = users.FirstOrDefault(u => u.ID == userManager.ID);
        if (targetUser == null)
        {
            Debug.LogWarning($"⚠️ User with ID '{userManager.ID}' not found.");
            return;
        }
        if (targetUser.Completed == null)
        {
            Debug.Log($"ℹ️ No completed tasks found for user ID '{userManager.ID}'.");
            return;
        }
        // Find the completion of the active task (saved as "Task" or, for the adventure root task, "Adventure")
        CompletedEntry taskToRemove = FindTaskCompletion(targetUser, activeTaskID);
        if (taskToRemove == null)
        {
            Debug.Log($"ℹ️ No task starting with '{activeTaskID}' found for user ID '{userManager.ID}'.");
            return;
        }
        // Remove the matched task (all Task / Adventure entries of this ID)
        targetUser.Completed.RemoveAll(t => t != null && t.MatchesTask(activeTaskID));
        Debug.Log($"🗑️ Task '{taskToRemove}' removed from user ID '{userManager.ID}'.");
        // Save updated users
        string updatedJson = JsonConvert.SerializeObject(users, Formatting.Indented);
        SafeWriteAllText(filePathUsers, updatedJson);

        ClearTasks();
        Adventure_Pull_Tasks(activeAdventureID);
    }
    public void RemoveCompletedAdventureFromUser()
    {
        //  taskScript.Completed = false;
        //  taskScript.CompletedG.SetActive(false);
        // Load existing users
        List<UsersTableData> users = new List<UsersTableData>();
        if (File.Exists(filePathUsers))
        {
            string existingJson = File.ReadAllText(filePathUsers);
            users = JsonConvert.DeserializeObject<List<UsersTableData>>(existingJson) ?? new List<UsersTableData>();
        }
        // Find the user by ID
        UsersTableData targetUser = users.FirstOrDefault(u => u.ID == userManager.ID);
        if (targetUser == null)
        {
            Debug.LogWarning($"⚠️ User with ID '{userManager.ID}' not found.");
            return;
        }
        if (targetUser.Completed == null)
        {
            Debug.Log($"ℹ️ No completed tasks found for user ID '{userManager.ID}'.");
            return;
        }
        // Find the completion of the active adventure (root task saved as "Adventure", or legacy "Task")
        CompletedEntry AdventureToRemove = FindAdventureCompletion(targetUser, activeAdventureID);
        if (AdventureToRemove == null)
        {
            Debug.Log($"ℹ️ No task starting with '{activeAdventureID}' found for user ID '{userManager.ID}'.");
            return;
        }
        // Remove the matched adventure (all Task / Adventure entries of its root task and adventure ID)
        string rootTaskID = Adventure_RootTaskID(activeAdventureID);
        targetUser.Completed.RemoveAll(t => t != null && (t.MatchesTask(rootTaskID) || t.MatchesTask(activeAdventureID)));
        Debug.Log($"🗑️ Task '{AdventureToRemove}' removed from user ID '{userManager.ID}'.");
        // Save updated users
        string updatedJson = JsonConvert.SerializeObject(users, Formatting.Indented);
        SafeWriteAllText(filePathUsers, updatedJson);
    }
    // public void AddcompletedAdventureToUser()
    // {


    //     currentAdventureScript.Complete();
    //     // Load existing users
    //     List<UsersTableData> users = new List<UsersTableData>();
    //     if (File.Exists(filePathUsers))
    //     {
    //         string existingJson = File.ReadAllText(filePathUsers);
    //         users = JsonConvert.DeserializeObject<List<UsersTableData>>(existingJson) ?? new List<UsersTableData>();
    //     }
    //     // Find the user by ID
    //     UsersTableData targetAdventures = users.FirstOrDefault(a => a.ID == userManager.ID);
    //     if (targetAdventures == null)
    //     {
    //         Debug.LogWarning($"⚠️ User with ID '{userManager.ID}' not found.");
    //         return;
    //     }
    //     // Initialize Completed if null
    //     if (targetAdventures.Completed == null)
    //         targetAdventures.Completed = new List<string>();

    //     targetAdventures.Completed.RemoveAll(a => a.StartsWith(activeAdventureID + "_"));
    //     // Add updated adventure with userTimeStamp
    //     string newAdventureEntry = activeAdventureID + "_" + StanderTimeStamp();
    //     targetAdventures.Completed.Add(newAdventureEntry);
    //     if (userManager.ID != "0")
    //     {
    //         string toUploadKey = "Adventure_" + activeAdventureID;
    //         if (targetAdventures.ToUpload == null) targetAdventures.ToUpload = new List<string>();
    //         if (!targetAdventures.ToUpload.Contains(toUploadKey))
    //             targetAdventures.ToUpload.Add(toUploadKey);
    //     }
    //     else
    //     {
    //         pageManager.pushUsertoLoginTriger();
    //     }
    //     //   notificationManager.String("Adventure Complete");
    //     firework.SpawnAndMoveDot();
    //     Debug.Log($"✅ Adventure '{activeAdventureID}' updated for user ID '{userManager.ID}'.");

    //     // Save updated users
    //     string updatedJson = JsonConvert.SerializeObject(users, Formatting.Indented);
    //     SafeWriteAllText(filePathUsers, updatedJson);










    // }







    #endregion
    public void RemoveLockFromTask(string LockID)
    {
        // Load existing tasks
        List<TasksTableData> tasks = new List<TasksTableData>();
        if (File.Exists(filePathTasks))
        {
            string existingJson = File.ReadAllText(filePathTasks);
            tasks = JsonConvert.DeserializeObject<List<TasksTableData>>(existingJson) ?? new List<TasksTableData>();
        }
        // Find the task by ID
        TasksTableData targetTask = tasks.FirstOrDefault(t => t.ID.Trim() == activeTaskID.Trim());
        if (targetTask == null)
        {
            Debug.LogWarning($"⚠️ Task with ID '{activeTaskID}' not found.");
            return;
        }
        // Ensure Locks list exists
        if (targetTask.Locks == null)
        {
            Debug.LogWarning($"⚠️ Task '{activeTaskID}' has no Locks list.");
            return;
        }
        // Remove LockID if present
        if (targetTask.Locks.Contains(LockID))
        {
            targetTask.Locks.Remove(LockID);
            Debug.Log($"🧹 Removed lock ID '{LockID}' from Task '{activeTaskID}'.");
        }
        else
        {
            Debug.Log($"ℹ️ Lock ID '{LockID}' not found in Task '{activeTaskID}' Locks list.");
        }
        // Save updated tasks
        string updatedJson = JsonConvert.SerializeObject(tasks, Formatting.Indented);
        SafeWriteAllText(filePathTasks, updatedJson);
    }
    #endregion
    #region Append
    public void UpdateTaskToTasksFile(TaskScript taskScript)
    {
        // Load existing tasks
        List<TasksTableData> tasks = new List<TasksTableData>();
        if (File.Exists(filePathTasks))
        {
            string existingJson = File.ReadAllText(filePathTasks);
            tasks = JsonConvert.DeserializeObject<List<TasksTableData>>(existingJson) ?? new List<TasksTableData>();
        }
        // Find and update the task by ID
        TasksTableData targetTask = tasks.FirstOrDefault(t => t.ID == taskScript.ID);
        if (targetTask != null)
        {
            targetTask.Name = taskScript.Name;
            Debug.Log($"✏️ Task '{taskScript.ID}' name updated to '{taskScript.Name}'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{taskScript.ID}' not found. No update performed.");
            return;
        }
        // Serializer settings to skip null values
        var settings = new JsonSerializerSettings
        {
            NullValueHandling = NullValueHandling.Ignore,
            Formatting = Formatting.Indented
        };
        // Save updated list
        string updatedJson = JsonConvert.SerializeObject(tasks, settings);
        SafeWriteAllText(filePathTasks, updatedJson);
    }
    public void AppendToCompleteToSolve_TasksJson()
    {


        TasksTableData targetTask = Task_Pull(activeTaskID);



        if (targetTask != null)
        {
            if (targetTask.ToComplete == null)
            {
                targetTask.ToComplete = new List<String>();

            }

            // targetTask.ToComplete.Add(ComponentsContaner.transform.childCount);


            Debug.Log($"✏️ Task '{targetTask.Name}' updated to include 'Solve'.");
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{activeTaskID}' not found. No update performed.");
            return;
        }
        string updatedJson = JsonConvert.SerializeObject(targetTask, Formatting.Indented);
        SafeWriteAllText(filePathTasks, updatedJson);
    }
    public void AppendLocks_TasksJson(string ID)
    {
        List<TasksTableData> tasks = new List<TasksTableData>();
        if (File.Exists(filePathTasks))
        {
            string existingJson = File.ReadAllText(filePathTasks);
            tasks = JsonConvert.DeserializeObject<List<TasksTableData>>(existingJson) ?? new List<TasksTableData>();
        }
        TasksTableData targetTask = tasks.FirstOrDefault(t => t.ID == activeTaskID);
        if (targetTask != null)
        {
            if (targetTask.Locks == null)
            {
                targetTask.Locks = new List<string>();
            }
            if (!targetTask.Locks.Contains(ID))
            {
                targetTask.Locks.Add(ID);
                Debug.Log($"🔒 Task '{activeTaskID}' updated to include lock '{ID}'.");
            }
            else
            {
                Debug.Log($"🔁 Task '{activeTaskID}' already contains lock '{ID}'. No change made.");
            }
        }
        else
        {
            Debug.LogWarning($"⚠️ Task with ID '{activeTaskID}' not found. No update performed.");
            return;
        }
        string updatedJson = JsonConvert.SerializeObject(tasks, Formatting.Indented);
        SafeWriteAllText(filePathTasks, updatedJson);
    }
    public void TasksComponentReorderUpdate(TaskComponentManager t)
    {
        // Collect ordered components from Unity children
        Tasks_Pull();
        var targetTask = Task_Pull(activeTaskID);
        List<string> orderedComponents = new List<string>();

        t.complist = new List<GameObject>();

        foreach (Transform child in t.component.transform)
        {
            t.complist.Add(child.gameObject);
        }

        targetTask.Components = t.complist.Select(g => g.name).ToList();

        Tasks_Push();

    }
    public void TasksReorderUpdate()
    {
        // Collect ordered components from Unity children
        List<string> tasksIDs = new List<string>();
        foreach (Transform child in TasksContaner.transform)
        {
            taskScript = child.GetComponent<TaskScript>();
            tasksIDs.Add(taskScript.ID);
        }
        // Update JSON with the new order
        ReoderTasksUpdateAdventuresTables(tasksIDs);
    }
    public void ReoderTasksUpdateAdventuresTables(List<string> tasksIDs)
    {
        // Adventures no longer store an ordered task list; only the single root Task is kept.
        Debug.Log($"ℹ️ Adventure '{activeAdventureID}' has a single root task; task order is not stored on the adventure.");
    }
    #endregion
    #region removing
    /// <summary>
    /// Legacy cleanup for the old adventure Tasks list. Adventures now keep a single root Task,
    /// which is intentionally left untouched here so local task data and user progress are not deleted.
    /// </summary>
    public void NullifyTasksAndRemoveFromSecondary(string adventureID)
    {
        var adventure = Adventure_Pull(adventureID);
        if (adventure == null)
        {
            Debug.Log($"ℹ️ No matching AdventureID found: {adventureID}. No tasks removed.");
            return;
        }
        Debug.Log($"ℹ️ Adventure '{adventureID}' keeps its root task '{adventure.GetRootTaskID()}'. No tasks removed.");
    }
    public void RemoveComponentsAndIDs(string taskID)
    {
        ClearTaskComponents();
        if (!File.Exists(filePathTasks))
        {
            Debug.LogError($"File not found at: {filePathTasks}");
            return;
        }



        string jsonContent = File.ReadAllText(filePathTasks);
        TasksTableData[] tasks;
        try
        {
            tasks = JsonConvert.DeserializeObject<TasksTableData[]>(jsonContent);
        }
        catch (Exception ex)
        {
            Debug.LogError($"JSON parsing failed: {ex.Message}");
            return;
        }
        var task = Array.Find(tasks, t => t.ID == taskID);
        if (task == null)
        {
            Debug.LogWarning($"No task found with ID: {taskID}");
            return;
        }
        print("RemoveComponentsAndIDs");
        if (task.Components != null && task.Components != null)
        {
            foreach (string component in task.Components)
            {
                string[] parts = component.Split(',');

                Debug.Log(component);

                Component_Delete_Dynamic(parts[0], parts[1]);
            }
        }
        else
        {
            Debug.Log("No components or IDs found.");
        }
        // Remove the task from the array
        var updatedTasks = tasks.Where(t => t.ID != taskID).ToArray();
        try
        {
            string updatedJson = JsonConvert.SerializeObject(updatedTasks, Formatting.Indented);
            SafeWriteAllText(filePathTasks, updatedJson);
            Debug.Log($"Task with ID {taskID} removed from Tasks.json.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"Failed to write updated JSON: {ex.Message}");
        }

    }
    #endregion
    #region generat UID
    [Header("String Counter Settings")]
    [Tooltip("Current User ID string value")]
    public string currentUserIDValue = "0";
    [Tooltip("Allowed ASCII range (inclusive)")]
    private int asciiStart = 48; // '0'
    [Tooltip("Allowed ASCII range (inclusive)")]
    private int asciiEnd = 122;  // 'z'
    public void IncrementUserID()
    {
        currentUserIDValue = Increment(currentUserIDValue);
        PlayerPrefs.SetString("currentUserIDValue", currentUserIDValue);
    }
    private string Increment(string input)
    {
        char[] chars = input.ToCharArray();
        int index = chars.Length - 1;
        while (index >= 0)
        {
            int nextChar = chars[index] + 1;
            // Skip non-alphanumeric ranges
            if (nextChar == 58) nextChar = 65;     // After '9' → 'A'
            else if (nextChar == 91) nextChar = 97; // After 'Z' → 'a'
            else if (nextChar > 122) // After 'z'
            {
                chars[index] = '0'; // Reset to '0'
                index--;
                continue;
            }
            chars[index] = (char)nextChar;
            return new string(chars);
        }
        // Overflowed all characters, prepend a new one
        return "0" + new string(chars);
    }


    // 1uK0y8g_yuhbepKjx5nqD33KgMSsB05va




    // 5
    // Erry
    // NULL
    // NULL
    // 1jwEm1hPwlVQDGRVqZCakYkj8pwB0CdWp




    // 7
    // Lester
    // NULL
    // NULL
    // NULL




    // 6
    // Ross
    // NULL
    // NULL
    // NULL




    // 0
    // Guest
    // NULL
    // NULL
    // 1ZARS-3wSFku1ZkS1zGkKxOBR-J3u8ySl




    #endregion
    public List<string> ListToString(string commaSeparatedIDs)
    {
        if (string.IsNullOrWhiteSpace(commaSeparatedIDs))
            return new List<string>();
        return commaSeparatedIDs
            .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(id => id.Trim())
            .ToList();
    }
    public void CopyToClipBoard(TMP_Text T)
    {
        GUIUtility.systemCopyBuffer = T.text;
    }
    public void InstantiateTaskConponent(GameObject G, String ID)
    {
        GameObject newG = Instantiate(G, ComponentsContaner.transform);
        taskComponentScript = newG.GetComponent<TaskComponentScript>();
        newG.name = ID;
        //newG.name.Replace("(Clone)","");
        taskComponentManager.complist.Add(newG);
        //
        //  taskComponentScript.ID =

        newG.GetComponent<TaskComponentScript>().EditOn();
    }
    private Dictionary<string, string> tcFilePaths = new Dictionary<string, string>();
    public void SetFilePaths()
    {
        filePathTasksComponents = Path.Combine(Application.persistentDataPath, "Tasks_Components");
        if (!Directory.Exists(filePathTasksComponents))
            Directory.CreateDirectory(filePathTasksComponents);
        filePathAdventures = Path.Combine(Application.persistentDataPath, "Adventures.json");
        filePathTasks = Path.Combine(Application.persistentDataPath, "Tasks.json");
        filePathUsers = Path.Combine(Application.persistentDataPath, "Users.json");
        filePathURLs = Path.Combine(Application.persistentDataPath, "URLs.json");
        //tcFilePaths["TC_URL"] = Path.Combine(filePathTasksComponents, "TC_URLs.json");
        //tcFilePaths["TC_Password"] = Path.Combine(filePathTasksComponents, "TC_Passwords.json");
        //tcFilePaths["TC_TextBox"] = Path.Combine(filePathTasksComponents, "TC_TextBoxs.json");
        // tcFilePaths["TC_Lock"] = Path.Combine(filePathTasksComponents, "filePathTC_Lock.json");
        filePathTC_URL = Path.Combine(filePathTasksComponents, "URLs.json");
        filePathTC_Password = Path.Combine(filePathTasksComponents, "Passwords.json");
        filePathTC_TextBox = Path.Combine(filePathTasksComponents, "TextBoxs.json");
        filePathTC_Lock = Path.Combine(filePathTasksComponents, "Locks.json");
        filePathTC_Image = Path.Combine(filePathTasksComponents, "Images.json");
        filePathTC_DragNDrop = Path.Combine(filePathTasksComponents, "DragNDrops.json");
        filePathTC_NFC = Path.Combine(filePathTasksComponents, "NFCs.json");


        filePathImages = Path.Combine(Application.persistentDataPath, "Images");
        filePathSlideshows = Path.Combine(Application.persistentDataPath, "Slideshows.json");

        //  virtualKeyboardsManager.filePathKeyboards = Path.Combine(Application.persistentDataPath, "Keyboards");
        // virtualKeyboardsManager.filePathLanguages = Path.Combine( virtualKeyboardsManager.filePathKeyboards, "Languages");
        // virtualKeyboardsManager.filePathEnglishKeyboard = Path.Combine( virtualKeyboardsManager.filePathLanguages, "English.json");
    }

    #endregion
}