using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

//using Microsoft.Unity.VisualStudio.Editor;
using Newtonsoft.Json;
using TMPro;

using UnityEngine;
using UnityEngine.UI;
public class UserManager : MonoBehaviour
{
    #region Ref
    
        public bool bypassMode;
        public Local localDataBase;
        public PageManager pageManager;
        public NativeGalleryManager nativeGalleryManager;
        public NotificationManager notificationManager;
        public string Name;
        public string Email;
        public string ID;
        public string ImageID;
        public bool EditorMode;
        public bool DevMode;


       
        public List<Image> ProfileImages;
        public Sprite DefaultProfileSprite;
        public Supabase supabase;
        public Image img;
        public List<GameObject> deviconList;
         public List<GameObject> ProfileNameText;
          public List<GameObject> ProfileIdText;

        public TMP_InputField usernameFild;
        
        

    #endregion
   
   

public void checkifchangename(TMP_InputField newname)
    {
        print(newname.text+"  "+ProfileNameText[0].GetComponent<TMP_Text>().text);
        if (newname.text!=ProfileNameText[0].GetComponent<TMP_Text>().text)
        {
             pageManager.namechangePopUp.SetActive(true);
        }
      
    }
public void changenameBack (TMP_InputField newname)
    {
        newname.text=ProfileNameText[0].GetComponent<TMP_Text>().text;
      
      
    }
public void Apply_chagne_name (TMP_InputField newname)
    {
         supabase.User_Push_Name(ID, newname.text );
       UpdateProfileName(newname.text);
      
      
      
    }



  public void DevModeOn()
    {
         DevMode=true;
         foreach(GameObject g in deviconList)
        {
             g.SetActive(true);
        }
    }
           
  public void DevModeOff()
    {
          DevMode=false;
             foreach(GameObject g in deviconList)
        {
             g.SetActive(false);
        }
    }


    public void devcodeSubmit(TMP_InputField code)
    {
        if (DevMode)
        {
         DevModeOff();
           
        }
        else
        {


   switch (code.text.ToLower())
        {
            case "qzymp":
              DevModeOn();
                break;
            case "Log00":
             pageManager.goolgesigninbutton.SetActive(true);
                break;
         
            default:
            
                break;
        }



     
        }
     
    }

    public void UpdateProfileName(string newName)
    {
        Name = newName;
        foreach (GameObject G in ProfileNameText)
        {
            TMP_Text text = G.GetComponent<TMP_Text>();
            text.text = newName;

        }
        
           usernameFild.text=newName;
          
          var user = localDataBase.User_pull(ID);

          user.Name=newName;
          localDataBase.Users_Push();

         
    }
     public void UpdateProfileID(string id)
    {
        ID = id;
        foreach (GameObject G in ProfileIdText)
        {
            TMP_Text text = G.GetComponent<TMP_Text>();
            text.text = id;

        }
        
           
    }
  /// <summary>
  /// Logout: signs out of Supabase (queued completions are uploaded first), removes the active profile
  /// from this device's profile list (existing behaviour) and returns to Guest. The cloud account,
  /// cloud content and local adventure files are kept.
  /// </summary>
  public async void SignOut() 
                    {
                        if (supabase != null)
                            await supabase.AuthFlow.SignOutAsync();

                        localDataBase.Users_Delete_ActiveUser();
                        ResetToGuest();
                    //  Users_Pull_Image();
                       pageManager.ChangeHomePage();
                    }

  /// <summary>
  /// Switch account: keeps the current account signed in on this device (its session is stored, not
  /// revoked), returns to Guest and opens the sign-in popup, where a quick sign-in button switches
  /// straight back to any stored account without signing in again.
  /// </summary>
  public async void SwitchAccount()
                    {
                        if (supabase != null)
                            await supabase.AuthFlow.ParkSessionForSwitchAsync();

                        ResetToGuest();
                        pageManager.ChangeSignInPage();
                         pageManager.ChangeHomePage();
                    }
  /// <summary>Legacy button entry point: runs <see cref="DeleteAccountAsync"/> and shows its result.</summary>
  public async void Delete()
                      {
                          AuthResult result = await DeleteAccountAsync();
                          if (!result.Success && notificationManager != null)
                              notificationManager.String(result.Message);
                      }

  /// <summary>
  /// Permanently deletes the signed-in account on the server (see <see cref="AuthFlowController.DeleteAccountAsync"/>).
  /// Only after the server confirms success: removes this profile and its picture from the device,
  /// returns to Guest and opens the sign-in screen. Adventures and tasks are kept.
  /// </summary>
  public async Task<AuthResult> DeleteAccountAsync()
  {
      if (supabase == null || ID == GuestUserId)
          return AuthResult.Fail(AuthErrorKind.NotAuthenticated);

      string deletedUserId = ID;
      string profileImageID = NormalizeImageID(localDataBase.User_pull(deletedUserId)?.ProfileImageID);

      AuthResult result = await supabase.AuthFlow.DeleteAccountAsync();
      if (!result.Success)
          return result;

      DeleteLocalProfileImage(profileImageID);
      localDataBase.Image_Delete();
      localDataBase.Users_Delete_ActiveUser();
      ResetToGuest();
      Users_Pull_Image();
      pageManager.ChangeHomePage();
      pageManager.ChangeSignInPage();
      Debug.Log($"🗑 Account {deletedUserId} deleted; signed out to Guest.");
      return result;
  }

  /// <summary>Deletes a profile picture file from this device, if present.</summary>
  private void DeleteLocalProfileImage(string profileImageID)
  {
      if (string.IsNullOrEmpty(profileImageID))
          return;

      string imagePath = Path.Combine(localDataBase.filePathImages, profileImageID + ImageFileExtension);
      if (File.Exists(imagePath))
          File.Delete(imagePath);
      nativeGalleryManager.InvalidateCachedImage(profileImageID);
  }

  private const string GuestUserId = "0";
  private const string ActiveUserIdPrefKey = "ActiveUserID";
  private const string AdminStatus = "Admin";
  private const string EditingPrefKey = "editing";

  /// <summary>
  /// Sets DevMode and EditorMode from the loaded user's own status, resetting anything left over from the
  /// previous account: only "Admin" users get DevMode, signed-in users get EditorMode, Guest gets neither.
  /// Edit mode is also switched off when the account changed, so it never carries over to another account.
  /// </summary>
  private void ApplyUserRole(UsersTableData user, bool accountChanged)
  {
      bool isAdmin = user.Status == AdminStatus;
      bool isGuest = user.ID == GuestUserId;

      if (isAdmin)
          DevModeOn();
      else
          DevModeOff();

      EditorMode = isAdmin || !isGuest;
      if (accountChanged)
          PlayerPrefs.DeleteKey(EditingPrefKey);
  }

  /// <summary>Loads the Guest profile and clears the active user's runtime state (incl. Google Drive tokens).</summary>
  public void ResetToGuest()
  {
      PlayerPrefs.SetString(ActiveUserIdPrefKey, GuestUserId);
      LoadLocalUser(GuestUserId);
      ID = GuestUserId;
  }

  // public GameObject PickSwitchUser;
  //  public GameObject ProfilePickSwitchUser;

   public async void LoadLocalUser(string id)
        {
            // A stored ID never grants access by itself: non-guest profiles need the linked Supabase session.
            if (id != GuestUserId && (supabase == null || !supabase.AuthFlow.IsProfileAuthorized(id)))
            {
                Debug.LogWarning($"🔒 Auth: profile {id} requires signing in to its Supabase account; loading Guest.");
                id = GuestUserId;
                PlayerPrefs.SetString(ActiveUserIdPrefKey, GuestUserId);
            }
      
      
            if (!File.Exists(localDataBase.filePathUsers))
            {
                Debug.LogError($"Users.json not found at: {localDataBase.filePathUsers}");

                
                return;
            }
   localDataBase.Users_pull();
          
           var user = localDataBase.User_pull(id);
           

        if (user != null)
        {
             bool accountChanged = ID != user.ID;
             UpdateProfileID(user.ID);
            UpdateProfileName(user.Name);
             //ImageID = (user.ImageID);

            // if (user.GoogleMasterFolderID == null)
            // {
            //    // await supabase.ResolveOrCreateFolderPath("gaappDB");
            // }
         if (!bypassMode)
            {
                ApplyUserRole(user, accountChanged);
            }
            Users_Pull_Image();

            // Show this user's completed adventures on the board (cards may still show the previous user)
            localDataBase.RefreshAdventureBoardCompletion();

            // Upload any completions that were queued while offline
            if (supabase != null)
                supabase.User_Sync_Completed_IfPending();
            // Debug.Log($"Name: {user.Name}");
            // Debug.Log($"Status: {user.Status}");
            // Debug.Log($"Completed Tasks: {string.Join(", ", user.CompletedTasks ?? new List<string>())}");
            // Debug.Log($"Completed Adventures: {string.Join(", ", user.CompletedAdventures ?? new List<string>())}");
            // Debug.Log($"Scanned Tags: {string.Join(", ", user.ScannedTags ?? new List<string>())}");
            // Debug.Log($"Scanned Tags: {string.Join(", ", user.CreatedAdventures ?? new List<string>())}");
            // Debug.Log($"Name: {user. GoogleAccessToken}");
            // Debug.Log($"Name: {user. GoogleRefreshToken}");
            

        }
        else
        {
          
            Debug.LogWarning($"No user found with ID: {id}");
            if (id=="0")
            {
              await GenerateUserJsonAsArray();
            }
                 
                
             PlayerPrefs.SetString("ActiveUserID", "0");
             await GenerateUserJsonAsArray();
            LoadLocalUser("0");
            }

        }


    /// <summary>
    /// Quick sign-in to a profile stored on this device. Switches to that account using its stored
    /// Supabase session; asks the user to sign in only when no valid stored session exists.
    /// </summary>
    public async void LocalSignIn(string id)
    {
        if (supabase == null)
            return;

        AuthResult result = await supabase.AuthFlow.SwitchToStoredAccountAsync(id);
        if (!result.Success)
            return;

        pageManager.UNeedtoSave();
        pageManager.SignInOrUpPopUp.SetActive(false);
    }
    
   

    public void Push_GoogleAccessToken(string UserID, string Token)
    {

        var user = localDataBase.PullListFromFile<UsersTableData>(localDataBase.filePathUsers);

        if (string.IsNullOrWhiteSpace(Token))
        {
            Debug.LogWarning("⚠️ Provided name is null or empty. Cannot update user name.");
            return;
        }

        var targetUser = user.FirstOrDefault(t => t.ID == UserID);
        if (targetUser != null)
        {
            targetUser. GoogleAccessToken = Token;
            Debug.Log($"✏️ user '{UserID}' access token updated.");
        }
        else
        {
            Debug.LogWarning($"⚠️ user with ID '{UserID}' not found.");
            return;
        }
        localDataBase.PushListToFile(localDataBase.filePathUsers, user);
    }
    public void Push_GoogleRefreshToken(string UserID, string RefreshToken)
    {

        var user = localDataBase.PullListFromFile<UsersTableData>(localDataBase.filePathUsers);

        if (string.IsNullOrWhiteSpace(RefreshToken))
        {
            Debug.LogWarning("⚠️ Provided name is null or empty. Cannot update user name.");
            return;
        }

        var targetUser = user.FirstOrDefault(t => t.ID == UserID);
        if (targetUser != null)
        {
            targetUser.GoogleRefreshToken = RefreshToken;
            Debug.Log($"✏️ user '{UserID}' refresh token updated.");
        }
        else
        {
            Debug.LogWarning($"⚠️ user with ID '{UserID}' not found.");
            return;
        }
       
        localDataBase.PushListToFile(localDataBase.filePathUsers, user);
      
    }
       
     public void Push_MasterFileID( string UserID ,string MasterFolderID)
    {
       
    var user = localDataBase.PullListFromFile<UsersTableData>(localDataBase.filePathUsers);

    if (string.IsNullOrWhiteSpace(MasterFolderID))
    {
        Debug.LogWarning("⚠️ Provided name is null or empty. Cannot update user name.");
        return;
    }

    var targetUser = user.FirstOrDefault(t => t.ID == UserID);
    if (targetUser != null)
    {
      //  targetUser. GoogleSheetID = MasterFolderID;
        Debug.Log($"✏️ user '{UserID}' name updated to '{MasterFolderID}'.");
    }
    else
    {
        Debug.LogWarning($"⚠️ user with ID '{UserID}' not found.");
        return;
    }
      localDataBase.PushListToFile(localDataBase.filePathUsers, user);
}


//  public void Push_MasterFileID0()
//     {
//         supabase.User_Push_MasterFolder(ID, localDataBase.User_pull(ID)?.GoogleMasterFolderID); 
//     }
                        
    
    public async Task GenerateUserJsonAsArray()
{







    UsersTableData user = new UsersTableData
    {
    
        ID = "0",
        Name = "Guest",
        Status = "Guest",
        GoogleRefreshToken = "",
        GoogleAccessToken = "",
        Completed = new List<CompletedEntry>(),
        ToUpload = new List<string>(),
     
          
    };

    var userList = new List<UsersTableData> { user };

    string json = JsonConvert.SerializeObject(userList, Formatting.Indented);

    string filePathUsers = Path.Combine(Application.persistentDataPath, "Users.json");

    try
    {
        File.WriteAllText(filePathUsers, json);
        Debug.Log("User JSON array saved to: " + filePathUsers);
    }
    catch (System.Exception ex)
    {
        Debug.LogError("Failed to save user JSON array: " + ex.Message);
    }
  
}


   
 public void UserImage_pick(Image i)
    {
       
        nativeGalleryManager.PickImage(ID,i);
     



    }

public async Task UserImage_Confirm(Image i)
{
    localDataBase.Users_pull();
    var user = localDataBase.User_pull(ID);
 //await supabase.EnsureUserResources();
    
    if (NormalizeImageID(user.ProfileImageID) == null)
    {

        // IDGenerator.NewID() is called here; re-pull users so the local state is fresh.
        string newID = $"{ID}-{IDGenerator.NewID()}";
        localDataBase.Users_pull();
        user = localDataBase.User_pull(ID);
        user.ProfileImageID = newID;
        localDataBase.Users_Push();
        _ = supabase.User_UpdateProfileImageID(ID, newID);

    }

    // The picker always saves to the temp PNG ("2.png"); move it onto the stable ID ("2-1.png")
    // every time so a changed picture replaces the previous one.
    string profileImageID = NormalizeImageID(user.ProfileImageID);
    string tempPath   = Path.Combine(localDataBase.filePathImages, ID + ".png");
    string targetPath = Path.Combine(localDataBase.filePathImages, profileImageID + ".png");
    if (File.Exists(tempPath) && tempPath != targetPath)
    {
        if (File.Exists(targetPath)) File.Delete(targetPath);
        File.Move(tempPath, targetPath);
    }
    nativeGalleryManager.InvalidateCachedImage(profileImageID);

    foreach (Image g in ProfileImages)
        g.sprite = i.sprite;

    bool uploaded = await supabase.Image_Upload_Async(profileImageID);
    notificationManager.String(uploaded ? "Uploaded" : "Upload failed");
    
}




    /// <summary>
    /// Shows the active user's local profile image on every profile Image.
    /// Falls back to the default sprite until the file is on disk; each Image is registered
    /// with NativeGalleryManager so it updates automatically once the file is loaded or downloaded.
    /// </summary>
    public void Users_Pull_Image()
    {
        var user = localDataBase.User_pull(ID);
        string profileImageID = NormalizeImageID(user?.ProfileImageID);

        foreach (Image profileImage in ProfileImages)
        {
            if (profileImage == null)
                continue;

            profileImage.sprite = DefaultProfileSprite;
            if (!string.IsNullOrEmpty(profileImageID))
                nativeGalleryManager.Pull_ImageToUI(profileImageID, profileImage);
        }
    }

    /// <summary>
    /// Downloads the active user's profile image from Supabase Storage (skipped by ETag when unchanged)
    /// and refreshes every profile Image with it. Call after login.
    /// </summary>
    public async Task Users_Pull_ProfileImageAsync()
    {
        var user = localDataBase.User_pull(ID);
        string profileImageID = NormalizeImageID(user?.ProfileImageID);
        if (string.IsNullOrEmpty(profileImageID))
        {
            Users_Pull_Image();
            return;
        }

        // Profile images are stored in the user's own folder: images/<ID>/<profileImageID>.png
        await supabase.Image_Download_Async(profileImageID, new[] { ID });

        // The file on disk may have been replaced, so drop the cached sprite before re-applying.
        nativeGalleryManager.InvalidateCachedImage(profileImageID);
        Users_Pull_Image();
    }

    private const string ImageFileExtension = ".png";

    /// <summary>
    /// Cleans an image ID read from the database: trims whitespace/new lines and removes a trailing
    /// ".png", because the storage and local file code append the extension themselves.
    /// Returns null when nothing usable is left.
    /// </summary>
    public static string NormalizeImageID(string rawImageID)
    {
        if (string.IsNullOrWhiteSpace(rawImageID))
            return null;

        string imageID = rawImageID.Trim();
        if (imageID.EndsWith(ImageFileExtension, StringComparison.OrdinalIgnoreCase))
            imageID = imageID.Substring(0, imageID.Length - ImageFileExtension.Length);

        return string.IsNullOrEmpty(imageID) ? null : imageID;
    }





 

    








 
}