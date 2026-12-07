using System;
using System.Threading.Tasks;
using UnityEngine;

/// <summary>High-level authentication state shown to the user.</summary>
public enum AuthFlowState
{
    SignedOut,
    Restoring,
    Authenticating,
    LoadingProfile,
    NeedsEmailVerification,
    NeedsProfile,
    SignedIn,
    Offline
}

/// <summary>
/// Connects Supabase Auth sessions to the existing numeric GAAPP user system:
/// session → auth.uid() → Users.SupabaseUserAuth → Users.ID → local profile.
/// A local profile is only loaded when the current Supabase session is linked to it, so a stored
/// PlayerPrefs ID or a quick sign-in button never grants access on its own.
/// Created automatically by <see cref="Supabase"/>.
/// </summary>
public class AuthFlowController : MonoBehaviour
{
    private const string GuestUserId = "0";
    private const string ActiveUserIdPrefKey = "ActiveUserID";
    private const string SigningInMessage = "Signing in…";
    private const string LoadingProfileMessage = "Loading your profile…";
    private const string ChooseNameMessage = "Choose a name to finish creating your GAAPP account.";
    private const string SignInAgainMessageFormat = "Please sign in to continue as {0}.";
    private const string OfflineMessage = "Offline: using your saved profile. Changes will sync when you reconnect.";
    private const string ProfileLoadFailedMessage = "Could not load your profile. Check your connection and try again.";
    private const string LinkConflictMessage =
        "A GAAPP account with this email is already linked to a different sign-in. Sign in with that method, or contact support.";
    private const string SignedOutMessage = "Signed out.";
    private const string AccountDeletedMessage = "Your account has been deleted.";

    private Supabase supabase;
    private SupabaseAuth auth;

    /// <summary>Current authentication state.</summary>
    public AuthFlowState State { get; private set; } = AuthFlowState.SignedOut;

    /// <summary>Last user-facing status message (safe to display).</summary>
    public string StatusMessage { get; private set; }

    /// <summary>Email to prefill in the sign-in form (set when a stored profile asks to sign in).</summary>
    public string PendingSignInEmail { get; private set; }

    /// <summary>Raised whenever <see cref="State"/> or <see cref="StatusMessage"/> changes.</summary>
    public event Action<AuthFlowState, string> StateChanged;

    private UserManager UserManager => supabase.userManager;
    private Local LocalDatabase => supabase.local;
    private PageManager PageManager => supabase.pageManager;

    #region Setup

    /// <summary>Wires the controller to the data layer. Called by <see cref="Supabase"/>.</summary>
    public void Initialize(Supabase owner)
    {
        if (supabase != null)
            return;

        supabase = owner;
        auth = owner.Auth;
        auth.RedirectSignInCompleted += OnRedirectSignInCompleted;
        auth.SessionExpired += OnSessionExpired;
    }

    private void OnDestroy()
    {
        if (auth == null)
            return;
        auth.RedirectSignInCompleted -= OnRedirectSignInCompleted;
        auth.SessionExpired -= OnSessionExpired;
    }

    #endregion

    #region Startup

    /// <summary>
    /// Startup authentication (call after the guest profile is loaded): processes an OAuth/email
    /// callback if present, otherwise restores and refreshes the stored session, resolves the linked
    /// GAAPP user and loads it. Without a valid session the app stays on the guest profile.
    /// </summary>
    public async Task StartupAsync()
    {
        string previousActiveUserId = PlayerPrefs.GetString(ActiveUserIdPrefKey, GuestUserId);
        SetState(AuthFlowState.Restoring, null);

        AuthResult callback = await auth.ConsumeStartupCallbackAsync();
        if (callback != null && callback.Success)
            return; // OnRedirectSignInCompleted finishes the sign-in.

        AuthResult restore = await auth.Auth_RestoreSession();
        if (restore.Success)
        {
            await CompleteSignInAsync(false);
            return;
        }

        if (restore.Error == AuthErrorKind.NetworkError && TryLoadOfflineProfile())
            return;

        EnterGuest(restore.Error == AuthErrorKind.SessionExpired ? restore.Message : null);

        // The last active account may still have a stored session (e.g. after switching accounts).
        if (previousActiveUserId != GuestUserId && auth.HasStoredAccountSession(previousActiveUserId))
        {
            await SwitchToStoredAccountAsync(previousActiveUserId);
            return;
        }

        // Previously signed in on an old build (no Supabase session yet): ask for sign-in once.
        if (previousActiveUserId != GuestUserId && LocalDatabase.User_pull(previousActiveUserId) != null)
            RequestProfileSignIn(previousActiveUserId);
    }

    #endregion

    #region Sign In / Sign Up / Sign Out

    /// <summary>Email/password sign-in followed by GAAPP profile resolution.</summary>
    public async Task<AuthResult> SignInWithEmailAsync(string email, string password)
    {
        SetState(AuthFlowState.Authenticating, SigningInMessage);
        AuthResult result = await auth.Auth_SignIn(email, password);
        if (!result.Success)
        {
            SetState(result.Error == AuthErrorKind.EmailNotConfirmed ? AuthFlowState.NeedsEmailVerification : AuthFlowState.SignedOut, result.Message);
            return result;
        }
        return await CompleteSignInAsync(true);
    }

    /// <summary>Email/password registration. Usually ends in <see cref="AuthFlowState.NeedsEmailVerification"/>.</summary>
    public async Task<AuthResult> SignUpWithEmailAsync(string email, string password)
    {
        SetState(AuthFlowState.Authenticating, "Creating your account…");
        AuthResult result = await auth.Auth_SignUp(email, password);
        if (!result.Success)
        {
            SetState(AuthFlowState.SignedOut, result.Message);
            return result;
        }

        if (!auth.HasSession || !auth.IsEmailConfirmed)
        {
            if (auth.HasSession)
                await auth.Auth_SignOut(); // unverified sessions must not claim or create GAAPP accounts
            PendingSignInEmail = email;
            SetState(AuthFlowState.NeedsEmailVerification, result.Message);
            return result;
        }

        return await CompleteSignInAsync(true);
    }

    /// <summary>Starts Google sign-in via Supabase OAuth; completion arrives through the redirect callback.</summary>
    public async Task<AuthResult> SignInWithGoogleAsync()
    {
        AuthResult result = await auth.Auth_SignInWithGoogle();
        SetState(result.Success ? AuthFlowState.Authenticating : AuthFlowState.SignedOut, result.Message);
        return result;
    }

    /// <summary>Re-sends the verification email for the given (or pending) address.</summary>
    public async Task<AuthResult> ResendVerificationAsync(string email)
    {
        AuthResult result = await auth.Auth_ResendVerification(string.IsNullOrWhiteSpace(email) ? PendingSignInEmail : email);
        SetState(State, result.Message);
        return result;
    }

    /// <summary>
    /// Backup sign-in, step 1: emails a one-time code to an existing account (never creates an account).
    /// </summary>
    public async Task<AuthResult> SendEmailCodeAsync(string email)
    {
        AuthResult result = await auth.Auth_SendEmailOtp(email);
        if (result.Success)
            PendingSignInEmail = email?.Trim();
        SetState(State, result.Message);
        return result;
    }

    /// <summary>
    /// Backup sign-in, step 2: verifies the emailed code, then runs the same profile initialization as
    /// Google sign-in, restricted to an already-linked GAAPP account (no claim, no profile creation).
    /// </summary>
    public async Task<AuthResult> VerifyEmailCodeAsync(string email, string code)
    {
        SetState(AuthFlowState.Authenticating, SigningInMessage);
        AuthResult result = await auth.Auth_VerifyEmailOtp(email, code);
        if (!result.Success)
        {
            SetState(AuthFlowState.SignedOut, result.Message);
            return result;
        }
        return await CompleteSignInAsync(true, AccountResolution.LinkedOnly);
    }

    /// <summary>
    /// Signs out of Supabase: uploads queued completions first (best effort), then revokes and clears
    /// the session. Local adventure files and the user's cloud account/content are not deleted.
    /// </summary>
    public async Task SignOutAsync()
    {
        string activeUserId = UserManager != null ? UserManager.ID : null;
        if (auth.HasSession && activeUserId != GuestUserId && auth.LinkedGaappUserId == activeUserId)
        {
            try { await supabase.User_Sync_Completed_async(); }
            catch (Exception ex) { Debug.LogWarning("⚠️ Auth: could not sync completions before sign-out: " + ex.Message); }
        }

        await auth.Auth_SignOut();
        PendingSignInEmail = null;
        SetState(AuthFlowState.SignedOut, SignedOutMessage);
    }

    /// <summary>
    /// Switch account, step 1: uploads queued completions (best effort) and puts the current session
    /// aside without revoking it, so the account can be switched back to without signing in again.
    /// </summary>
    public async Task ParkSessionForSwitchAsync()
    {
        await SyncActiveUserCompletionsAsync();
        auth.Auth_ParkSession();
        PendingSignInEmail = null;
        SetState(AuthFlowState.SignedOut, null);
    }

    /// <summary>
    /// Quick sign-in: switches to a GAAPP account using its session stored on this device and loads the
    /// profile. Asks the user to sign in only when no valid stored session exists for that account.
    /// </summary>
    public async Task<AuthResult> SwitchToStoredAccountAsync(string gaappUserId)
    {
        if (IsProfileAuthorized(gaappUserId))
        {
            LoadProfileLocally(gaappUserId);
            SetState(AuthFlowState.SignedIn, null);
            return AuthResult.Ok();
        }

        if (!auth.HasStoredAccountSession(gaappUserId))
        {
            RequestProfileSignIn(gaappUserId);
            return AuthResult.Fail(AuthErrorKind.NotAuthenticated);
        }

        await SyncActiveUserCompletionsAsync();

        SetState(AuthFlowState.LoadingProfile, LoadingProfileMessage);
        AuthResult switchResult = await auth.Auth_SwitchToStoredAccount(gaappUserId);
        if (!switchResult.Success)
        {
            if (switchResult.Error == AuthErrorKind.NetworkError && TryLoadOfflineProfile())
                return AuthResult.Ok(OfflineMessage);

            // Stored session missing or revoked: fall back to a normal sign-in for this account.
            RequestProfileSignIn(gaappUserId);
            return switchResult;
        }

        AuthResult loadResult = await LoadAuthenticatedProfileAsync(gaappUserId, false);
        if (loadResult.Success)
            ClosePopUps();
        return loadResult;
    }

    /// <summary>Uploads queued completions of the active, session-linked profile before its session changes.</summary>
    private async Task SyncActiveUserCompletionsAsync()
    {
        string activeUserId = UserManager != null ? UserManager.ID : null;
        if (!auth.HasSession || activeUserId == GuestUserId || auth.LinkedGaappUserId != activeUserId)
            return;

        try { await supabase.User_Sync_Completed_async(); }
        catch (Exception ex) { Debug.LogWarning("⚠️ Auth: could not sync completions before switching account: " + ex.Message); }
    }

    /// <summary>
    /// Creates the GAAPP profile for the signed-in, email-verified Supabase user (name chosen in the
    /// existing sign-up popup) and loads it.
    /// </summary>
    public async Task<AuthResult> CreateProfileAsync(string name)
    {
        if (!auth.HasSession)
            return Fail(AuthErrorKind.NotAuthenticated, AuthFlowState.SignedOut);
        if (!auth.IsEmailConfirmed)
            return Fail(AuthErrorKind.EmailNotConfirmed, AuthFlowState.NeedsEmailVerification);

        // Never create a second profile for an account that is already linked.
        GaappUserIdResult lookup = await auth.Auth_GetGAAPPUserID();
        if (lookup.Result.Success)
            return await LoadAuthenticatedProfileAsync(lookup.UserId, true);
        if (lookup.Result.Error != AuthErrorKind.ProfileMissing)
            return Fail(lookup.Result.Error, AuthFlowState.NeedsProfile);

        string newUserId = await supabase.GAAPP_User_Push_Name_Email_Pull_ID(name, auth.Email);
        if (string.IsNullOrEmpty(newUserId))
        {
            AuthErrorKind error = supabase.LastProfileCreateError;
            return error == AuthErrorKind.AccountLinkConflict
                ? Fail(error, AuthFlowState.NeedsProfile, LinkConflictMessage)
                : Fail(error, AuthFlowState.NeedsProfile);
        }

        auth.SetLinkedGaappUserId(newUserId);
        return await LoadAuthenticatedProfileAsync(newUserId, true);
    }

    /// <summary>
    /// Permanently deletes the signed-in account through the server-side "delete-account" function,
    /// then clears the local Supabase session. Local profile cleanup is done by the caller
    /// (<see cref="UserManager.DeleteAccountAsync"/>). Nothing is cleared when the server reports failure.
    /// </summary>
    public async Task<AuthResult> DeleteAccountAsync()
    {
        if (!auth.HasSession)
            return Fail(AuthErrorKind.NotAuthenticated, AuthFlowState.SignedOut);

        AuthResult result = await supabase.Account_Delete_Async();
        if (!result.Success)
        {
            SetState(State, result.Message);
            return result;
        }

        // The Auth user no longer exists: clear the local session (the server logout call may fail harmlessly).
        await auth.Auth_SignOut();
        PendingSignInEmail = null;
        SetState(AuthFlowState.SignedOut, AccountDeletedMessage);
        return AuthResult.Ok(AccountDeletedMessage);
    }

    #endregion

    #region Profile Access

    /// <summary>
    /// True when the given GAAPP user may be loaded: the guest profile, or the profile linked to the
    /// current Supabase session (including an offline session restored from secure storage).
    /// </summary>
    public bool IsProfileAuthorized(string gaappUserId) =>
        gaappUserId == GuestUserId ||
        (auth != null && auth.HasSession && !string.IsNullOrEmpty(gaappUserId) && auth.LinkedGaappUserId == gaappUserId);

    /// <summary>True when a Supabase session is linked to a GAAPP profile (required for cloud writes).</summary>
    public bool HasLinkedProfile => auth != null && auth.HasSession && !string.IsNullOrEmpty(auth.LinkedGaappUserId);

    /// <summary>
    /// Called when a stored profile (quick sign-in / previous session) is selected without a matching
    /// session: opens the sign-in popup with the profile's email prefilled instead of granting access.
    /// </summary>
    public void RequestProfileSignIn(string gaappUserId)
    {
        LocalDatabase.Users_pull();
        UsersTableData user = LocalDatabase.User_pull(gaappUserId);
        PendingSignInEmail = user?.Email;
        string message = string.Format(SignInAgainMessageFormat, user?.Name ?? gaappUserId);
        SetState(AuthFlowState.SignedOut, message);
        Notify(message);
        if (PageManager != null)
            PageManager.ChangeSignInPage();
    }

    #endregion

    #region Internal Flow

    private async void OnRedirectSignInCompleted(AuthResult result)
    {
        if (!result.Success)
        {
            SetState(AuthFlowState.SignedOut, result.Message);
            Notify(result.Message);
            return;
        }

        try { await CompleteSignInAsync(true); }
        catch (Exception ex) { Debug.LogError("❌ Auth: completing redirect sign-in failed: " + ex.Message); }
    }

    private void OnSessionExpired(AuthResult result)
    {
        bool wasSignedIn = UserManager != null && UserManager.ID != GuestUserId;
        EnterGuest(result.Message);
        if (wasSignedIn)
        {
            Notify(result.Message);
            if (PageManager != null)
                PageManager.ChangeSignInPage();
        }
    }

    /// <summary>How <see cref="CompleteSignInAsync"/> may resolve a session that has no linked GAAPP user.</summary>
    private enum AccountResolution
    {
        /// <summary>Existing behavior (Google / password): claim by verified email, else offer profile creation.</summary>
        ClaimOrCreate,
        /// <summary>Backup email-code sign-in: only an already-linked Users row is accepted; otherwise sign out and stop.</summary>
        LinkedOnly
    }

    /// <summary>Resolves (or claims) the GAAPP profile for the current session and loads it.</summary>
    private async Task<AuthResult> CompleteSignInAsync(bool isInteractive, AccountResolution resolution = AccountResolution.ClaimOrCreate)
    {
        if (!auth.IsEmailConfirmed)
        {
            await auth.Auth_SignOut();
            return Fail(AuthErrorKind.EmailNotConfirmed, AuthFlowState.NeedsEmailVerification);
        }

        SetState(AuthFlowState.LoadingProfile, LoadingProfileMessage);
        GaappUserIdResult lookup = await auth.Auth_GetGAAPPUserID();
        string gaappUserId = lookup.UserId;

        if (!lookup.Result.Success && lookup.Result.Error != AuthErrorKind.ProfileMissing)
        {
            if (lookup.Result.Error == AuthErrorKind.NetworkError && TryLoadOfflineProfile())
                return AuthResult.Ok(OfflineMessage);
            EnterGuest(null);
            return Fail(lookup.Result.Error, AuthFlowState.SignedOut);
        }

        if (string.IsNullOrEmpty(gaappUserId) && resolution == AccountResolution.LinkedOnly)
        {
            // Never claim or create from the backup path: matching is not guaranteed, so stop safely.
            Debug.LogWarning("⚠️ Auth: email-code sign-in succeeded but no Users row is linked to this auth user; signing out.");
            await auth.Auth_SignOut();
            EnterGuest(null);
            return Fail(AuthErrorKind.AccountNotLinked, AuthFlowState.SignedOut);
        }

        if (string.IsNullOrEmpty(gaappUserId))
        {
            GaappUserIdResult claim = await supabase.User_Claim_By_Verified_Email();
            if (claim.Result.Success)
            {
                gaappUserId = claim.UserId;
            }
            else if (claim.Result.Error == AuthErrorKind.AccountLinkConflict)
            {
                ShowCreateProfilePopUp();
                return Fail(claim.Result.Error, AuthFlowState.NeedsProfile, LinkConflictMessage);
            }
            else if (claim.Result.Error == AuthErrorKind.NetworkError)
            {
                EnterGuest(null);
                return Fail(claim.Result.Error, AuthFlowState.SignedOut);
            }
        }

        if (string.IsNullOrEmpty(gaappUserId))
        {
            ShowCreateProfilePopUp();
            SetState(AuthFlowState.NeedsProfile, ChooseNameMessage);
            return AuthResult.Fail(AuthErrorKind.ProfileMissing, ChooseNameMessage);
        }

        auth.SetLinkedGaappUserId(gaappUserId);
        return await LoadAuthenticatedProfileAsync(gaappUserId, isInteractive);
    }

    /// <summary>Downloads (merges) the profile, loads it into the UI and closes the sign-in popups.</summary>
    private async Task<AuthResult> LoadAuthenticatedProfileAsync(string gaappUserId, bool isInteractive)
    {
        bool downloaded = await supabase.User_Pull(gaappUserId);
        LocalDatabase.Users_pull();
        if (!downloaded && LocalDatabase.User_pull(gaappUserId) == null)
        {
            EnterGuest(null);
            return Fail(AuthErrorKind.NetworkError, AuthFlowState.SignedOut, ProfileLoadFailedMessage);
        }

        LoadProfileLocally(gaappUserId);
        _ = UserManager.Users_Pull_ProfileImageAsync();

        if (isInteractive)
        {
            ClosePopUps();
            if (PageManager != null)
                PageManager.OpenMergePopUp();
        }

        PendingSignInEmail = null;
        SetState(AuthFlowState.SignedIn, null);
        Debug.Log($"✅ Auth: GAAPP user {gaappUserId} loaded.");
        return AuthResult.Ok();
    }

    /// <summary>Loads the session's cached profile when the server is unreachable (session kept for retry).</summary>
    private bool TryLoadOfflineProfile()
    {
        string gaappUserId = auth.LinkedGaappUserId;
        if (!auth.HasSession || string.IsNullOrEmpty(gaappUserId))
            return false;

        LocalDatabase.Users_pull();
        if (LocalDatabase.User_pull(gaappUserId) == null)
            return false;

        LoadProfileLocally(gaappUserId);
        SetState(AuthFlowState.Offline, OfflineMessage);
        Notify(OfflineMessage);
        return true;
    }

    private void LoadProfileLocally(string gaappUserId)
    {
        // ActiveUserID remains a UI hint for older code; it is never trusted without a linked session.
        PlayerPrefs.SetString(ActiveUserIdPrefKey, gaappUserId);
        LocalDatabase.SignInUserIDList_Update(gaappUserId);
        UserManager.LoadLocalUser(gaappUserId);
    }

    private void EnterGuest(string message)
    {
        if (UserManager != null && UserManager.ID != GuestUserId)
            UserManager.ResetToGuest();
        SetState(AuthFlowState.SignedOut, message);
    }

    private void ShowCreateProfilePopUp()
    {
        UserManager.Email = auth.Email;
        if (supabase.GoogleSignUpEmail != null)
            supabase.GoogleSignUpEmail.text = auth.Email;
        SetActiveSafe(supabase.SignInPopUp, false);
        SetActiveSafe(supabase.SignUpPopUp, true);
    }

    private void ClosePopUps()
    {
        if (PageManager != null)
            SetActiveSafe(PageManager.SignInOrUpPopUp, false);
        SetActiveSafe(supabase.SignInPopUp, false);
        SetActiveSafe(supabase.SignUpPopUp, false);
    }

    private static void SetActiveSafe(GameObject target, bool isActive)
    {
        if (target != null)
            target.SetActive(isActive);
    }

    private AuthResult Fail(AuthErrorKind error, AuthFlowState state, string message = null)
    {
        AuthResult result = AuthResult.Fail(error, message);
        SetState(state, result.Message);
        return result;
    }

    private void SetState(AuthFlowState state, string message)
    {
        State = state;
        StatusMessage = message;
        Debug.Log($"🔐 Auth: {state}{(string.IsNullOrEmpty(message) ? string.Empty : " — " + message)}");
        StateChanged?.Invoke(state, message);
    }

    private void Notify(string message)
    {
        if (!string.IsNullOrEmpty(message) && supabase.notificationManager != null)
            supabase.notificationManager.String(message);
    }

    #endregion
}
