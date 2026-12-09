using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>
/// Supabase backend: uploads/downloads adventures, tasks, task components (PostgREST tables)
/// and images (Supabase Storage). Mirrors the upload/download flow of the Google script.
/// Table names match the Google sheet names and column names match the JsonProperty names.
/// </summary>
public class Supabase : MonoBehaviour
{
    #region References & Config

    [Header("References")]
    public Local local;
    public PageManager pageManager;
    public NotificationManager notificationManager;
    public UserManager userManager;

    [Header("Sign In UI")]
    [Tooltip("Sign-in popup, closed after a successful sign-in.")]
    public GameObject SignInPopUp;
    [Tooltip("Optional spinner shown while Google sign-in is running.")]
    public GameObject SignInSpinner;
    [Tooltip("Optional button hidden while Google sign-in is running.")]
    public GameObject SignInButton;

    [Header("Sign Up UI")]
    public GameObject SignUpPopUp;
    public TMP_InputField GoogleSignUpName;
    public TMP_Text GoogleSignUpText;
    public TMP_Text GoogleSignUpEmail;
    public TMP_Text SignUpText;

    [Header("Supabase Project")]
    [Tooltip("Project URL, e.g. https://xyzcompany.supabase.co")]
    public string supabaseUrl = "https://moqimxvxrtacectjpssa.supabase.co";
    [Tooltip("Project publishable key. Sent ONLY in the 'apikey' header, never as a bearer token.")]
    public string supabaseAnonKey = "sb_publishable_LQtTM47_vnpuvaIRpFqLEA_uTMWWTGL";
    [Tooltip("Public Storage bucket that stores the images.")]
    public string imagesBucket = "images";

    
    // Table names (identical to the Google sheet names).
    private const string AdventuresTable = "Adventures";
    private const string TasksTable = "Tasks";
    private const string TextBoxesTable = "TC_TextBoxes";
    private const string UrlsTable = "TC_URLs";
    private const string ImagesTable = "TC_Images";
    private const string LocksTable = "TC_Locks";
    private const string PasswordsTable = "TC_Passwords";
    private const string DragNDropsTable = "TC_DragNDrops";
    // Combined view over Users + UserProfiles (writes routed by INSTEAD OF triggers on the server).
    private const string UsersTable = "UsersView";
    // The Completed list is read and written directly in the UserProfiles table (row keyed by GAAPP ID).
    private const string CompletedTable = "UserProfiles";
    private const string DeletedUserIdsTable = "DeletedUserIDs";
    // App button links (ID -> URL), editable in the Supabase dashboard without a new build.
    private const string AppLinksTable = "AppLinks";
    private const string AppLinkUrlColumnName = "URL";
    private const string AppLinkCachePrefKeyPrefix = "AppLink_";
    private const string AppLinkUnavailableMessage = "Link unavailable";

    // Users table column names (PascalCase, quoted in Postgres).
    private const string NameColumnName = "Name";
    private const string EmailColumnName = "Email";
    private const string StatusColumnName = "Status";
    private const string CompletedColumnName = "Completed";
    private const string GoogleSheetIdColumnName = "GoogleSheetID";
    private const string GoogleMasterFolderIdColumnName = "GoogleMasterFolderID";
    private const string GoogleImagesIdColumnName = "GoogleImagesID";
    private const string ProfileImageIdColumnName = "ProfileImageID";
    private const string CompletedTasksColumnName = "CompletedTasks";
    private const string CompletedTaskComponentsColumnName = "CompletedTaskComponents";
    private const string CompletedAdventuresColumnName = "CompletedAdventures";

    // Users select lists (mirror the Hasura GraphQL selections).
    private const string UserPullColumns = "ID,Name,Status,Completed,Email,ProfileImageID";
    private const string GaappUserPullColumns = "ID,Name,Status,Completed,Email";
    private const string UserSnapshotColumns = "ID,Name,GoogleSheetID";
    private const string CompletedListsColumns = "Completed,CompletedTasks,CompletedTaskComponents,CompletedAdventures";

    // PostgREST headers & operators.
    private const string PreferHeaderName = "Prefer";
    private const string PreferReturnRepresentation = "return=representation";
    private const string HttpVerbPatch = "PATCH";
    private const string EqualsOperator = "eq.";
    private const string OrderByIdAscending = "order=ID.asc";
    private const string LimitOne = "limit=1";

    // User progress / sign-up.
    private const string ActiveUserIdPrefKey = "ActiveUserID";
    private const string GuestNameUpper = "Guest";
    private const string GuestNameLower = "guest";
    private const string SignUpButtonText = "Sign Up";
    private const string SignUpInProgressText = "Making an account";
    private const string SignUpFailedText = "Sign up failed, please try again";
    private const string GuestUserId = "0";

    // Component reference types ("Type,ID" entries in TasksTableData.Components).
    private const string TaskReferencePrefix = "Task,";
    private const string ComponentTypeTextBox = "TextBox";
    private const string ComponentTypeUrl = "URL";
    private const string ComponentTypeImage = "Image";
    private const string ComponentTypeLock = "Lock";
    private const string ComponentTypePassword = "Password";
    private const string ComponentTypeDragNDrop = "DragNDrop";
    /// <summary>Hidden components have no data table; their conditions live in the task's Hidden column.</summary>
    private const string ComponentTypeHidden = Local.HiddenComponentTypeName;

    private const char ComponentReferenceSeparator = ',';
    private const char IdUserSeparator = '-';
    private const string IdColumnName = "ID";
    private const string EditersColumnName = "Editers";
    private const string TagsColumnName = "Tags";
    private const char TagInputSeparator = ',';
    private const string PostgrestContainsOperator = "cs";  // jsonb @> (contains)
    private const string LastUpdatedColumnName = "LastUpdated";
    private const string AllColumns = "*";
    private const string SyncColumns = IdColumnName + "," + LastUpdatedColumnName;
    private const string UpToDateMessage = "Up To date";
    private const string UploadFailedMessage = "Upload failed";

    private const string RestPath = "/rest/v1/";
    private const string ClaimUserRpcPath = "/rest/v1/rpc/claim_gaapp_user";
    private const string DeleteAccountFunctionPath = "/functions/v1/delete-account";
    private const string DeleteAccountRequestBody = "{}";
    private const string FunctionErrorMessageField = "message";
    private const string FunctionSuccessField = "success";
    private const long HttpNotFoundCode = 404;
    private const string SupabaseUserAuthColumnName = "SupabaseUserAuth";
    private const string OwnerColumnName = "Owner";
    private const string OwnerAuthIdColumnName = "owner_auth_id";
    private const string NotSignedInResponseText = "Not signed in: authenticated request blocked.";
    private const string SignInToUploadMessage = "Sign in to upload";
    private const string JwtExpiredMarker = "jwt expired";
    private const int HttpUnauthorized = 401;
    private const string StorageObjectPath = "/storage/v1/object/";
    private const string StoragePublicObjectPath = "/storage/v1/object/public/";
    private const string ImageFileExtension = ".png";
    private const string ImageContentType = "image/png";
    private const string JsonContentType = "application/json";
    private const string ImageCacheControl = "max-age=0";
    private const string ImageSyncFileName = "supabase_image_sync.json";

    private const int HttpNotModified = 304;
    private const int HttpNotFound = 404;
    private const int HttpBadRequest = 400;
    private const string StorageFolderSeparator = "/";
    private const string StorageNotFoundStatusMarker = "\"statusCode\":\"404\"";
    private const int MaxIdsPerQuery = 50;
#if UNITY_WEBGL && !UNITY_EDITOR
    private const int MaxConcurrentRequests = 6;
#else
    private const int MaxConcurrentRequests = 10;
#endif
    private const int MaxImageDownloadAttempts = 3;
    private const float ImageDownloadRetryDelaySeconds = 0.5f;

    // Main-thread request counter (SemaphoreSlim hangs on WebGL because it releases waiters via the thread pool).
    private int activeRequestCount;
    private int spinnerUsers;

    // Completed-list background sync state (see User_Sync_Completed_async).
    private bool completedSyncInProgress;
    private bool completedSyncRequested;

    // Supabase Auth lives in SupabaseAuth (tokens) and AuthFlowController (GAAPP user linking).
    private SupabaseAuth auth;
    private AuthFlowController authFlow;

    #endregion

    #region Auth Components

    /// <summary>Centralized Supabase Auth client (owns the user's access/refresh tokens).</summary>
    public SupabaseAuth Auth
    {
        get { EnsureAuthComponents(); return auth; }
    }

    /// <summary>Connects Supabase Auth sessions to GAAPP numeric user profiles.</summary>
    public AuthFlowController AuthFlow
    {
        get { EnsureAuthComponents(); return authFlow; }
    }

    private void Awake() => EnsureAuthComponents();

    /// <summary>Finds or adds the auth components on this GameObject so no scene wiring is required.</summary>
    private void EnsureAuthComponents()
    {
        if (auth == null)
        {
            auth = GetComponent<SupabaseAuth>();
            if (auth == null)
                auth = gameObject.AddComponent<SupabaseAuth>();
            auth.Configure(supabaseUrl, supabaseAnonKey, this);
        }
        if (authFlow == null)
        {
            authFlow = GetComponent<AuthFlowController>();
            if (authFlow == null)
                authFlow = gameObject.AddComponent<AuthFlowController>();
            authFlow.Initialize(this);
        }
    }

    #endregion

    #region Adventure

    #region Upload

    /// <summary>Button wrapper: uploads an adventure with all its tasks, components and images.</summary>
    public void Adventure_Upload(string ID) => _ = Adventure_Upload_Async(ID);

    /// <summary>Button wrapper: uploads the currently active adventure.</summary>
    public void Adventure_Upload_Active() => _ = Adventure_Upload_Active_Async();

    /// <summary>Uploads the currently active adventure while showing the loading spinner.</summary>
    public async Task Adventure_Upload_Active_Async()
    {
        SetSpinner(true);
        try { await Adventure_Upload_Async(local.activeAdventureID); }
        finally { SetSpinner(false); }
    }

    /// <summary>
    /// Uploads an adventure with all of its tasks and components, then the adventure row
    /// and its cover image (the image is skipped automatically when unchanged).
    /// </summary>
    public async Task Adventure_Upload_Async(string ID)
    {
        if (string.IsNullOrWhiteSpace(ID))
            return;
        if (!EnsureSignedInForCloudWrite(nameof(Adventure_Upload_Async)))
            return;

        local.Adventures_Pull();
        string rootTaskID = local.Adventure_RootTaskID(ID);
        List<string> taskIds = GetAllTasks(rootTaskID);
        taskIds.Add(rootTaskID);

        // Include the info task tree in the same upload so it is not sent twice.
        taskIds.AddRange(GetInfoTaskTree(local.Adventure_Pull(ID)));
        // Only publish the adventure row when its tasks were accepted, so other devices never sync a half-uploaded adventure.
        if (!await Task_Upload_Async(taskIds))
        {
            Debug.LogError($"❌ Supabase.Adventure_Upload_Async: tasks of adventure '{ID}' were rejected; adventure row not uploaded.");
            return;
        }

        await Adventure_Snapshot_Upload_Async(ID, includeInfoTask: false);
    }

    /// <summary>
    /// Uploads the adventure row and its cover image. When <paramref name="includeInfoTask"/> is true,
    /// the adventure's info task (with its child tasks, components and images) is uploaded as well.
    /// </summary>
    public async Task Adventure_Snapshot_Upload_Async(string ID, bool includeInfoTask = false)
    {
        if (!EnsureSignedInForCloudWrite(nameof(Adventure_Snapshot_Upload_Async)))
            return;

        local.Adventures_Pull();
        var adventure = local.Adventure_Pull(ID);
        if (adventure == null)
        {
            Debug.LogWarning($"⚠️ Supabase.Adventure_Snapshot_Upload_Async: adventure '{ID}' not found.");
            return;
        }

        // Bump LastUpdated so other devices (Adventures_Sync_Async) detect the change.
        // It is saved locally only after the server accepts the row, so a failed upload
        // never makes this device's adventure look outdated (which would re-download over local edits).
        long previousLastUpdated = adventure.LastUpdated;
        long newLastUpdated = local.StanderTimeStamp();
        adventure.LastUpdated = newLastUpdated;
        Task<bool> adventureRowUpload = Rows_Upload(new List<AdventuresTableData> { adventure }, AdventuresTable);

        var uploads = new List<Task> { adventureRowUpload };

        if (!string.IsNullOrWhiteSpace(adventure.ImageID))
            uploads.Add(Image_Upload_Async(adventure.ImageID));

        if (includeInfoTask)
        {
            List<string> infoTaskIds = GetInfoTaskTree(adventure);
            if (infoTaskIds.Count > 0)
                uploads.Add(Task_Upload_Async(infoTaskIds));
        }

        await Task.WhenAll(uploads);

        if (adventureRowUpload.Result)
        {
            local.Adventure_Push_LastUpdateded(ID, newLastUpdated);
        }
        else
        {
            adventure.LastUpdated = previousLastUpdated;
            Debug.LogError($"❌ Supabase.Adventure_Snapshot_Upload_Async: adventure '{ID}' row was rejected; local LastUpdated kept unchanged.");
        }
    }

    /// <summary>
    /// Returns the adventure's info task ID plus all of its nested child task IDs
    /// (from the local database), or an empty list when the adventure has no info task.
    /// </summary>
    private List<string> GetInfoTaskTree(AdventuresTableData adventure)
    {
        var infoTaskIds = new List<string>();
        if (adventure == null || string.IsNullOrWhiteSpace(adventure.InfoTaskID))
            return infoTaskIds;

        string infoTaskId = adventure.InfoTaskID.Trim();
        local.Tasks_Pull();
        infoTaskIds.Add(infoTaskId);
        infoTaskIds.AddRange(GetAllTasks(infoTaskId));
        return infoTaskIds;
    }

    #endregion

    #region Download



    /// <summary>Button wrapper: downloads an adventure snapshot, its tasks and components.</summary>
    public void Adventure_Download(string id) => _ = Adventures_Download_Async(new List<string> { id });

    /// <summary>Button wrapper: downloads only the adventure snapshot (row + image).</summary>
    public void Adventure_Download_Snapshot(string ID) => _ = Adventure_Download_Snapshots_Async(new List<string> { ID });

    /// <summary>Downloads the adventure snapshots plus all of their tasks and components.</summary>
    public async Task Adventures_Download_Async(List<string> adventureIds)
    {
        if (adventureIds == null || adventureIds.Count == 0)
            return;

        SetSpinner(true);
        try
        {
            // Sequential: the snapshot step also downloads info tasks, and both steps write the local task files.
            // The snapshot must come first so each adventure's root Task is known.
            await Adventure_Download_Snapshots_Async(adventureIds, includeInfoTask: true);

            var allTaskIds = new List<string>();
            var visitedTasks = new HashSet<string>();

            foreach (string id in adventureIds)
            {
                string rootTaskID = local.Adventure_RootTaskID(id);
                allTaskIds.Add(rootTaskID);
                GetAllTasksRecursive(rootTaskID, allTaskIds, visitedTasks);
            }

            await TasksAndComponents_Download_Async(allTaskIds);
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>
    /// Downloads multiple adventure rows and their images, saves them locally,
    /// and adds/refreshes each adventure on the adventure board.
    /// When <paramref name="includeInfoTask"/> is true, each adventure's info task
    /// (with its child tasks and components) is re-downloaded as well.
    /// </summary>
    public async Task Adventure_Download_Snapshots_Async(List<string> adventureIds, bool includeInfoTask = false)
    {
        if (adventureIds == null || adventureIds.Count == 0)
            return;

        SetSpinner(true);
        try
        {
            local.Adventures_Pull();

            List<string> distinctIds = adventureIds.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct().ToList();
            List<JObject> rows = await Rows_Download(AdventuresTable, distinctIds);

            var downloadedById = new Dictionary<string, AdventuresTableData>();
            foreach (JObject row in rows)
            {
                var adventure = RowToObject<AdventuresTableData>(row);
                if (adventure != null && !string.IsNullOrWhiteSpace(adventure.ID))
                    downloadedById[adventure.ID] = adventure;
            }

            var imageDownloads = new List<Task>();
            var requestedImageIds = new HashSet<string>();
            // Adventures that are new or changed on Supabase; only their info tasks are force-refreshed.
            var changedAdventureIds = new HashSet<string>();

            foreach (string adventureId in distinctIds)
            {
                if (!downloadedById.TryGetValue(adventureId, out var adventure))
                {
                    Debug.LogWarning($"⚠️ Supabase: adventure '{adventureId}' not found.");
                    continue;
                }

                // Clean IDs saved with stray whitespace/newlines so local lookups match.
                adventure.InfoTaskID = adventure.InfoTaskID?.Trim();

                // Keep the local-only download flag.
                var existing = local.AdventuresJson.FirstOrDefault(a => a.ID == adventure.ID);
                if (existing != null)
                    adventure.DownLoaded = existing.DownLoaded;
                if (existing == null || existing.LastUpdated != adventure.LastUpdated)
                    changedAdventureIds.Add(adventure.ID);

                UpsertById(local.AdventuresJson, adventure);
                Adventure_Board_AddOrUpdate(adventure);

                if (!string.IsNullOrWhiteSpace(adventure.ImageID) && requestedImageIds.Add(adventure.ImageID))
                    imageDownloads.Add(Image_Download_Async(adventure.ImageID, ImageOwnerFolders(adventure.Owner, adventure.Editers)));
            }

            local.Adventures_Push();

            if (includeInfoTask)
            {
                // Changed adventures re-download their info task; unchanged ones only
                // fetch it when it (or one of its child tasks) is not stored locally yet.
                var infoTasksToRefresh = new List<string>();
                var infoTasksToFetch = new List<string>();

                foreach (var adventure in downloadedById.Values)
                {
                    if (string.IsNullOrWhiteSpace(adventure.InfoTaskID))
                        continue;

                    if (changedAdventureIds.Contains(adventure.ID))
                        infoTasksToRefresh.Add(adventure.InfoTaskID);
                    else if (!IsTaskTreeStoredLocally(adventure.InfoTaskID))
                        infoTasksToFetch.Add(adventure.InfoTaskID);
                }

                // Sequential: both calls write the same local task files.
                if (infoTasksToRefresh.Count > 0)
                    await TasksAndComponents_Download_Async(infoTasksToRefresh.Distinct().ToList(), forceRefresh: true);
                if (infoTasksToFetch.Count > 0)
                    await TasksAndComponents_Download_Async(infoTasksToFetch.Distinct().ToList());
            }

            await Task.WhenAll(imageDownloads);

            // Reapply the saved board size to the new or updated cards.
            local.cellSizerController.refresh();
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.Adventure_Download_Snapshots_Async: {ex.Message}\n{ex.StackTrace}");
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>Button wrapper: downloads snapshots of adventures that have the given tag.</summary>
    public void Adventure_Download_Snapshots_ByTags(string tag) =>
        _ = Adventure_Download_Snapshots_ByTags_Async(new List<string> {tag});

    /// <summary>Downloads snapshots of adventures that have any of the given tags. Accepts one or many tags.</summary>
    public Task<List<string>> Adventure_Download_Snapshots_ByTags_Async(List<string> tags) =>
        Adventure_Download_Snapshots_ByTags_Async((IEnumerable<string>)tags, false);

    /// <summary>
    /// Downloads snapshots (row + image) of every adventure that matches the tags.
    /// When <paramref name="matchAllTags"/> is true, an adventure must have every tag; otherwise any tag is enough.
    /// Returns the IDs of the downloaded adventures.
    /// </summary>
    public async Task<List<string>> Adventure_Download_Snapshots_ByTags_Async(IEnumerable<string> tags, bool matchAllTags = false)
    {
        List<string> cleanTags = tags?
            .Where(tag => !string.IsNullOrWhiteSpace(tag))
            .Select(tag => tag.Trim())
            .Distinct()
            .ToList() ?? new List<string>();

        if (cleanTags.Count == 0)
        {
            Debug.LogWarning("⚠️ Supabase.Adventure_Download_Snapshots_ByTags_Async: no tags provided.");
            return new List<string>();
        }

        SetSpinner(true);
        try
        {
            List<string> adventureIds = await Adventure_IDs_Download_ByTags(cleanTags, matchAllTags);
            if (adventureIds.Count == 0)
            {
                Debug.Log($"Supabase: no adventures found for tags [{string.Join(", ", cleanTags)}].");
                return adventureIds;
            }

            await Adventure_Download_Snapshots_Async(adventureIds);
            return adventureIds;
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.Adventure_Download_Snapshots_ByTags_Async: {ex.Message}\n{ex.StackTrace}");
            return new List<string>();
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>Gets the IDs of the adventures whose Tags column matches the given tags.</summary>
    private async Task<List<string>> Adventure_IDs_Download_ByTags(List<string> tags, bool matchAllTags)
    {
        // Tags is a jsonb array column, so use "contains" (@>) with a JSON array.
        string filter;
        if (matchAllTags || tags.Count == 1)
        {
            // Must contain every tag: Tags=cs.["a","b"]
            string tagsJson = JsonConvert.SerializeObject(tags);
            filter = $"{TagsColumnName}={PostgrestContainsOperator}.{Uri.EscapeDataString(tagsJson)}";
        }
        else
        {
            // Contains any tag: or=(Tags.cs.["a"],Tags.cs.["b"]) - values quoted/escaped for PostgREST.
            IEnumerable<string> conditions = tags.Select(tag =>
            {
                string singleTagJson = JsonConvert.SerializeObject(new[] { tag });
                string quotedValue = "\"" + singleTagJson.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
                return $"{TagsColumnName}.{PostgrestContainsOperator}.{quotedValue}";
            });
            filter = $"or={Uri.EscapeDataString("(" + string.Join(",", conditions) + ")")}";
        }

        string url = $"{supabaseUrl.TrimEnd('/')}{RestPath}{AdventuresTable}?select={IdColumnName}&{filter}";

        var response = await Send(UnityWebRequest.kHttpVerbGET, url, null, null, null, SupabaseRequestAccess.Public);
        if (!response.Success)
        {
            Debug.LogError($"❌ Supabase: tag search in '{AdventuresTable}' failed: {response.Code} {response.Text}");
            return new List<string>();
        }

        return JArray.Parse(response.Text)
            .OfType<JObject>()
            .Select(row => row.Value<string>(IdColumnName))
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .ToList();
    }

    /// <summary>Button wrapper: re-downloads every local adventure that changed on Supabase.</summary>
    public void Adventures_Sync() => _ = Adventures_Sync_Async();

    /// <summary>
    /// Compares each local adventure's LastUpdated with Supabase and re-downloads the ones that differ.
    /// The snapshot (row + image) is always refreshed; adventures marked as downloaded also get
    /// their tasks and components re-downloaded. Returns the IDs of the updated adventures.
    /// </summary>
    public async Task<List<string>> Adventures_Sync_Async()
    {
        SetSpinner(true);
        try
        {
            local.Adventures_Pull();
            Dictionary<string, AdventuresTableData> localById = local.AdventuresJson
                .Where(adventure => adventure != null && !string.IsNullOrWhiteSpace(adventure.ID))
                .GroupBy(adventure => adventure.ID)
                .ToDictionary(group => group.Key, group => group.First());

            if (localById.Count == 0)
            {
                Debug.Log("Supabase.Adventures_Sync_Async: no local adventures to sync.");
                return new List<string>();
            }

            // Only fetch ID + LastUpdated to keep the check light.
            List<JObject> remoteRows = await Rows_Download(AdventuresTable, localById.Keys, SyncColumns);

            var outdatedIds = new List<string>();
            foreach (JObject row in remoteRows)
            {
                string id = row.Value<string>(IdColumnName);
                if (string.IsNullOrWhiteSpace(id) || !localById.TryGetValue(id, out var localAdventure))
                    continue;

                long remoteLastUpdated = row.Value<long?>(LastUpdatedColumnName) ?? 0;
                if (remoteLastUpdated != localAdventure.LastUpdated)
                {
                    Debug.Log($"🔄 Supabase: UPDATE — {id} | remote: {remoteLastUpdated} | local: {localAdventure.LastUpdated}");
                    outdatedIds.Add(id);
                }
            }

            if (outdatedIds.Count > 0)
            {
                List<string> downloadedIds = outdatedIds.Where(id => localById[id].DownLoaded == true).ToList();

                // Sequential: the snapshot step also downloads info tasks, and both steps write the local task files.
                await Adventure_Download_Snapshots_Async(outdatedIds, includeInfoTask: true);
                List<string> downloadedRootTaskIds = downloadedIds.Select(local.Adventure_RootTaskID).Distinct().ToList();
                await TasksAndComponents_Download_Async(downloadedRootTaskIds, forceRefresh: true);
            }

            Debug.Log($"✅ Supabase: sync complete. {outdatedIds.Count} adventure(s) updated.");
            notificationManager?.String(UpToDateMessage);
            return outdatedIds;
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.Adventures_Sync_Async: {ex.Message}\n{ex.StackTrace}");
            return new List<string>();
        }
        finally
        {
            SetSpinner(false);
        }
    }

    private const string AdventureOpenUrlPrefix = "https://gatewayadventure.app/?adventure/open/";

    /// <summary>Adds the adventure card to the board, or refreshes it if it already exists.</summary>
    private void Adventure_Board_AddOrUpdate(AdventuresTableData adventure)
    {
        if (adventure == null)
            return;

        AdventureScript card = null;
        foreach (Transform child in local.AdventuresContaner)
        {
            var existingCard = child.GetComponent<AdventureScript>();
            if (existingCard != null && existingCard.ID == adventure.ID)
            {
                card = existingCard;
                break;
            }
        }

        if (card == null)
            card = Instantiate(local.adventurePrefab, local.AdventuresContaner).GetComponent<AdventureScript>();

        card.gameObject.name = adventure.Name;

        if (adventure.ColorTheme != null && adventure.ColorTheme.Count > 0)
        {
            card.themeController.colors = adventure.ColorTheme.Select((hex, i) =>
                ColorUtility.TryParseHtmlString(hex, out var color) ? color : i == 0 ? Color.white : Color.black
            ).ToArray();
            card.themeController.ChangeTheme();
        }

        card.Name = adventure.Name;
        card.NameTMP.text = adventure.Name;
        card.ID = adventure.ID;
        card.IDTMP.text = adventure.ID;
        card.ImageID = adventure.ImageID;
        card.lastUpdateded = adventure.LastUpdated;
        card.InfoTaskID = adventure.InfoTaskID;
    
        local.nativeGalleryManager.Pull_ImageToUI(adventure.ImageID, card.Image);
        local.qrGenerator.GenerateQRCodeImage(AdventureOpenUrlPrefix + adventure.ID, card.Code);

        bool isDownloaded = adventure.DownLoaded == true;
        card.downloadimage.SetActive(isDownloaded);
        card.DownLoaded = isDownloaded;

        card.populatAdventureInfo();

        card.SetCompleted(local.HasCompletedAdventure(adventure.ID));
    }



     public void Adventure_Download_Snapshot(TMP_InputField id) => Adventure_Download_Snapshot(id.text);

    #endregion

    #endregion

    #region Tasks

    #region Upload

    /// <summary>Button wrapper: uploads one task with its components.</summary>
    public void Task_Upload(string ID) => _ = Task_Upload_Async(new List<string> { ID });

    /// <summary>
    /// True when the task and every nested child task are stored locally,
    /// meaning the task can be opened without downloading anything.
    /// </summary>
    public bool IsTaskTreeStoredLocally(string taskID)
    {
        if (string.IsNullOrWhiteSpace(taskID))
            return false;

        string cleanTaskId = taskID.Trim();
        local.Tasks_Pull();
        if (local.Task_Pull(cleanTaskId) == null)
            return false;

        return GetAllTasks(cleanTaskId).All(childId => local.Task_Pull(childId) != null);
    }

    /// <summary>Returns all nested child task IDs of a task (from the local database).</summary>
    public List<string> GetAllTasks(string taskID)
    {
        var allTaskIds = new List<string>();
        GetAllTasksRecursive(taskID, allTaskIds, new HashSet<string>());
        return allTaskIds;
    }

    /// <summary>Recursively collects child task IDs referenced as "Task,ID" components.</summary>
    public void GetAllTasksRecursive(string taskID, List<string> allTaskIds, HashSet<string> visitedTasks)
    {
        if (!visitedTasks.Add(taskID))
            return;

        var task = local.Task_Pull(taskID);
        if (task?.Components == null)
            return;

        foreach (string component in task.Components)
        {
            if (component == null || !component.StartsWith(TaskReferencePrefix))
                continue;

            string childID = component.Substring(TaskReferencePrefix.Length);
            if (visitedTasks.Contains(childID))
                continue;

            allTaskIds.Add(childID);
            GetAllTasksRecursive(childID, allTaskIds, visitedTasks);
        }
    }

    /// <summary>
    /// Uploads the given tasks, all components they reference, and every image
    /// used by Image and DragNDrop components.
    /// </summary>
    /// <returns>True only when every task and component row was accepted by Supabase.</returns>
    public async Task<bool> Task_Upload_Async(List<string> IDs)
    {
        if (IDs == null || IDs.Count == 0)
            return false;
        if (!EnsureSignedInForCloudWrite(nameof(Task_Upload_Async)))
            return false;

        try
        {
            local.Tasks_Pull();

            var tasks = new List<TasksTableData>();
            var componentIdsByType = new Dictionary<string, HashSet<string>>();

            foreach (string taskID in IDs.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct())
            {
                var task = local.Task_Pull(taskID);
                if (task == null)
                {
                    Debug.LogWarning($"⚠️ Supabase: task not found locally: {taskID}");
                    continue;
                }

                tasks.Add(task);

                if (task.Components == null)
                    continue;

                foreach (string reference in task.Components)
                {
                    if (!TryParseReference(reference, out string type, out string componentID))
                        continue;

                    if (!componentIdsByType.TryGetValue(type, out var ids))
                        componentIdsByType[type] = ids = new HashSet<string>();
                    ids.Add(componentID);
                }
            }

            var rowUploads = new List<Task<bool>>();
            if (tasks.Count > 0)
                rowUploads.Add(Rows_Upload(tasks, TasksTable));

            HashSet<string> Ids(string type) =>
                componentIdsByType.TryGetValue(type, out var ids) ? ids : new HashSet<string>();

            local.TC_URLs_Pull();
            local.TC_Password_Pull();
            local.TC_Images_Pull();
            local.TC_TextBoxs_Pull();
            local.TC_Locks_Pull();
            local.TC_DragNDrops_Pull();

            rowUploads.Add(Rows_Upload(PullAll(Ids(ComponentTypeUrl), local.TC_URL_pull), UrlsTable));
            rowUploads.Add(Rows_Upload(PullAll(Ids(ComponentTypePassword), local.TC_Password_pull), PasswordsTable));
            rowUploads.Add(Rows_Upload(PullAll(Ids(ComponentTypeTextBox), local.TC_TextBox_pull), TextBoxesTable));
            rowUploads.Add(Rows_Upload(PullAll(Ids(ComponentTypeLock), local.TC_Lock_pull), LocksTable));

            var images = PullAll(Ids(ComponentTypeImage), local.TC_Image_Pull);
            var dragNDrops = PullAll(Ids(ComponentTypeDragNDrop), local.TC_DragNDrop_Pull);
            rowUploads.Add(Rows_Upload(images, ImagesTable));
            rowUploads.Add(Rows_Upload(dragNDrops, DragNDropsTable));

            // Image files used by components.
            var imageIds = new HashSet<string>();
            foreach (var image in images)
                AddIfNotEmpty(imageIds, image.ImageID);
            foreach (var dragNDrop in dragNDrops)
            {
                AddIfNotEmpty(imageIds, dragNDrop.BoardImageID);
                dragNDrop.PinImageIDs?.ForEach(id => AddIfNotEmpty(imageIds, id));
            }
            var imageUploads = imageIds.Select(Image_Upload_Async).ToList();

            bool[] rowResults = await Task.WhenAll(rowUploads);
            await Task.WhenAll(imageUploads);

            if (rowResults.All(succeeded => succeeded))
            {
                Debug.Log($"✅ Supabase: task upload complete. {tasks.Count} task(s) processed.");
                return true;
            }

            Debug.LogError($"❌ Supabase: task upload incomplete. {rowResults.Count(succeeded => !succeeded)} table upload(s) were rejected (see errors above).");
            notificationManager?.String(UploadFailedMessage);
            return false;
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.Task_Upload_Async: {ex.Message}\n{ex.StackTrace}");
            notificationManager?.String(UploadFailedMessage);
            return false;
        }
    }

    /// <summary>Button wrapper: uploads only the task row (no components, child tasks or images).</summary>
    public void Task_Snapshot_Upload(string ID) => _ = Task_Snapshot_Upload_Async(new List<string> { ID });

    /// <summary>
    /// Uploads only the given task rows to the Tasks table.
    /// Referenced components, child tasks and images are NOT uploaded.
    /// </summary>
    /// <returns>True when the task rows were accepted by Supabase.</returns>
    public async Task<bool> Task_Snapshot_Upload_Async(List<string> IDs)
    {
        if (IDs == null || IDs.Count == 0)
            return false;
        if (!EnsureSignedInForCloudWrite(nameof(Task_Snapshot_Upload_Async)))
            return false;

        try
        {
            local.Tasks_Pull();

            var tasks = new List<TasksTableData>();
            foreach (string taskID in IDs.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct())
            {
                var task = local.Task_Pull(taskID);
                if (task == null)
                {
                    Debug.LogWarning($"⚠️ Supabase.Task_Snapshot_Upload_Async: task not found locally: {taskID}");
                    continue;
                }
                tasks.Add(task);
            }

            if (tasks.Count == 0)
                return false;

            if (!await Rows_Upload(tasks, TasksTable))
            {
                notificationManager?.String(UploadFailedMessage);
                return false;
            }

            Debug.Log($"✅ Supabase: task snapshot upload complete. {tasks.Count} task(s) uploaded.");
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.Task_Snapshot_Upload_Async: {ex.Message}\n{ex.StackTrace}");
            notificationManager?.String(UploadFailedMessage);
            return false;
        }
    }

    /// <summary>
    /// Uploads the given tasks (with components and images) and, only if that succeeded, marks their
    /// adventures as updated so other devices re-download the changed tasks on their next sync.
    /// </summary>
    public async Task Task_Upload_And_Mark_Adventure_Async(List<string> taskIds)
    {
        if (await Task_Upload_Async(taskIds))
            await Adventures_Mark_Updated_Async(GetAdventureIdsOfTasks(taskIds));
    }

    /// <summary>
    /// Uploads only the given task rows and, only if that succeeded, marks their adventures as updated
    /// so other devices re-download the changed tasks on their next sync.
    /// </summary>
    public async Task Task_Snapshot_Upload_And_Mark_Adventure_Async(List<string> taskIds)
    {
        if (await Task_Snapshot_Upload_Async(taskIds))
            await Adventures_Mark_Updated_Async(GetAdventureIdsOfTasks(taskIds));
    }

    /// <summary>
    /// Sets LastUpdated of the given adventures to now (locally) and uploads only their rows.
    /// Adventures_Sync_Async compares LastUpdated, so without this, task-only uploads are never pulled by other devices.
    /// </summary>
    public async Task Adventures_Mark_Updated_Async(IEnumerable<string> adventureIds)
    {
        if (adventureIds == null)
            return;
        if (!EnsureSignedInForCloudWrite(nameof(Adventures_Mark_Updated_Async)))
            return;

        local.Adventures_Pull();
        List<AdventuresTableData> adventures = adventureIds
            .Where(id => !string.IsNullOrWhiteSpace(id))
            .Distinct()
            .Select(local.Adventure_Pull)
            .Where(adventure => adventure != null)
            .ToList();

        if (adventures.Count == 0)
            return;

        // Saved locally only after the server accepts the rows, so a failed upload never
        // makes this device's adventures look outdated (which would re-download over local edits).
        long stamp = local.StanderTimeStamp();
        Dictionary<AdventuresTableData, long> previousStamps = adventures.ToDictionary(adventure => adventure, adventure => adventure.LastUpdated);
        foreach (var adventure in adventures)
            adventure.LastUpdated = stamp;

        if (await Rows_Upload(adventures, AdventuresTable))
        {
            foreach (var adventure in adventures)
                local.Adventure_Push_LastUpdateded(adventure.ID, stamp);
        }
        else
        {
            foreach (var adventure in adventures)
                adventure.LastUpdated = previousStamps[adventure];
            Debug.LogError("❌ Supabase.Adventures_Mark_Updated_Async: adventure row(s) rejected; local LastUpdated kept unchanged.");
        }
    }

    /// <summary>
    /// Returns the adventures to mark as updated after a task upload.
    /// Tasks no longer store their adventure IDs, so this is the active adventure (tasks are edited inside it).
    /// </summary>
    private HashSet<string> GetAdventureIdsOfTasks(List<string> taskIds)
    {
        var adventureIds = new HashSet<string>();
        AddIfNotEmpty(adventureIds, local.activeAdventureID);
        return adventureIds;
    }

    #endregion

    #region App Links

    /// <summary>In-memory cache of the AppLinks table (ID -> URL), filled by AppLinks_Download_Async.</summary>
    private readonly Dictionary<string, string> appLinksById = new Dictionary<string, string>();

    /// <summary>
    /// Downloads every row of the AppLinks table and caches it in memory and PlayerPrefs (offline fallback).
    /// Call once at startup so buttons can open links instantly (required for WebGL/Safari popup rules).
    /// </summary>
    public async Task AppLinks_Download_Async()
    {
        try
        {
            string requestUrl = $"{TableUrl(AppLinksTable)}?select={IdColumnName},{AppLinkUrlColumnName}";
            var response = await Send(UnityWebRequest.kHttpVerbGET, requestUrl, null, null, null, SupabaseRequestAccess.Public);
            if (!response.Success)
            {
                Debug.LogWarning($"⚠️ Supabase: could not download app links: {response.Code} {response.Text}");
                return;
            }

            int linkCount = 0;
            foreach (JObject row in JArray.Parse(response.Text).OfType<JObject>())
            {
                string linkId = row[IdColumnName]?.ToString();
                string linkUrl = row[AppLinkUrlColumnName]?.ToString();
                if (string.IsNullOrWhiteSpace(linkId) || string.IsNullOrWhiteSpace(linkUrl))
                    continue;

                appLinksById[linkId] = linkUrl;
                PlayerPrefs.SetString(AppLinkCachePrefKeyPrefix + linkId, linkUrl);
                linkCount++;
            }
            PlayerPrefs.Save();
            Debug.Log($"🔗 Supabase: {linkCount} app link(s) downloaded.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.AppLinks_Download_Async: {ex.Message}");
        }
    }

    /// <summary>Returns the URL for a link ID (memory first, then the offline PlayerPrefs cache), or null.</summary>
    public string AppLink_Get_URL(string linkId)
    {
        if (string.IsNullOrWhiteSpace(linkId))
            return null;

        if (appLinksById.TryGetValue(linkId, out string linkUrl))
            return linkUrl;

        string cachedUrl = PlayerPrefs.GetString(AppLinkCachePrefKeyPrefix + linkId, string.Empty);
        return string.IsNullOrEmpty(cachedUrl) ? null : cachedUrl;
    }

    /// <summary>Button entry point: opens the URL stored in the AppLinks table under this link ID.</summary>
    public void AppLink_Open(string linkId)
    {
        string linkUrl = AppLink_Get_URL(linkId);
        if (string.IsNullOrEmpty(linkUrl))
        {
            Debug.LogWarning($"⚠️ No app link found for ID: {linkId}");
            notificationManager?.String(AppLinkUnavailableMessage);
            return;
        }
        pageManager.OpenURL(linkUrl);
    }

    #endregion

    #region Download

    /// <summary>Button wrapper: downloads a task (or adventure root task) with children and components.</summary>
    public void TasksAndComponents_Download(string taskId) => _ = TasksAndComponents_Download_Async(new List<string> { taskId });

    /// <summary>
    /// Downloads the given tasks, all nested child tasks (level by level) and every referenced
    /// component that is not stored locally yet. Local databases are saved once at the end.
    /// When <paramref name="forceRefresh"/> is true, tasks and components are re-downloaded even if stored locally.
    /// </summary>
    public async Task TasksAndComponents_Download_Async(List<string> taskIds, bool forceRefresh = false)
    {
        if (taskIds == null || taskIds.Count == 0)
            return;

        try
        {
            local.Tasks_Pull();
            local.TC_TextBoxs_Pull();
            local.TC_URLs_Pull();
            local.TC_Images_Pull();
            local.TC_Locks_Pull();
            local.TC_Password_Pull();
            local.TC_DragNDrops_Pull();

            var registry = BuildComponentRegistry();

            var localComponentIds = new HashSet<string>(
                local.TC_TextBoxJson.Select(x => x.ID)
                    .Concat(local.TC_URLJson.Select(x => x.ID))
                    .Concat(local.TC_ImageJson.Select(x => x.ID))
                    .Concat(local.TC_LockJson.Select(x => x.ID))
                    .Concat(local.TC_PasswordJson.Select(x => x.ID))
                    .Concat(local.TC_DragNDropJson.Select(x => x.ID))
                    .Where(id => !string.IsNullOrWhiteSpace(id)));

            var visitedTaskIds = new HashSet<string>();
            var pendingComponents = new Dictionary<string, HashSet<string>>();
            bool anyTaskDownloaded = false;

            List<string> frontier = taskIds
                .Where(id => !string.IsNullOrWhiteSpace(id))
                .Select(id => id.Trim())
                .Select(id => id.StartsWith(TaskReferencePrefix) ? id.Substring(TaskReferencePrefix.Length) : id)
                .ToList();

            // 1. Tasks, level by level.
            while (frontier.Count > 0)
            {
                var resolvedTasks = new List<TasksTableData>();
                var missingTaskIds = new List<string>();

                foreach (string taskID in frontier)
                {
                    if (!visitedTaskIds.Add(taskID))
                        continue;

                    var localTask = forceRefresh ? null : local.Task_Pull(taskID);
                    if (localTask != null) resolvedTasks.Add(localTask);
                    else missingTaskIds.Add(taskID);
                }

                if (missingTaskIds.Count > 0)
                {
                    foreach (JObject row in await Rows_Download(TasksTable, missingTaskIds))
                    {
                        var task = RowToObject<TasksTableData>(row);
                        if (task == null || string.IsNullOrWhiteSpace(task.ID))
                            continue;

                        UpsertById(local.TasksJson, task);
                        resolvedTasks.Add(task);
                        anyTaskDownloaded = true;
                    }

                    foreach (string missing in missingTaskIds.Where(id => resolvedTasks.All(t => t.ID != id)))
                        Debug.LogWarning($"⚠️ Supabase: task '{missing}' not found.");
                }

                var nextFrontier = new List<string>();
                foreach (var task in resolvedTasks)
                {
                    if (task.Components == null)
                        continue;

                    foreach (string reference in task.Components)
                    {
                        if (string.IsNullOrWhiteSpace(reference))
                            continue;

                        if (reference.StartsWith(TaskReferencePrefix))
                        {
                            nextFrontier.Add(reference.Substring(TaskReferencePrefix.Length));
                            continue;
                        }

                        if (reference.StartsWith(ComponentTypeHidden + ComponentReferenceSeparator))
                            continue;

                        if (!TryParseReference(reference, out string type, out string componentID) || !registry.ContainsKey(type))
                        {
                            Debug.LogWarning($"⚠️ Supabase: unknown component reference: {reference}");
                            continue;
                        }

                        if (!forceRefresh && localComponentIds.Contains(componentID))
                            continue;

                        if (!pendingComponents.TryGetValue(type, out var ids))
                            pendingComponents[type] = ids = new HashSet<string>();
                        ids.Add(componentID);
                    }
                }

                frontier = nextFrontier;
            }

            // 2. Components, one batched query per component type.
            var imageFoldersToDownload = new Dictionary<string, HashSet<string>>();
            var componentResults = await Task.WhenAll(pendingComponents.Select(async entry =>
                (Type: entry.Key, Rows: await Rows_Download(registry[entry.Key].Table, entry.Value))));

            foreach (var (type, rows) in componentResults)
            {
                foreach (JObject row in rows)
                {
                    IHasID saved = registry[type].Save(row);
                    if (saved == null)
                        continue;

                    localComponentIds.Add(saved.ID);

                    if (saved is TC_ImageTableData image)
                        AddImageDownload(imageFoldersToDownload, image.ImageID, image.Owner, image.Editers);
                    else if (saved is TC_DragNDropTableData dragNDrop)
                    {
                        AddImageDownload(imageFoldersToDownload, dragNDrop.BoardImageID, dragNDrop.Owner, dragNDrop.Editers);
                        dragNDrop.PinImageIDs?.ForEach(id => AddImageDownload(imageFoldersToDownload, id, dragNDrop.Owner, dragNDrop.Editers));
                    }
                }
            }

            foreach (string componentID in pendingComponents.SelectMany(p => p.Value).Where(id => !localComponentIds.Contains(id)))
                Debug.LogWarning($"⚠️ Supabase: component not found: {componentID}");

            // 3. Save once.
            if (anyTaskDownloaded)
                local.Tasks_Push();

            local.TC_TextBoxs_Push();
            local.TC_URL_Push();
            local.TC_Image_Push();
            local.TC_Locks_Push();
            local.TC_Password_Push();
            local.TC_DragNDrop_Push();

            // 4. Component images.
            await Task.WhenAll(imageFoldersToDownload.Select(image => Image_Download_Async(image.Key, image.Value)));

            Debug.Log("✅ Supabase: task/component download complete.");
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase.TasksAndComponents_Download_Async: {ex.Message}\n{ex.StackTrace}");
        }
    }

    /// <summary>Table name plus a save callback that upserts a downloaded row into the local database.</summary>
    private class ComponentTableInfo
    {
        public string Table;
        public Func<JObject, IHasID> Save;

        public ComponentTableInfo(string table, Func<JObject, IHasID> save)
        {
            Table = table;
            Save = save;
        }
    }

    private Dictionary<string, ComponentTableInfo> BuildComponentRegistry() => new Dictionary<string, ComponentTableInfo>
    {
        { ComponentTypeTextBox,   new ComponentTableInfo(TextBoxesTable,  row => SaveRow(local.TC_TextBoxJson, row)) },
        { ComponentTypeUrl,       new ComponentTableInfo(UrlsTable,       row => SaveRow(local.TC_URLJson, row)) },
        { ComponentTypeImage,     new ComponentTableInfo(ImagesTable,     row => SaveRow(local.TC_ImageJson, row)) },
        { ComponentTypeLock,      new ComponentTableInfo(LocksTable,      row => SaveRow(local.TC_LockJson, row)) },
        { ComponentTypePassword,  new ComponentTableInfo(PasswordsTable,  row => SaveRow(local.TC_PasswordJson, row)) },
        { ComponentTypeDragNDrop, new ComponentTableInfo(DragNDropsTable, row => SaveRow(local.TC_DragNDropJson, row)) },
    };

    private static IHasID SaveRow<T>(List<T> items, JObject row) where T : class, IHasID
    {
        T item = RowToObject<T>(row);
        if (item == null || string.IsNullOrWhiteSpace(item.ID))
            return null;

        UpsertById(items, item);
        return item;
    }

    #endregion

    #endregion

    #region Images

    /// <summary>Local record of uploaded hashes and downloaded ETags so unchanged images are skipped.</summary>
    private class ImageSyncEntry
    {
        public string UploadedHash;
        public string ETag;
        /// <summary>Object path inside the bucket ("USER_ID/IMAGE_ID.png" or legacy "IMAGE_ID.png") last uploaded to or downloaded from.</summary>
        public string StoragePath;
    }

    private Dictionary<string, ImageSyncEntry> imageSync;

    private string ImageSyncPath => Path.Combine(local.filePathImages, ImageSyncFileName);
    private string LocalImagePath(string imageID) => Path.Combine(local.filePathImages, imageID + ImageFileExtension);

    private Dictionary<string, ImageSyncEntry> ImageSync
    {
        get
        {
            if (imageSync != null)
                return imageSync;

            try
            {
                imageSync = File.Exists(ImageSyncPath)
                    ? JsonConvert.DeserializeObject<Dictionary<string, ImageSyncEntry>>(File.ReadAllText(ImageSyncPath))
                    : null;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"⚠️ Supabase: could not read image sync file: {ex.Message}");
            }

            return imageSync ??= new Dictionary<string, ImageSyncEntry>();
        }
    }

    private ImageSyncEntry GetSyncEntry(string imageID)
    {
        if (!ImageSync.TryGetValue(imageID, out var entry))
            ImageSync[imageID] = entry = new ImageSyncEntry();
        return entry;
    }

    private void SaveImageSync()
    {
        if (!Directory.Exists(local.filePathImages))
            Directory.CreateDirectory(local.filePathImages);

        File.WriteAllText(ImageSyncPath, JsonConvert.SerializeObject(ImageSync));
        WebGLFileSystemSync.Sync();
    }

    /// <summary>
    /// Bucket object path for an image: "USER_ID/IMAGE_ID.png", or the legacy root path "IMAGE_ID.png"
    /// when <paramref name="userFolder"/> is empty.
    /// </summary>
    private static string ImageObjectPath(string userFolder, string imageID) =>
        string.IsNullOrEmpty(userFolder)
            ? imageID + ImageFileExtension
            : userFolder + StorageFolderSeparator + imageID + ImageFileExtension;

    /// <summary>Full Storage URL for a bucket object path; each path segment is escaped separately.</summary>
    private string ImageObjectUrl(string storageBasePath, string objectPath) =>
        supabaseUrl.TrimEnd('/') + storageBasePath + imagesBucket + StorageFolderSeparator +
        string.Join(StorageFolderSeparator, objectPath.Split(StorageFolderSeparator[0]).Select(Uri.EscapeDataString));

    /// <summary>Storage folders are numeric GAAPP Users.ID values (the bucket policies only allow those).</summary>
    private static bool IsValidImageUserFolder(string userId) =>
        !string.IsNullOrEmpty(userId) && userId.All(char.IsDigit);

    /// <summary>The GAAPP user IDs whose folders may hold an image referenced by a row: its Owner, then its Editers.</summary>
    private static IEnumerable<string> ImageOwnerFolders(string owner, IEnumerable<string> editers)
    {
        if (!string.IsNullOrWhiteSpace(owner))
            yield return owner.Trim();
        if (editers == null)
            yield break;
        foreach (string editer in editers)
            if (!string.IsNullOrWhiteSpace(editer))
                yield return editer.Trim();
    }

    /// <summary>Adds an image to a download map, collecting the folders it may be stored in.</summary>
    private static void AddImageDownload(Dictionary<string, HashSet<string>> imageFolders, string imageID, string owner, IEnumerable<string> editers)
    {
        if (string.IsNullOrWhiteSpace(imageID))
            return;
        if (!imageFolders.TryGetValue(imageID, out var folders))
            imageFolders[imageID] = folders = new HashSet<string>();
        folders.UnionWith(ImageOwnerFolders(owner, editers));
    }

    /// <summary>Storage reports a missing object either as HTTP 404 or as HTTP 400 with statusCode "404" in the body.</summary>
    private static bool IsStorageNotFound(SupabaseResponse response) =>
        response.Code == HttpNotFound ||
        (response.Code == HttpBadRequest && response.Text != null && response.Text.Contains(StorageNotFoundStatusMarker));

    /// <summary>
    /// Uploads local.filePathImages/&lt;imageID&gt;.png to "images/&lt;GAAPP user ID&gt;/&lt;imageID&gt;.png" (overwriting)
    /// with the signed-in user's JWT, skipping the upload when the local bytes are unchanged since the last sync.
    /// The bucket policies only allow writes into the signed-in user's own numeric folder.
    /// </summary>
    public async Task<bool> Image_Upload_Async(string imageID)
    {
        if (string.IsNullOrWhiteSpace(imageID))
            return false;
        if (!EnsureSignedInForCloudWrite(nameof(Image_Upload_Async)))
            return false;

        string userFolder = Auth.LinkedGaappUserId?.Trim();
        if (!IsValidImageUserFolder(userFolder))
        {
            Debug.LogError($"❌ Supabase.Image_Upload_Async: signed-in GAAPP user ID '{userFolder}' is not a valid numeric storage folder.");
            notificationManager?.String(UploadFailedMessage);
            return false;
        }

        string filePath = LocalImagePath(imageID);
        if (!File.Exists(filePath))
        {
            Debug.LogError($"❌ Supabase.Image_Upload_Async: file not found: {filePath}");
            return false;
        }

        byte[] pngBytes = File.ReadAllBytes(filePath);
        string localHash = ImageSyncManifest.ComputeHash(pngBytes);
        var entry = GetSyncEntry(imageID);

        if (entry.UploadedHash == localHash)
        {
            Debug.Log($"⏭️ Supabase: image '{imageID}' unchanged, skipping upload.");
            return true;
        }

        string objectPath = ImageObjectPath(userFolder, imageID);
        string url = ImageObjectUrl(StorageObjectPath, objectPath);
        var headers = new Dictionary<string, string>
        {
            { "x-upsert", "true" },
            { "cache-control", ImageCacheControl }
        };

        var response = await Send(UnityWebRequest.kHttpVerbPOST, url, pngBytes, ImageContentType, headers);
        if (!response.Success)
        {
            Debug.LogError($"❌ Supabase: image upload failed '{objectPath}': {response.Code} {response.Text}");
            notificationManager?.String($"Image upload failed: '{imageID}'");
            return false;
        }

        entry.UploadedHash = localHash;
        entry.ETag = null;
        entry.StoragePath = objectPath;
        SaveImageSync();

        Debug.Log($"✅ Supabase: image uploaded to '{imagesBucket}/{objectPath}'.");
        return true;
    }

    /// <summary>
    /// Downloads &lt;imageID&gt;.png from the public Storage bucket into local.filePathImages.
    /// Looks in the folders of <paramref name="ownerUserIds"/> (the referencing row's Owner/Editers) first,
    /// then the last known path, the signed-in user's folder, and finally the legacy bucket root.
    /// Uses the stored ETag so an unchanged image is not downloaded again.
    /// </summary>
    public async Task Image_Download_Async(string imageID, IEnumerable<string> ownerUserIds = null)
    {
        if (string.IsNullOrWhiteSpace(imageID))
            return;

        string localPath = LocalImagePath(imageID);
        var entry = GetSyncEntry(imageID);
        bool hasLocalFile = File.Exists(localPath);
        // Entries saved before user folders existed have an ETag for the legacy root path.
        string etagPath = entry.StoragePath ?? ImageObjectPath(null, imageID);

        foreach (string objectPath in ImageDownloadCandidates(imageID, ownerUserIds, entry))
        {
            var headers = new Dictionary<string, string>();
            if (hasLocalFile && !string.IsNullOrEmpty(entry.ETag) && objectPath == etagPath)
                headers["If-None-Match"] = entry.ETag;

            SupabaseResponse response = await Image_Get_Async(ImageObjectUrl(StoragePublicObjectPath, objectPath), headers);

            if (response.Code == HttpNotModified)
            {
                NativeGalleryManager.RaiseImageDownloaded(imageID);
                return;
            }

            if (response.Success && response.Data != null && response.Data.Length > 0)
            {
                if (!Directory.Exists(local.filePathImages))
                    Directory.CreateDirectory(local.filePathImages);

                File.WriteAllBytes(localPath, response.Data);

                entry.ETag = response.ETag;
                entry.StoragePath = objectPath;
                entry.UploadedHash = ImageSyncManifest.ComputeHash(response.Data);
                SaveImageSync();

                NativeGalleryManager.RaiseImageDownloaded(imageID);
                return;
            }

            // Not in this folder: try the next candidate. Any other failure stops here so an
            // older copy in a fallback location is never shown instead of the real image.
            if (!IsStorageNotFound(response))
            {
                Debug.LogWarning($"⚠️ Supabase: image download failed '{objectPath}' after {MaxImageDownloadAttempts} attempt(s): {response.Code} {response.Text}");
                return;
            }
        }

        Debug.LogWarning($"⚠️ Supabase: image '{imageID}' not found in Storage (checked owner/editor folders and the bucket root).");
    }

    /// <summary>Ordered, distinct bucket object paths where an image may be stored.</summary>
    private List<string> ImageDownloadCandidates(string imageID, IEnumerable<string> ownerUserIds, ImageSyncEntry entry)
    {
        var paths = new List<string>();
        void AddPath(string path)
        {
            if (!string.IsNullOrEmpty(path) && !paths.Contains(path))
                paths.Add(path);
        }

        if (ownerUserIds != null)
            foreach (string userId in ownerUserIds)
                if (IsValidImageUserFolder(userId?.Trim()))
                    AddPath(ImageObjectPath(userId.Trim(), imageID));

        AddPath(entry.StoragePath);

        string linkedUserId = Auth.LinkedGaappUserId?.Trim();
        if (IsValidImageUserFolder(linkedUserId))
            AddPath(ImageObjectPath(linkedUserId, imageID));

        AddPath(ImageObjectPath(null, imageID));
        return paths;
    }

    /// <summary>GETs a public Storage object, retrying transient failures (not 304 / not-found).</summary>
    private async Task<SupabaseResponse> Image_Get_Async(string url, Dictionary<string, string> headers)
    {
        SupabaseResponse response = null;
        for (int attempt = 1; attempt <= MaxImageDownloadAttempts; attempt++)
        {
            response = await Send(UnityWebRequest.kHttpVerbGET, url, null, null, headers, SupabaseRequestAccess.Public);

            if (response.Code == HttpNotModified ||
                (response.Success && response.Data != null && response.Data.Length > 0) ||
                IsStorageNotFound(response))
                return response;

            if (attempt < MaxImageDownloadAttempts)
                await Awaitable.WaitForSecondsAsync(ImageDownloadRetryDelaySeconds * attempt);
        }
        return response;
    }

    #endregion

    #region Users

    #region Auth

    /// <summary>True when a Supabase user access token is available for authenticated requests.</summary>
    public bool IsAuthenticated => Auth.IsAuthenticated;

    /// <summary>Supabase Auth user ID (auth.uid()) of the signed-in user, or null.</summary>
    public string AuthUserId => Auth.AuthUserId;

    /// <summary>
    /// Returns the ID of the Users row linked to the given auth user (Users.SupabaseUserAuth = auth uid).
    /// Distinguishes "no linked row" from request failures (network, RLS) so callers can react correctly.
    /// Normally called through <see cref="SupabaseAuth.Auth_GetGAAPPUserID"/>.
    /// </summary>
    public async Task<GaappUserIdResult> User_Pull_Id_By_Auth(string authUserId)
    {
        if (string.IsNullOrEmpty(authUserId))
            return GaappUserIdResult.Failed(AuthResult.Fail(AuthErrorKind.NotAuthenticated));

        string url = $"{TableUrl(UsersTable)}?select={IdColumnName}&{EqualsFilter(SupabaseUserAuthColumnName, authUserId)}&{LimitOne}";
        var response = await Send(UnityWebRequest.kHttpVerbGET, url, null, null, null);
        if (!response.Success)
        {
            AuthErrorKind error = response.NotAuthenticated
                ? AuthErrorKind.NotAuthenticated
                : AuthErrorParser.Classify(response.Code, response.Text, response.IsNetworkError);
            Debug.LogWarning($"⚠️ Supabase: linked user lookup failed: {response.Code} {error}");
            return GaappUserIdResult.Failed(AuthResult.Fail(error));
        }

        try
        {
            string id = JArray.Parse(response.Text).OfType<JObject>().FirstOrDefault()?[IdColumnName]?.ToString();
            if (string.IsNullOrEmpty(id))
            {
                Debug.Log("ℹ️ Supabase: no Users row is linked to this auth user yet.");
                return GaappUserIdResult.NotLinked();
            }
            return GaappUserIdResult.Found(id);
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ Supabase: could not parse linked user lookup: " + ex.Message);
            return GaappUserIdResult.Failed(AuthResult.Fail(AuthErrorKind.Unknown));
        }
    }

    /// <summary>
    /// Asks the server to link an existing, unlinked GAAPP Users row to the signed-in auth user by the
    /// user's VERIFIED email (RPC "claim_gaapp_user", SECURITY DEFINER, see report). Unity never writes
    /// SupabaseUserAuth on rows it does not own. Returns ProfileMissing when there is nothing to claim.
    /// </summary>
    public async Task<GaappUserIdResult> User_Claim_By_Verified_Email()
    {
        if (!Auth.IsEmailConfirmed)
            return GaappUserIdResult.Failed(AuthResult.Fail(AuthErrorKind.EmailNotConfirmed));

        var response = await Send(UnityWebRequest.kHttpVerbPOST, supabaseUrl.TrimEnd('/') + ClaimUserRpcPath,
            Encoding.UTF8.GetBytes("{}"), JsonContentType, null);

        if (!response.Success)
        {
            AuthErrorKind error = response.NotAuthenticated
                ? AuthErrorKind.NotAuthenticated
                : AuthErrorParser.Classify(response.Code, response.Text, response.IsNetworkError);
            if (error == AuthErrorKind.ServerSupportMissing)
                Debug.LogWarning("⚠️ Supabase: RPC 'claim_gaapp_user' is not deployed; existing accounts cannot be claimed yet.");
            else
                Debug.LogWarning($"⚠️ Supabase: account claim failed: {response.Code} {error} {AuthErrorParser.SafeDescription(response.Text)}");
            return GaappUserIdResult.Failed(AuthResult.Fail(error));
        }

        string claimedId = ReadScalarResponse(response.Text);
        if (string.IsNullOrEmpty(claimedId))
            return GaappUserIdResult.NotLinked();

        Debug.Log($"✅ Supabase: existing GAAPP user {claimedId} linked to this sign-in.");
        return GaappUserIdResult.Found(claimedId);
    }

    /// <summary>Reads a scalar RPC result (number, string or null) as text.</summary>
    private static string ReadScalarResponse(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return null;
        try
        {
            JToken token = JToken.Parse(responseText);
            if (token.Type == JTokenType.Array)
                token = token.FirstOrDefault();
            if (token is JObject obj)
                token = obj[IdColumnName] ?? obj.Properties().FirstOrDefault()?.Value;
            return token == null || token.Type == JTokenType.Null ? null : token.ToString();
        }
        catch (Exception)
        {
            return null;
        }
    }

#if UNITY_EDITOR
    /// <summary>Editor test: restores the stored session and logs the linked Users ID (no secrets logged).</summary>
    [ContextMenu("Test Auth: Restore Session")]
    private async void TestAuthRestoreSession()
    {
        AuthResult restore = await Auth.Auth_RestoreSession();
        Debug.Log($"Test restore: {restore.Success} {restore.Error}, auth uid: {AuthUserId ?? "none"}");
        if (!restore.Success)
            return;

        GaappUserIdResult lookup = await Auth.Auth_GetGAAPPUserID();
        Debug.Log($"Linked Users ID: {lookup.UserId ?? "none"} ({lookup.Result.Error})");
    }

    /// <summary>Editor test: signs out of Supabase.</summary>
    [ContextMenu("Test Auth: Sign Out")]
    private async void TestAuthSignOut()
    {
        await Auth.Auth_SignOut();
        Debug.Log("Supabase: signed out. Authenticated requests are now blocked.");
    }
#endif

    #endregion

    #region Login & Sign Up

    /// <summary>
    /// Downloads a user's profile and MERGES it into the local users file without losing local progress:
    /// Completed is merged (newest per entry), while ToUpload and the Google Drive tokens are kept.
    /// Returns true when the profile was downloaded.
    /// </summary>
    public async Task<bool> User_Pull(string ID)
    {
        if (string.IsNullOrWhiteSpace(ID))
            return false;

        var remote = await User_Pull_Row(ID, UserPullColumns);
        if (remote == null)
            return false;

        MergeUserLocally(remote);
        return true;
    }

    /// <summary>Returns the ID of the user with this email, or null (and stores the email in UserManager) when none exists.</summary>
    public async Task<string> User_Pull_Exist_Email(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        string id = await User_Pull_Id_By_Email(email);
        if (id == null)
        {
            userManager.Email = email;
            Debug.LogError("❌ Supabase: email not found");
        }
        return id;
    }

    /// <summary>Returns the ID of the user with this email, or null when none exists.</summary>
    public async Task<string> GAAPP_User_Pull_Exist_Email(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return null;

        return await User_Pull_Id_By_Email(email);
    }

    /// <summary>Downloads a user (ID, Name, Status, Completed, Email) and saves it to the local users file.</summary>
    public async Task GAAPP_User_Pull(string ID)
    {
        if (string.IsNullOrWhiteSpace(ID))
            return;

        var user = await User_Pull_Row(ID, GaappUserPullColumns);
        if (user != null)
            SaveUserLocally(user);
    }

    /// <summary>
    /// Creates a new Users row linked to the signed-in, email-verified auth user and returns its ID
    /// (null on failure; see <see cref="LastProfileCreateError"/>). The Email and SupabaseUserAuth
    /// values come from the verified session, never from user input. Reuses the oldest ID from
    /// DeletedUserIDs when the server allows it.
    /// </summary>
    public async Task<string> GAAPP_User_Push_Name_Email_Pull_ID(string name, string email)
    {
        LastProfileCreateError = AuthErrorKind.None;
        if (!Auth.IsAuthenticated || string.IsNullOrEmpty(Auth.AuthUserId))
        {
            LastProfileCreateError = AuthErrorKind.NotAuthenticated;
            Debug.LogWarning("⚠️ Supabase: cannot create a GAAPP user without a signed-in Supabase account.");
            return null;
        }
        if (!Auth.IsEmailConfirmed)
        {
            LastProfileCreateError = AuthErrorKind.EmailNotConfirmed;
            Debug.LogWarning("⚠️ Supabase: cannot create a GAAPP user before the email is verified.");
            return null;
        }
        if (!string.IsNullOrEmpty(email) && !string.Equals(email, Auth.Email, StringComparison.OrdinalIgnoreCase))
            Debug.LogWarning("⚠️ Supabase: ignoring the supplied email; the verified sign-in email is used instead.");

        long? reuseId = await GetDeletedUserID();

        var values = new JObject
        {
            [NameColumnName] = name,
            [EmailColumnName] = Auth.Email,
            [SupabaseUserAuthColumnName] = Auth.AuthUserId
        };
        if (reuseId.HasValue)
            values[IdColumnName] = reuseId.Value;

        var (createdRow, insertError) = await Row_Insert_WithError(UsersTable, values);
        if (createdRow == null)
        {
            LastProfileCreateError = insertError == AuthErrorKind.None ? AuthErrorKind.Unknown : insertError;
            Debug.LogWarning($"⚠️ Supabase: no user returned from insert ({LastProfileCreateError}).");
            return null;
        }

        string newId = createdRow[IdColumnName]?.ToString();
        Debug.Log($"✅ Supabase: created new user: {createdRow[NameColumnName]} ({newId})");

        if (reuseId.HasValue)
            await RemoveDeletedUserID(reuseId.Value);

        return newId;
    }

    /// <summary>Failure category of the last <see cref="GAAPP_User_Push_Name_Email_Pull_ID"/> call.</summary>
    public AuthErrorKind LastProfileCreateError { get; private set; }

    /// <summary>
    /// Sign-in button: starts Google sign-in through Supabase OAuth (Authorization Code + PKCE)
    /// and shows a notification when it fails.
    /// </summary>
    public async void OpenGoogleLogin()
    {
        SetSignInBusy(true);
        AuthResult result;
        try
        {
            result = await AuthFlow.SignInWithGoogleAsync();
        }
        finally
        {
            SetSignInBusy(false);
        }

        if (!result.Success && notificationManager != null)
            notificationManager.String(result.Message);
    }

    private void SetSignInBusy(bool isBusy)
    {
        if (SignInSpinner != null) SignInSpinner.SetActive(isBusy);
        if (SignInButton != null) SignInButton.SetActive(!isBusy);
    }

    /// <summary>
    /// Sign-up (profile name) button: validates the name, then creates the GAAPP profile for the
    /// signed-in Supabase account through <see cref="AuthFlowController.CreateProfileAsync"/>.
    /// </summary>
    public async void Google_User_Create()
    {
        string newName = GoogleSignUpName.text;

        if (newName == GuestNameUpper || newName == GuestNameLower)
        {
            GoogleSignUpText.text = $"Name can not be {newName}";
            return;
        }
        if (string.IsNullOrEmpty(newName))
        {
            GoogleSignUpText.text = "Name can not be blank";
            return;
        }

        GoogleSignUpText.text = SignUpInProgressText;
        SetSpinner(true);
        try
        {
            AuthResult result = await AuthFlow.CreateProfileAsync(newName);
            GoogleSignUpText.text = result.Success ? SignUpButtonText : (result.Message ?? SignUpFailedText);
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>Deletes a user by ID. Returns true only when a row was deleted.</summary>
    public async Task<bool> User_Delete(string userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        int deletedRows = await Rows_Delete(UsersTable, IdFilter(userId));
        if (deletedRows > 0)
        {
            Debug.Log($"✅ Supabase: user {userId} deleted successfully.");
            return true;
        }

        if (deletedRows == 0)
            Debug.LogWarning($"⚠️ Supabase: no rows deleted. User '{userId}' may not exist.");
        return false;
    }

    /// <summary>
    /// Permanently deletes the signed-in account by calling the server-side "delete-account" Edge
    /// Function with the user's access token. The server derives the account from the verified token
    /// (no IDs are sent), removes the profile picture, the Users/UserProfiles rows and the Auth user.
    /// Success is only reported when the server confirms every required step completed.
    /// </summary>
    public async Task<AuthResult> Account_Delete_Async()
    {
        string url = supabaseUrl.TrimEnd('/') + DeleteAccountFunctionPath;
        var response = await Send(UnityWebRequest.kHttpVerbPOST, url,
            Encoding.UTF8.GetBytes(DeleteAccountRequestBody), JsonContentType, null);

        if (response.Success)
        {
            // A 2xx alone is not enough: the server must explicitly confirm completion.
            if (IsFunctionSuccess(response.Text))
            {
                Debug.Log("✅ Supabase: account deleted.");
                return AuthResult.Ok();
            }

            Debug.LogWarning("⚠️ Supabase: account deletion returned an unconfirmed response.");
            return AuthResult.Fail(AuthErrorKind.Unknown, ReadFunctionErrorMessage(response.Text));
        }

        if (response.NotAuthenticated)
            return AuthResult.Fail(AuthErrorKind.NotAuthenticated);

        if (response.Code == HttpNotFoundCode)
        {
            Debug.LogWarning("⚠️ Supabase: Edge Function 'delete-account' is not deployed.");
            return AuthResult.Fail(AuthErrorKind.ServerSupportMissing);
        }

        AuthErrorKind error = AuthErrorParser.Classify(response.Code, response.Text, response.IsNetworkError);
        Debug.LogWarning($"⚠️ Supabase: account deletion failed: {response.Code} {error} {AuthErrorParser.SafeDescription(response.Text)}");
        return AuthResult.Fail(error, ReadFunctionErrorMessage(response.Text));
    }

    /// <summary>True only when an Edge Function body contains "success": true.</summary>
    private static bool IsFunctionSuccess(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return false;
        try
        {
            return JObject.Parse(responseText).Value<bool?>(FunctionSuccessField) == true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>Reads the user-safe "message" field from an Edge Function error body, or null.</summary>
    private static string ReadFunctionErrorMessage(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return null;
        try
        {
            return JObject.Parse(responseText).Value<string>(FunctionErrorMessageField);
        }
        catch (Exception)
        {
            return null;
        }
    }

    #endregion

    #region Subscription (Stripe test mode)

    // All Stripe work happens server-side in the "stripe-billing" Edge Function. Unity only sends the
    // user's access token (via Send) and an action name; it never sends user IDs, prices or URLs.
    private const string StripeBillingFunctionPath = "/functions/v1/stripe-billing";
    private const string StripeBillingActionField = "action";
    private const string StripeBillingActionCheckout = "checkout";
    private const string StripeBillingActionPortal = "portal";
    private const string StripeBillingActionStatus = "status";
    private const string StripeBillingUrlField = "url";
    private const string StripeBillingStatusField = "status";

    /// <summary>Result of a stripe-billing call: a URL (checkout/portal) or a raw subscription status.</summary>
    public class StripeBillingResult
    {
        public bool Success;
        public string Url;
        public string Status;
        public string ErrorMessage;
    }

    /// <summary>Asks the server for a Stripe Checkout URL for the signed-in user.</summary>
    public Task<StripeBillingResult> Subscription_CreateCheckout_Async() =>
        StripeBilling_Call(StripeBillingActionCheckout);

    /// <summary>Asks the server for a Stripe Customer Portal URL for the signed-in user.</summary>
    public Task<StripeBillingResult> Subscription_CreatePortal_Async() =>
        StripeBilling_Call(StripeBillingActionPortal);

    /// <summary>Reads the signed-in user's subscription status (written by the Stripe webhook).</summary>
    public Task<StripeBillingResult> Subscription_GetStatus_Async() =>
        StripeBilling_Call(StripeBillingActionStatus);

    private async Task<StripeBillingResult> StripeBilling_Call(string action)
    {
        string url = supabaseUrl.TrimEnd('/') + StripeBillingFunctionPath;
        string body = new JObject { [StripeBillingActionField] = action }.ToString(Formatting.None);
        var response = await Send(UnityWebRequest.kHttpVerbPOST, url, Encoding.UTF8.GetBytes(body), JsonContentType, null);

        if (!response.Success)
        {
            string message = response.NotAuthenticated ? "Please sign in first." : ReadFunctionErrorMessage(response.Text);
            Debug.LogWarning($"⚠️ Supabase: stripe-billing '{action}' failed: {response.Code} {AuthErrorParser.SafeDescription(response.Text)}");
            return new StripeBillingResult { Success = false, ErrorMessage = message ?? "Request failed." };
        }

        try
        {
            JObject json = JObject.Parse(response.Text);
            return new StripeBillingResult
            {
                Success = true,
                Url = json.Value<string>(StripeBillingUrlField),
                Status = json.Value<string>(StripeBillingStatusField)
            };
        }
        catch (Exception)
        {
            return new StripeBillingResult { Success = false, ErrorMessage = "Invalid server response." };
        }
    }

    #endregion

    #region Profile

    /// <summary>Updates the user's Name.</summary>
    public async Task User_Push_Name(string userID, string newname) =>
        await User_Patch_Column(userID, NameColumnName, newname, nameof(User_Push_Name));

    /// <summary>Updates the user's master folder (stored in GoogleSheetID, exactly as the Hasura version).</summary>
    public async Task User_Push_MasterFolder(string userID, string masterFolderID) =>
        await User_Patch_Column(userID, GoogleSheetIdColumnName, masterFolderID, nameof(User_Push_MasterFolder));

    /// <summary>Updates the user's GoogleMasterFolderID.</summary>
    public Task<bool> User_UpdateGoogleMasterFolderID0(string userId, string folderId) =>
        User_Patch_Column(userId, GoogleMasterFolderIdColumnName, folderId, nameof(User_UpdateGoogleMasterFolderID0));

    /// <summary>Updates the user's GoogleImagesID.</summary>
    public Task<bool> User_UpdateGoogleImagesID0(string userId, string folderId) =>
        User_Patch_Column(userId, GoogleImagesIdColumnName, folderId, nameof(User_UpdateGoogleImagesID0));

    /// <summary>Updates the user's GoogleSheetID.</summary>
    public Task<bool> User_UpdateGoogleSheetID(string userId, string folderId) =>
        User_Patch_Column(userId, GoogleSheetIdColumnName, folderId, nameof(User_UpdateGoogleSheetID));

    /// <summary>Updates the user's ProfileImageID.</summary>
    public Task<bool> User_UpdateProfileImageID(string userId, string profileImageID) =>
        User_Patch_Column(userId, ProfileImageIdColumnName, profileImageID, nameof(User_UpdateProfileImageID));

    #endregion

    #region Snapshots

    /// <summary>Button wrapper: downloads ID, Name and GoogleSheetID of every user.</summary>
    public void Users_Pull_All0() => _ = Users_Pull_All_SnapShots();

    /// <summary>Downloads ID, Name and GoogleSheetID of every user and merges them into the local users file.</summary>
    public async Task Users_Pull_All_SnapShots()
    {
        var rows = await Rows_Select(UsersTable, UserSnapshotColumns, null);
        if (rows.Count == 0)
        {
            Debug.LogWarning("⚠️ Supabase: no users returned.");
            return;
        }

        try
        {
            var localUsers = LoadLocalUsersFile();
            foreach (var row in rows.OfType<JObject>())
                MergeSnapshot(localUsers, row.ToObject<UsersTableData>());

            SaveLocalUsersFile(localUsers);
            Debug.Log($"💾 Supabase: merged & saved {localUsers.Count} users locally.");
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ Supabase: Users_Pull_All_SnapShots failed to parse users: " + ex);
        }
    }

    /// <summary>Downloads ID, Name and GoogleSheetID of one user and merges them into the local users file.</summary>
    public async Task<bool> User_Download_Snapshot(string userID)
    {
        if (string.IsNullOrWhiteSpace(userID))
            return false;

        var remote = await User_Pull_Row(userID, UserSnapshotColumns);
        if (remote == null)
            return false;

        var localUsers = LoadLocalUsersFile();
        MergeSnapshot(localUsers, remote);
        SaveLocalUsersFile(localUsers);

        Debug.Log($"✅ Supabase: pulled snapshot for user {userID}");
        return true;
    }

    /// <summary>Returns the user's GoogleSheetID when the user also exists locally, otherwise null.</summary>
    public async Task<string> User_Download_mainlinks(string userID)
    {
        if (string.IsNullOrWhiteSpace(userID))
            return null;

        var remote = await User_Pull_Row(userID, GoogleSheetIdColumnName);
        if (remote == null)
            return null;

        // bool existsLocally = LoadLocalUsersFile().Any(u => u.ID == userID);
        // if (existsLocally)
        //     return remote.GoogleSheetID;

        Debug.LogError($"❌ Supabase: user {userID} not found locally");
        return null;
    }

    /// <summary>Downloads the user's GoogleSheetID and stores it on the local user.</summary>
    public async Task User_Pull_GoogleSheetID(string userID)
    {
        if (string.IsNullOrWhiteSpace(userID))
            return;

        var remote = await User_Pull_Row(userID, GoogleSheetIdColumnName);
        if (remote == null)
            return;

        // Debug.Log($"📁 Supabase: GoogleSheetID: {remote.GoogleSheetID}");

        local.Users_pull();
        var targetUser = local.User_pull(userID);
        if (targetUser == null)
        {
            Debug.LogWarning($"⚠️ Supabase: local user {userID} not found.");
            return;
        }

        // targetUser.GoogleSheetID = remote.GoogleSheetID ?? "";
        local.Users_Push();
    }

    /// <summary>Button wrapper: downloads the GoogleSheetID of the user whose ID is the text of <paramref name="t"/>.</summary>
    public void User_Pull_GoogleSheetID_text(TMP_Text t) => _ = User_Pull_GoogleSheetID(t.text);

    #endregion

    #region Progress

    /// <summary>Button wrapper: uploads the active user's Completed list.</summary>
    public void User_Upload_Completed() => _ = User_Upload_Completed0();

    /// <summary>Uploads the active user's Completed list while showing the loading spinner.</summary>
    public async Task User_Upload_Completed0()
    {
        SetSpinner(true);
        try { await User_Upload_Completed_async(); }
        finally { SetSpinner(false); }
    }

    /// <summary>Button wrapper: downloads and merges the active user's Completed list.</summary>
    public void User_Download_Completed() => _ = User_Download_Completed0();

    /// <summary>Downloads and merges the active user's Completed list while showing the loading spinner.</summary>
    public async Task User_Download_Completed0()
    {
        SetSpinner(true);
        try { await User_Download_Completed_async(); }
        finally { SetSpinner(false); }
    }

    /// <summary>Uploads the active user's Completed list to the UserProfiles table.</summary>
    public async Task User_Upload_Completed_async()
    {
        string userID = userManager.ID;
        if (string.IsNullOrWhiteSpace(userID))
            return;

        var user = local.User_pull(userID);
        if (user == null)
        {
            Debug.LogWarning($"⚠️ Supabase: local user {userID} not found.");
            return;
        }

        SetSpinner(true);
        try
        {
            List<CompletedEntry> completedList = FilterUploadableCompleted(user.Completed);

            // Serialized through CompletedEntryConverter as [["ID","Type","Timestamp"], ...]
            int affectedRows = await Rows_Patch(CompletedTable, IdFilter(userID),
                new JObject { [CompletedColumnName] = JArray.FromObject(completedList) });

            int skippedCount = (user.Completed?.Count ?? 0) - completedList.Count;
            if (affectedRows > 0)
                Debug.Log($"✅ Supabase: uploaded {completedList.Count} completed item(s) to {CompletedTable} for user {userID} ({skippedCount} invalid item(s) skipped).");
            else if (affectedRows == 0)
                Debug.LogWarning($"⚠️ Supabase: no rows affected. User {userID} may not exist.");
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>Downloads the active user's Completed list, merges it with the local one and saves it locally.</summary>
    public async Task User_Download_Completed_async()
    {
        string userID = userManager.ID;
        if (string.IsNullOrWhiteSpace(userID))
            return;

        SetSpinner(true);
        try
        {
            var rows = await Rows_Select(CompletedTable, CompletedColumnName, IdFilter(userID));
            var row = rows.OfType<JObject>().FirstOrDefault();
            if (row == null)
            {
                Debug.LogWarning($"⚠️ Supabase: no user found with ID: {userID}");
                return;
            }

            var serverCompleted = CompletedEntry.ListFromToken(row[CompletedColumnName]);

            var user = local.User_pull(userID);
            if (user == null)
            {
                Debug.LogWarning($"⚠️ Supabase: local user {userID} not found.");
                return;
            }

            user.Completed = CompletedEntry.MergeNewest(user.Completed, serverCompleted);
            local.Users_Push();

            Debug.Log($"✅ Supabase: downloaded and merged. Total completed items: {user.Completed.Count}");
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ Supabase: failed to download/parse Completed: " + ex);
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>Button wrapper: downloads, merges, then uploads the active user's Completed list.</summary>
    public void User_Down_Up_load_Completed() => _ = User_Down_Up_load_Completed_async();

    /// <summary>Downloads, merges, then uploads the active user's Completed list.</summary>
    public async Task User_Down_Up_load_Completed_async()
    {
        SetSpinner(true);
        try
        {
            await User_Download_Completed_async();
            await User_Upload_Completed_async();
        }
        finally
        {
            SetSpinner(false);
        }
    }

    /// <summary>Returns true when the given user ID belongs to a signed-in (non-guest) user.</summary>
    public static bool IsSignedInUser(string userID) =>
        !string.IsNullOrWhiteSpace(userID) && userID != GuestUserId;

    /// <summary>
    /// Background sync of the active user's Completed list, run after every completion.
    /// Downloads the server list, merges it with the local one (newest per Type,ID), uploads the result,
    /// and clears the user's ToUpload queue on success. On failure or when offline the queue is kept,
    /// so the entries are uploaded on the next completion, sign-in, or when the app regains focus.
    /// Returns true when everything pending was uploaded.
    /// </summary>
    public async Task<bool> User_Sync_Completed_async()
    {
        string userID = userManager.ID;
        if (!IsSignedInUser(userID))
            return false;

        // Only the account linked to the current Supabase session may sync (no anonymous fallback).
        if (!Auth.HasSession || Auth.LinkedGaappUserId != userID)
        {
            Debug.Log("🔒 Supabase: not signed in to Supabase — completions kept in ToUpload for later.");
            return false;
        }

        if (Application.internetReachability == NetworkReachability.NotReachable)
        {
            Debug.Log("📴 Supabase: offline — completions kept in ToUpload for later.");
            return false;
        }

        // A sync is already running: ask it to run once more so the newest completion is included
        if (completedSyncInProgress)
        {
            completedSyncRequested = true;
            return false;
        }

        completedSyncInProgress = true;
        try
        {
            do
            {
                completedSyncRequested = false;

                List<CompletedEntry> serverCompleted = await Completed_Download_OrNull(userID);
                if (serverCompleted == null)
                    return false;

                // Re-read the file: completions may have been added while the request was in flight
                local.Users_pull();
                var user = local.User_pull(userID);
                if (user == null)
                    return false;

                user.Completed = CompletedEntry.MergeNewest(user.Completed, serverCompleted);
                List<string> pendingAtUpload = user.ToUpload?.ToList() ?? new List<string>();
                local.Users_Push();

                List<CompletedEntry> uploadList = FilterUploadableCompleted(user.Completed);
                int affectedRows = await Rows_Patch(CompletedTable, IdFilter(userID),
                    new JObject { [CompletedColumnName] = JArray.FromObject(uploadList) });

                if (affectedRows <= 0)
                {
                    Debug.LogWarning($"⚠️ Supabase: Completed upload failed for user {userID} — kept {pendingAtUpload.Count} item(s) in ToUpload.");
                    return false;
                }

                // Only clear what was pending when this upload started; newer items stay queued
                local.Users_pull();
                user = local.User_pull(userID);
                if (user?.ToUpload != null)
                {
                    user.ToUpload.RemoveAll(pendingAtUpload.Contains);
                    local.Users_Push();
                }

                Debug.Log($"✅ Supabase: synced {uploadList.Count} completed item(s) for user {userID}.");
            }
            while (completedSyncRequested);

            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ Supabase: Completed sync failed: " + ex);
            return false;
        }
        finally
        {
            completedSyncInProgress = false;
        }
    }

    /// <summary>Starts a background sync if the active user still has completions waiting in ToUpload.</summary>
    public void User_Sync_Completed_IfPending()
    {
        string userID = userManager != null ? userManager.ID : null;
        if (!IsSignedInUser(userID) || !Auth.HasSession)
            return;

        local.Users_pull();
        var user = local.User_pull(userID);
        if (user?.ToUpload != null && user.ToUpload.Count > 0)
            _ = User_Sync_Completed_async();
    }

    /// <summary>Retries queued completions whenever the app comes back to the foreground.</summary>
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && local != null && !string.IsNullOrEmpty(local.filePathUsers))
            User_Sync_Completed_IfPending();
    }

    /// <summary>
    /// Downloads the user's Completed list. Returns null when the request fails (offline, server error),
    /// so a failed download is never mistaken for an empty server list and can't wipe server progress.
    /// </summary>
    private async Task<List<CompletedEntry>> Completed_Download_OrNull(string userID)
    {
        string url = $"{TableUrl(CompletedTable)}?select={CompletedColumnName}&{IdFilter(userID)}";
        var response = await Send(UnityWebRequest.kHttpVerbGET, url, null, null, null);
        if (!response.Success)
        {
            Debug.LogWarning($"⚠️ Supabase: could not download Completed for user {userID}: {response.Code} {response.Text}");
            return null;
        }

        var row = JArray.Parse(response.Text).OfType<JObject>().FirstOrDefault();
        if (row == null)
        {
            Debug.LogWarning($"⚠️ Supabase: no user found with ID: {userID}");
            return null;
        }

        return CompletedEntry.ListFromToken(row[CompletedColumnName]);
    }

    /// <summary>
    /// Returns the entries to upload: every valid completion. (The old Hasura "0-" ID prefix filter was
    /// removed: Supabase content uses plain IDs with ownership in the Owner column, so it dropped everything.)
    /// </summary>
    private static List<CompletedEntry> FilterUploadableCompleted(List<CompletedEntry> completed)
    {
        return (completed ?? new List<CompletedEntry>())
            .Where(entry => entry != null && !string.IsNullOrWhiteSpace(entry.Id) && !string.IsNullOrWhiteSpace(entry.Type))
            .ToList();
    }

    /// <summary>Adds a component ID to the user's CompletedTasks list (read-modify-write).</summary>
    public Task<bool> User_Upload_CompletedTaskComponent(string userId, string componentId) =>
        User_Append_CompletedTasks(userId, new List<string> { componentId });

    /// <summary>Adds several component IDs to the user's CompletedTasks list (read-modify-write).</summary>
    public Task<bool> User_Upload_CompletedTaskList(long userId, List<string> componentIds) =>
        User_Append_CompletedTasks(userId.ToString(), componentIds ?? new List<string>());

    /// <summary>Appends new entries to the user's CompletedTasks, CompletedTaskComponents and CompletedAdventures lists.</summary>
    public async Task<bool> User_Upload_CompletedLists(string userId, List<string> tasks = null, List<string> components = null, List<string> adventures = null)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        var rows = await Rows_Select(UsersTable, CompletedListsColumns, IdFilter(userId));
        var row = rows.OfType<JObject>().FirstOrDefault();
        if (row == null)
        {
            Debug.LogError($"❌ Supabase: User_Upload_CompletedLists — user {userId} not found.");
            return false;
        }

        var currentTasks = AppendDistinct(ReadStringList(row, CompletedTasksColumnName), tasks);
        var currentComponents = AppendDistinct(ReadStringList(row, CompletedTaskComponentsColumnName), components);
        var currentAdventures = AppendDistinct(ReadStringList(row, CompletedAdventuresColumnName), adventures);

        int affectedRows = await Rows_Patch(UsersTable, IdFilter(userId), new JObject
        {
            [CompletedTasksColumnName] = new JArray(currentTasks),
            [CompletedTaskComponentsColumnName] = new JArray(currentComponents),
            [CompletedAdventuresColumnName] = new JArray(currentAdventures)
        });

        if (affectedRows <= 0)
        {
            Debug.LogError($"❌ Supabase: User_Upload_CompletedLists — update matched {Mathf.Max(affectedRows, 0)} rows for user {userId}");
            return false;
        }

        Debug.Log($"✅ Supabase: updated user {userId} lists ({affectedRows} row(s) affected)");
        return true;
    }

    /// <summary>Downloads the user's Completed list and merges it (newest entry per Type,ID) into the local user.</summary>
    public async Task<bool> User_Download_CompletedLists(string userID)
    {
        if (string.IsNullOrWhiteSpace(userID))
            return false;

        // Only the Completed column is merged locally, so only that column is read (from UserProfiles).
        var rows = await Rows_Select(CompletedTable, CompletedColumnName, IdFilter(userID));
        var row = rows.OfType<JObject>().FirstOrDefault();
        if (row == null)
        {
            Debug.LogError($"❌ Supabase: User_Download_CompletedLists — user {userID} not found");
            return false;
        }

        local.Users_pull();
        var user = local.User_pull(userID);
        if (user == null)
        {
            Debug.LogError($"❌ Supabase: User_Download_CompletedLists — local user {userID} not found");
            return false;
        }

        user.Completed = CompletedEntry.MergeNewest(user.Completed, CompletedEntry.ListFromToken(row[CompletedColumnName]));
        local.Users_Push();

        Debug.Log($"✅ Supabase: downloaded and merged completion lists for user {userID}");
        return true;
    }

    #endregion

    #region User Helpers

    /// <summary>Downloads one user row with the given columns. Returns null when missing or unparsable.</summary>
    private async Task<UsersTableData> User_Pull_Row(string userID, string columns)
    {
        var rows = await Rows_Select(UsersTable, columns, IdFilter(userID));
        var row = rows.OfType<JObject>().FirstOrDefault();
        if (row == null)
        {
            Debug.LogWarning($"⚠️ Supabase: no user found with ID: {userID}");
            return null;
        }

        try
        {
            var user = row.ToObject<UsersTableData>();
            if (row[IdColumnName] != null)
                user.ID = row[IdColumnName].ToString();
            return user;
        }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase: failed to parse user {userID}: {ex}");
            return null;
        }
    }

    /// <summary>Returns the ID of the first user with this email, or null.</summary>
    private async Task<string> User_Pull_Id_By_Email(string email)
    {
        var rows = await Rows_Select(UsersTable, IdColumnName, EqualsFilter(EmailColumnName, email));
        return rows.OfType<JObject>().FirstOrDefault()?[IdColumnName]?.ToString();
    }

    /// <summary>PATCHes one column of one user. Returns true when the request succeeded.</summary>
    private async Task<bool> User_Patch_Column(string userID, string column, string value, string callerName)
    {
        if (string.IsNullOrWhiteSpace(userID))
            return false;

        int affectedRows = await Rows_Patch(UsersTable, IdFilter(userID), new JObject { [column] = value });
        if (affectedRows < 0)
        {
            Debug.LogError($"❌ Supabase: {callerName} failed for user {userID}");
            return false;
        }

        if (affectedRows == 0)
            Debug.LogWarning($"⚠️ Supabase: {callerName} — no rows affected. User {userID} may not exist.");
        else
            Debug.Log($"✅ Supabase: {callerName} updated {column} for user {userID}");

        return true;
    }

    /// <summary>Read-modify-write: appends entries to the user's CompletedTasks list.</summary>
    private async Task<bool> User_Append_CompletedTasks(string userId, List<string> entries)
    {
        if (string.IsNullOrWhiteSpace(userId))
            return false;

        var rows = await Rows_Select(UsersTable, CompletedTasksColumnName, IdFilter(userId));
        var row = rows.OfType<JObject>().FirstOrDefault();
        var tasks = AppendDistinct(ReadStringList(row, CompletedTasksColumnName), entries);

        int affectedRows = await Rows_Patch(UsersTable, IdFilter(userId),
            new JObject { [CompletedTasksColumnName] = new JArray(tasks) });

        Debug.Log($"✅ Supabase: added {entries.Count} component(s) to user {userId}");
        return affectedRows >= 0;
    }

    /// <summary>Reads a text[] column as a list (empty when missing).</summary>
    private static List<string> ReadStringList(JObject row, string column)
    {
        var token = row?[column];
        if (token == null || token.Type != JTokenType.Array)
            return new List<string>();
        return token.ToObject<List<string>>() ?? new List<string>();
    }

    /// <summary>Appends every entry not already present.</summary>
    private static List<string> AppendDistinct(List<string> current, List<string> additions)
    {
        if (additions != null)
            foreach (var entry in additions)
                if (!current.Contains(entry))
                    current.Add(entry);
        return current;
    }

    /// <summary>Reads the local users file (empty list when missing).</summary>
    private List<UsersTableData> LoadLocalUsersFile()
    {
        if (!File.Exists(local.filePathUsers))
            return new List<UsersTableData>();

        string json = File.ReadAllText(local.filePathUsers);
        return JsonConvert.DeserializeObject<List<UsersTableData>>(json) ?? new List<UsersTableData>();
    }

    /// <summary>Writes the local users file.</summary>
    private void SaveLocalUsersFile(List<UsersTableData> users) =>
        File.WriteAllText(local.filePathUsers, JsonConvert.SerializeObject(users, Formatting.Indented));

    /// <summary>Replaces (or adds) a user in the local users file.</summary>
    private void SaveUserLocally(UsersTableData user)
    {
        var users = LoadLocalUsersFile();
        users.RemoveAll(u => u.ID == user.ID);
        users.Add(user);
        SaveLocalUsersFile(users);
        Debug.Log($"💾 Supabase: saved user locally: {user.Name} ({user.ID})");
    }

    /// <summary>
    /// Merges a downloaded profile into the local user without overwriting local progress:
    /// server Name/Status/Email/ProfileImageID win when present, Completed is merged newest-per-entry,
    /// and ToUpload plus the Google Drive tokens are kept.
    /// </summary>
    private void MergeUserLocally(UsersTableData remote)
    {
        local.Users_pull();
        var existing = local.User_pull(remote.ID);
        if (existing == null)
        {
            remote.Completed = remote.Completed ?? new List<CompletedEntry>();
            remote.ToUpload = remote.ToUpload ?? new List<string>();
            local.UsersJson.Add(remote);
            local.Users_Push();
            Debug.Log($"💾 Supabase: added user locally: {remote.Name} ({remote.ID})");
            return;
        }

        if (!string.IsNullOrEmpty(remote.Name)) existing.Name = remote.Name;
        if (!string.IsNullOrEmpty(remote.Status)) existing.Status = remote.Status;
        if (!string.IsNullOrEmpty(remote.Email)) existing.Email = remote.Email;
        if (!string.IsNullOrEmpty(remote.ProfileImageID)) existing.ProfileImageID = remote.ProfileImageID;
        existing.Completed = CompletedEntry.MergeNewest(existing.Completed, remote.Completed);
        local.Users_Push();
        Debug.Log($"💾 Supabase: merged profile into local user: {existing.Name} ({existing.ID})");
    }

    /// <summary>Merges Name and GoogleSheetID of a remote snapshot into the local list (adds new users).</summary>
    private static void MergeSnapshot(List<UsersTableData> localUsers, UsersTableData remote)
    {
        if (remote == null)
            return;

        var existing = localUsers.FirstOrDefault(u => u.ID == remote.ID);
        if (existing != null)
        {
            existing.Name = remote.Name;
          //  existing.GoogleSheetID = remote.GoogleSheetID;
        }
        else
        {
            localUsers.Add(remote);
        }
    }

    /// <summary>Returns the oldest reusable ID from DeletedUserIDs, or null.</summary>
    private async Task<long?> GetDeletedUserID()
    {
        var rows = await Rows_Select(DeletedUserIdsTable, IdColumnName, OrderByIdAscending + "&" + LimitOne);
        var idToken = rows.OfType<JObject>().FirstOrDefault()?[IdColumnName];
        return idToken != null && idToken.Type == JTokenType.Integer ? idToken.Value<long>() : (long?)null;
    }

    /// <summary>Removes a reused ID from DeletedUserIDs.</summary>
    private async Task RemoveDeletedUserID(long id)
    {
        int deletedRows = await Rows_Delete(DeletedUserIdsTable, IdFilter(id.ToString()));
        if (deletedRows >= 0)
            Debug.Log($"🗑 Supabase: removed DeletedUserID: {id}");
    }

    #endregion

    #endregion

    #region Core

    /// <summary>Whether a request may be sent without a signed-in Supabase user.</summary>
    public enum SupabaseRequestAccess
    {
        /// <summary>Requires a user access token; blocked (never sent anonymously) when signed out.</summary>
        Authenticated,
        /// <summary>Public read: sent with the user's token when signed in, otherwise with only the apikey header.</summary>
        Public
    }

    /// <summary>Result of a Supabase HTTP request.</summary>
    private class SupabaseResponse
    {
        public bool Success;
        public long Code;
        public string Text;
        public byte[] Data;
        public string ETag;
        public bool IsNetworkError;
        public bool NotAuthenticated;
    }

    /// <summary>
    /// Upserts rows into a Supabase table (insert, or update on matching ID) in a single request.
    /// Ownership: an empty Owner is filled with the signed-in GAAPP user ID; an existing Owner is never
    /// changed here, and owner_auth_id is never sent (the database sets it from auth.uid()).
    /// </summary>
    /// <returns>True when the upload succeeded or there was nothing to upload.</returns>
    private async Task<bool> Rows_Upload<T>(List<T> items, string table) where T : IHasID
    {
        if (items == null || items.Count == 0)
            return true;

        string linkedUserId = Auth.LinkedGaappUserId;
        var rows = new JArray(items.Where(i => i != null).Select(item =>
        {
            JObject row = ObjectToRow(item);
            row.Remove(OwnerAuthIdColumnName);
            JToken owner = row[OwnerColumnName];
            if (owner != null && (owner.Type == JTokenType.Null || string.IsNullOrWhiteSpace(owner.ToString())) &&
                !string.IsNullOrEmpty(linkedUserId))
                row[OwnerColumnName] = linkedUserId;
            return row;
        }));
        string url = $"{supabaseUrl.TrimEnd('/')}{RestPath}{table}?on_conflict={IdColumnName}";
        var headers = new Dictionary<string, string> { { "Prefer", "resolution=merge-duplicates,return=minimal" } };

        var response = await Send(UnityWebRequest.kHttpVerbPOST, url,
            Encoding.UTF8.GetBytes(rows.ToString(Formatting.None)), JsonContentType, headers);

        if (!response.Success)
        {
            Debug.LogError($"❌ Supabase: upload to '{table}' failed: {response.Code} {AuthErrorParser.SafeDescription(response.Text)}");
            return false;
        }

        var uploadedIds = items.Where(i => i != null).Select(i => i.ID).ToList();
        string idList = string.Join(", ", uploadedIds.Take(MaxLoggedUploadIds));
        if (uploadedIds.Count > MaxLoggedUploadIds)
            idList += $", … (+{uploadedIds.Count - MaxLoggedUploadIds} more)";
        Debug.Log($"📤 Supabase: {rows.Count} row(s) uploaded to '{table}': {idList}");
        return true;
    }

    /// <summary>Maximum number of row IDs listed in a single upload log entry.</summary>
    private const int MaxLoggedUploadIds = 20;

    /// <summary>
    /// Downloads every row of a table whose ID is in <paramref name="ids"/> (chunked, parallel).
    /// <paramref name="columns"/> is a PostgREST select list, e.g. "ID,LastUpdated" (default: all columns).
    /// </summary>
    private async Task<List<JObject>> Rows_Download(string table, IEnumerable<string> ids, string columns = AllColumns)
    {
        var chunks = ids.Where(id => !string.IsNullOrWhiteSpace(id)).Distinct()
            .Select((id, index) => (id, index))
            .GroupBy(x => x.index / MaxIdsPerQuery, x => x.id)
            .Select(g => g.ToList())
            .ToList();

        var results = await Task.WhenAll(chunks.Select(async chunk =>
        {
            string idList = string.Join(",", chunk.Select(id => "\"" + id.Replace("\"", "\\\"") + "\""));
            string url = $"{supabaseUrl.TrimEnd('/')}{RestPath}{table}?select={columns}&{IdColumnName}=in.{Uri.EscapeDataString("(" + idList + ")")}";

            var response = await Send(UnityWebRequest.kHttpVerbGET, url, null, null, null, SupabaseRequestAccess.Public);
            if (!response.Success)
            {
                Debug.LogError($"❌ Supabase: download from '{table}' failed: {response.Code} {response.Text}");
                return new List<JObject>();
            }

            return JArray.Parse(response.Text).OfType<JObject>().ToList();
        }));

        return results.SelectMany(r => r).ToList();
    }

    /// <summary>Builds the PostgREST URL of a table.</summary>
    private string TableUrl(string table) => $"{supabaseUrl.TrimEnd('/')}{RestPath}{table}";

    /// <summary>Returns a PostgREST "ID=eq.{id}" filter.</summary>
    private static string IdFilter(string id) => IdColumnName + "=" + EqualsOperator + Uri.EscapeDataString(id ?? string.Empty);

    /// <summary>Returns a PostgREST "{column}=eq.{value}" filter with an URL-escaped value.</summary>
    private static string EqualsFilter(string column, string value) => column + "=" + EqualsOperator + Uri.EscapeDataString(value ?? string.Empty);

    /// <summary>
    /// GETs rows of a table: {url}/rest/v1/{table}?select={select}&amp;{filterQuery}.
    /// Returns an empty array on failure.
    /// </summary>
    private async Task<JArray> Rows_Select(string table, string select, string filterQuery)
    {
        string url = $"{TableUrl(table)}?select={select}";
        if (!string.IsNullOrEmpty(filterQuery))
            url += "&" + filterQuery;

        var response = await Send(UnityWebRequest.kHttpVerbGET, url, null, null, null);
        if (!response.Success)
        {
            Debug.LogError($"❌ Supabase: select from '{table}' failed: {response.Code} {response.Text}");
            return new JArray();
        }

        try { return JArray.Parse(response.Text); }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase: could not parse '{table}' rows: {ex.Message}");
            return new JArray();
        }
    }

    /// <summary>
    /// PATCHes every row matching <paramref name="filterQuery"/> with <paramref name="values"/>.
    /// Returns the number of affected rows, or -1 on HTTP failure.
    /// </summary>
    private async Task<int> Rows_Patch(string table, string filterQuery, JObject values)
    {
        string url = $"{TableUrl(table)}?{filterQuery}";
        var headers = new Dictionary<string, string> { { PreferHeaderName, PreferReturnRepresentation } };

        var response = await Send(HttpVerbPatch, url,
            Encoding.UTF8.GetBytes(values.ToString(Formatting.None)), JsonContentType, headers);

        if (!response.Success)
        {
            Debug.LogError($"❌ Supabase: update of '{table}' failed: {response.Code} {response.Text}");
            return -1;
        }

        return CountRows(response.Text);
    }

    /// <summary>POSTs a single row and returns the inserted row (null on failure) plus the failure category.</summary>
    private async Task<(JObject Row, AuthErrorKind Error)> Row_Insert_WithError(string table, JObject values)
    {
        var headers = new Dictionary<string, string> { { PreferHeaderName, PreferReturnRepresentation } };

        var response = await Send(UnityWebRequest.kHttpVerbPOST, TableUrl(table),
            Encoding.UTF8.GetBytes(values.ToString(Formatting.None)), JsonContentType, headers);

        if (!response.Success)
        {
            AuthErrorKind error = response.NotAuthenticated
                ? AuthErrorKind.NotAuthenticated
                : AuthErrorParser.Classify(response.Code, response.Text, response.IsNetworkError);
            Debug.LogError($"❌ Supabase: insert into '{table}' failed: {response.Code} {error} {AuthErrorParser.SafeDescription(response.Text)}");
            return (null, error);
        }

        try { return (JArray.Parse(response.Text).OfType<JObject>().FirstOrDefault(), AuthErrorKind.None); }
        catch (Exception ex)
        {
            Debug.LogError($"❌ Supabase: could not parse insert response of '{table}': {ex.Message}");
            return (null, AuthErrorKind.Unknown);
        }
    }

    /// <summary>DELETEs every row matching <paramref name="filterQuery"/>. Returns the affected row count, or -1 on HTTP failure.</summary>
    private async Task<int> Rows_Delete(string table, string filterQuery)
    {
        string url = $"{TableUrl(table)}?{filterQuery}";
        var headers = new Dictionary<string, string> { { PreferHeaderName, PreferReturnRepresentation } };

        var response = await Send(UnityWebRequest.kHttpVerbDELETE, url, null, null, headers);
        if (!response.Success)
        {
            Debug.LogError($"❌ Supabase: delete from '{table}' failed: {response.Code} {response.Text}");
            return -1;
        }

        return CountRows(response.Text);
    }

    /// <summary>Counts the rows of a "return=representation" response (0 when empty or unparsable).</summary>
    private static int CountRows(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return 0;

        try { return JArray.Parse(responseText).Count; }
        catch { return 0; }
    }

    /// <summary>
    /// Sends a request to Supabase (throttled). Headers: "apikey: publishable key" always, and
    /// "Authorization: Bearer user access token" when a session exists. The publishable key is never
    /// used as a bearer token. <see cref="SupabaseRequestAccess.Authenticated"/> requests are blocked
    /// when signed out instead of falling back to anonymous access. A 401 triggers one session refresh
    /// and retry.
    /// </summary>
    private async Task<SupabaseResponse> Send(string method, string url, byte[] body, string contentType,
        Dictionary<string, string> headers, SupabaseRequestAccess access = SupabaseRequestAccess.Authenticated)
    {
        if (string.IsNullOrWhiteSpace(supabaseUrl) || string.IsNullOrWhiteSpace(supabaseAnonKey))
        {
            Debug.LogError("❌ Supabase: supabaseUrl / supabaseAnonKey are not set.");
            return new SupabaseResponse { Success = false, Text = "Supabase not configured" };
        }

        string accessToken = await Auth.GetValidAccessTokenAsync();
        if (access == SupabaseRequestAccess.Authenticated && string.IsNullOrEmpty(accessToken))
        {
            Debug.LogWarning($"🔒 Supabase: blocked {method} {DescribeEndpoint(url)} — not signed in.");
            return new SupabaseResponse { Success = false, Code = HttpUnauthorized, Text = NotSignedInResponseText, NotAuthenticated = true };
        }

        SupabaseResponse response = await SendOnce(method, url, body, contentType, headers, accessToken);

        if (!string.IsNullOrEmpty(accessToken) && IsExpiredTokenResponse(response))
        {
            AuthResult refresh = await Auth.Auth_RefreshSession();
            string retryToken = refresh.Success ? await Auth.GetValidAccessTokenAsync() : null;

            if (!string.IsNullOrEmpty(retryToken))
                response = await SendOnce(method, url, body, contentType, headers, retryToken);
            else if (access == SupabaseRequestAccess.Public)
                response = await SendOnce(method, url, body, contentType, headers, null);
            else
                response.NotAuthenticated = true;
        }

        if (!response.Success && !response.NotAuthenticated &&
            AuthErrorParser.Classify(response.Code, response.Text, response.IsNetworkError) == AuthErrorKind.PermissionDenied)
            Debug.LogWarning($"🔒 Supabase: permission denied (RLS) for {method} {DescribeEndpoint(url)}. A server-side policy or function is required.");

        return response;
    }

    /// <summary>Performs one HTTP request with the given (possibly null) user access token.</summary>
    private async Task<SupabaseResponse> SendOnce(string method, string url, byte[] body, string contentType,
        Dictionary<string, string> headers, string accessToken)
    {
        await AcquireRequestSlotAsync();
        try
        {
            using (var request = new UnityWebRequest(url, method))
            {
                request.downloadHandler = new DownloadHandlerBuffer();
                if (body != null)
                {
                    request.uploadHandler = new UploadHandlerRaw(body);
                    request.SetRequestHeader("Content-Type", contentType);
                }

                request.SetRequestHeader("apikey", supabaseAnonKey);
                if (!string.IsNullOrEmpty(accessToken))
                    request.SetRequestHeader("Authorization", "Bearer " + accessToken);

                if (headers != null)
                    foreach (var header in headers)
                        request.SetRequestHeader(header.Key, header.Value);

                await request.SendWebRequest();

                return new SupabaseResponse
                {
                    Success = request.result == UnityWebRequest.Result.Success,
                    Code = request.responseCode,
                    Text = request.downloadHandler?.text,
                    Data = request.downloadHandler?.data,
                    ETag = request.GetResponseHeader("ETag"),
                    IsNetworkError = request.result == UnityWebRequest.Result.ConnectionError
                };
            }
        }
        finally
        {
            ReleaseRequestSlot();
        }
    }

    /// <summary>True for 401 responses and Storage's "jwt expired" errors (which may use other status codes).</summary>
    private static bool IsExpiredTokenResponse(SupabaseResponse response) =>
        !response.Success &&
        (response.Code == HttpUnauthorized ||
         (response.Text != null && response.Text.IndexOf(JwtExpiredMarker, StringComparison.OrdinalIgnoreCase) >= 0));

    /// <summary>Endpoint path without the query string (keeps logs short and free of filter values).</summary>
    private static string DescribeEndpoint(string url)
    {
        int queryIndex = url.IndexOf('?');
        string withoutQuery = queryIndex >= 0 ? url.Substring(0, queryIndex) : url;
        int pathIndex = withoutQuery.IndexOf("/", withoutQuery.IndexOf("//", StringComparison.Ordinal) + 2, StringComparison.Ordinal);
        return pathIndex >= 0 ? withoutQuery.Substring(pathIndex) : withoutQuery;
    }

    private float lastSignInToUploadNoticeTime = float.NegativeInfinity;
    private const float SignInNoticeCooldownSeconds = 3f;

    /// <summary>
    /// Returns true when a Supabase session linked to a GAAPP profile exists for cloud writes. Otherwise
    /// logs, shows one "Sign in to upload" notice (throttled) and returns false.
    /// </summary>
    private bool EnsureSignedInForCloudWrite(string operation)
    {
        if (AuthFlow.HasLinkedProfile)
            return true;

        Debug.LogWarning($"🔒 Supabase.{operation}: skipped — sign in to upload.");
        if (Time.unscaledTime - lastSignInToUploadNoticeTime > SignInNoticeCooldownSeconds)
        {
            lastSignInToUploadNoticeTime = Time.unscaledTime;
            notificationManager?.String(SignInToUploadMessage);
        }
        return false;
    }

    /// <summary>Waits on the main thread (frame by frame) until a request slot is free. WebGL-safe.</summary>
    private async Task AcquireRequestSlotAsync()
    {
        while (activeRequestCount >= MaxConcurrentRequests)
            await Awaitable.NextFrameAsync();

        activeRequestCount++;
    }

    /// <summary>Frees a request slot taken by <see cref="AcquireRequestSlotAsync"/>.</summary>
    private void ReleaseRequestSlot() => activeRequestCount = Mathf.Max(0, activeRequestCount - 1);

    #endregion

    #region Helpers

    private static readonly Dictionary<Type, List<(string Name, bool IsList, bool Ignored)>> columnCache =
        new Dictionary<Type, List<(string, bool, bool)>>();

    /// <summary>Column info (JSON name, is list, is local-only) for every serializable property of a type.</summary>
    private static List<(string Name, bool IsList, bool Ignored)> GetColumns(Type type)
    {
        if (columnCache.TryGetValue(type, out var cached))
            return cached;

        var columns = type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .Where(p => p.GetCustomAttribute<JsonIgnoreAttribute>() == null)
            .Select(p => (
                Name: p.GetCustomAttribute<JsonPropertyAttribute>()?.PropertyName ?? p.Name,
                IsList: p.PropertyType.IsGenericType && p.PropertyType.GetGenericTypeDefinition() == typeof(List<>),
                Ignored: p.GetCustomAttribute<SheetIgnoreAttribute>() != null))
            .ToList();

        columnCache[type] = columns;
        return columns;
    }

    /// <summary>Serializes an item for upload: drops local-only columns and always writes lists as arrays.</summary>
    private static JObject ObjectToRow<T>(T item)
    {
        JObject row = JObject.FromObject(item);

        foreach (var column in GetColumns(typeof(T)))
        {
            if (column.Ignored)
            {
                row.Remove(column.Name);
                continue;
            }

            JToken token = row[column.Name];

            // "Editers" is NOT NULL in every content table: send [] instead of null.
            if (column.Name == EditersColumnName && (token == null || token.Type == JTokenType.Null))
                row[column.Name] = new JArray();
            else if (column.IsList && token != null && token.Type != JTokenType.Array && token.Type != JTokenType.Null)
                row[column.Name] = new JArray(token);
        }

        return row;
    }

    /// <summary>Normalizes list columns (null/scalar/JSON string → array) and converts a row to <typeparamref name="T"/>.</summary>
    private static T RowToObject<T>(JObject row) where T : class
    {
        if (row == null)
            return null;

        foreach (var column in GetColumns(typeof(T)).Where(c => c.IsList))
        {
            JToken token = row[column.Name];
            if (token == null || token.Type == JTokenType.Null)
            {
                row[column.Name] = new JArray();
            }
            else if (token.Type == JTokenType.String)
            {
                string text = token.ToString();
                if (string.IsNullOrWhiteSpace(text))
                    row[column.Name] = new JArray();
                else if (text.TrimStart().StartsWith("["))
                    row[column.Name] = JArray.Parse(text);
                else
                    row[column.Name] = new JArray(text);
            }
            else if (token.Type != JTokenType.Array)
            {
                row[column.Name] = new JArray(token);
            }
        }

        try
        {
            return row.ToObject<T>();
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"⚠️ Supabase: could not parse {typeof(T).Name} row '{row[IdColumnName]}': {ex.Message}");
            return null;
        }
    }

    /// <summary>Parses a "Type,ID" component reference.</summary>
    private static bool TryParseReference(string reference, out string type, out string id)
    {
        type = id = null;
        if (string.IsNullOrWhiteSpace(reference))
            return false;

        int separatorIndex = reference.IndexOf(ComponentReferenceSeparator);
        if (separatorIndex <= 0 || separatorIndex >= reference.Length - 1)
            return false;

        type = reference.Substring(0, separatorIndex);
        id = reference.Substring(separatorIndex + 1);
        return true;
    }

    private static List<T> PullAll<T>(IEnumerable<string> ids, Func<string, T> pull) where T : class =>
        ids.Select(pull).Where(item => item != null).ToList();

    private static void AddIfNotEmpty(HashSet<string> set, string value)
    {
        if (!string.IsNullOrWhiteSpace(value))
            set.Add(value);
    }

    /// <summary>Replaces the item with the same ID in the list, or adds it if missing.</summary>
    private static void UpsertById<T>(List<T> items, T newItem) where T : IHasID
    {
        int existingIndex = items.FindIndex(item => item.ID == newItem.ID);
        if (existingIndex >= 0) items[existingIndex] = newItem;
        else items.Add(newItem);
    }

    /// <summary>Reference-counted loading spinner so overlapping calls don't hide it early.</summary>
    private void SetSpinner(bool show)
    {
        spinnerUsers = Mathf.Max(0, spinnerUsers + (show ? 1 : -1));
        if (pageManager != null && pageManager.loading_Spinner != null)
            pageManager.loading_Spinner.SetActive(spinnerUsers > 0);
    }

    #endregion
}
