#if UNITY_WEBGL && !UNITY_EDITOR
#define GA_AUTH_WEBGL
#elif (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
#define GA_AUTH_MOBILE
#else
#define GA_AUTH_DESKTOP
#endif

using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.Networking;
#if GA_AUTH_DESKTOP
using System.Net;
#endif

/// <summary>
/// Centralized Supabase Auth client: email/password, Google OAuth (Authorization Code + PKCE),
/// session restore/refresh and secure session persistence. Owns the user's access/refresh tokens;
/// nothing else in GAAPP stores them. Created automatically by <see cref="Supabase"/>.
/// </summary>
public class SupabaseAuth : MonoBehaviour
{
    #region Config

    /// <summary>Custom URL scheme used for mobile OAuth / email-confirmation callbacks.</summary>
    public const string MobileRedirectScheme = "gaapp";

    /// <summary>Mobile callback URL (must be in the Supabase redirect allow list).</summary>
    public const string MobileRedirectUrl = MobileRedirectScheme + "://auth-callback";

    /// <summary>Fixed loopback port for the desktop/editor OAuth callback.</summary>
    public const int DesktopLoopbackPort = 47823;

    /// <summary>Desktop/editor callback URL (must be in the Supabase redirect allow list).</summary>
    public static readonly string DesktopRedirectUrl = $"http://127.0.0.1:{DesktopLoopbackPort}/auth-callback/";

    [Tooltip("Where email-confirmation links send desktop users. Must be in the Supabase redirect allow list.")]
    public string desktopEmailRedirectUrl = "https://gatewayadventure.app/";

    private const string AuthPath = "/auth/v1";
    private const string TokenPath = AuthPath + "/token?grant_type=";
    private const string SignUpPath = AuthPath + "/signup";
    private const string ResendPath = AuthPath + "/resend";
    private const string LogoutPath = AuthPath + "/logout?scope=local";
    private const string UserPath = AuthPath + "/user";
    private const string AuthorizePath = AuthPath + "/authorize";
    private const string OtpPath = AuthPath + "/otp";
    private const string VerifyPath = AuthPath + "/verify";
    private const string EmailOtpVerifyType = "email";
    private const int MinEmailOtpLength = 6;
    private const int MaxEmailOtpLength = 10;
    private const string GrantPassword = "password";
    private const string GrantRefreshToken = "refresh_token";
    private const string GrantPkce = "pkce";
    private const string GoogleProvider = "google";
    private const string JsonContentType = "application/json";
    private const string SessionStorageKey = "gaapp.supabase.session";
    /// <summary>Prefix of the per-account session copies used for quick account switching (suffix: GAAPP Users.ID).</summary>
    private const string AccountSessionStorageKeyPrefix = "gaapp.supabase.session.account.";
    private const string PendingPkceStorageKey = "gaapp.supabase.pkce";
    private const string LegacyRefreshTokenPrefKey = "SupabaseAuthRefreshToken";
    private const string OAuthAccessDenied = "access_denied";
    private const long RefreshMarginSeconds = 60;
    private const long DefaultAccessTokenLifetimeSeconds = 3600;
    private const long PendingPkceLifetimeSeconds = 600;
    private const int MaxCallbackErrorLength = 160;
    private const string SignUpVerificationMessage =
        "Check your inbox for a verification link. If you already have an account, sign in instead.";

    private string supabaseUrl;
    private string publishableKey;
    private Supabase supabase;

    #endregion

    #region State & Events

    private SupabaseSession session;
    private Task<AuthResult> refreshTask;

    /// <summary>Raised whenever the session is created, refreshed into a different user, or cleared (null).</summary>
    public event Action<SupabaseSession> SessionChanged;

    /// <summary>Raised when the session can no longer be refreshed (revoked / invalid refresh token).</summary>
    public event Action<AuthResult> SessionExpired;

    /// <summary>
    /// Raised after an OAuth or email-confirmation redirect has been processed
    /// (success creates a session; failure carries the reason, e.g. cancellation).
    /// </summary>
    public event Action<AuthResult> RedirectSignInCompleted;

    /// <summary>True when a session (possibly with an expired access token) is loaded.</summary>
    public bool HasSession => session != null && !string.IsNullOrEmpty(session.RefreshToken);

    /// <summary>True when an access token is available for authenticated requests.</summary>
    public bool IsAuthenticated => HasSession && !string.IsNullOrEmpty(session.AccessToken);

    /// <summary>Supabase auth.uid() of the signed-in user, or null.</summary>
    public string AuthUserId => session?.AuthUserId;

    /// <summary>Email of the signed-in Supabase user, or null.</summary>
    public string Email => session?.Email;

    /// <summary>True when the signed-in user's email has been verified.</summary>
    public bool IsEmailConfirmed => session != null && session.IsEmailConfirmed;

    /// <summary>GAAPP Users.ID linked to the current session (set after a successful lookup), or null.</summary>
    public string LinkedGaappUserId => session?.GaappUserId;

    /// <summary>True when Google sign-in is waiting for the browser to return.</summary>
    public bool IsOAuthPending { get; private set; }

    #endregion

    #region Setup

    /// <summary>Supplies the project URL, publishable key and data layer. Called by <see cref="Supabase"/>.</summary>
    public void Configure(string projectUrl, string projectPublishableKey, Supabase dataLayer)
    {
        supabaseUrl = projectUrl?.TrimEnd('/');
        publishableKey = projectPublishableKey;
        supabase = dataLayer;
    }

    private bool IsConfigured => !string.IsNullOrWhiteSpace(supabaseUrl) && !string.IsNullOrWhiteSpace(publishableKey);

#if GA_AUTH_MOBILE
    private void OnEnable() => Application.deepLinkActivated += OnDeepLinkActivated;

    private void OnDisable() => Application.deepLinkActivated -= OnDeepLinkActivated;

    private void OnDeepLinkActivated(string url)
    {
        if (IsAuthCallbackUrl(url))
            _ = HandleRedirectUrlAsync(url);
    }
#endif

    #endregion

    #region Email Authentication

    /// <summary>
    /// Registers an email/password account. With email confirmation enabled (recommended) no session is
    /// created and <see cref="AuthResult.RequiresEmailVerification"/> is true.
    /// </summary>
    public async Task<AuthResult> Auth_SignUp(string email, string password)
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);
        if (!IsValidEmail(email) || string.IsNullOrEmpty(password))
            return AuthResult.Fail(AuthErrorKind.InvalidInput);

        string path = SignUpPath + "?redirect_to=" + Uri.EscapeDataString(GetEmailRedirectUrl());
        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, path,
            new JObject { ["email"] = email.Trim(), ["password"] = password });

        if (!response.Success)
            return FailFrom(response, "sign up");

        JObject body = ParseObject(response.Text);
        SupabaseSession newSession = SupabaseSession.FromTokenResponse(body, session);
        if (newSession == null)
        {
            Debug.Log("✅ Supabase Auth: sign up accepted, waiting for email verification.");
            return AuthResult.VerificationPending(SignUpVerificationMessage);
        }

        SetSession(newSession);
        Debug.Log("✅ Supabase Auth: signed up and signed in.");
        return newSession.IsEmailConfirmed ? AuthResult.Ok() : AuthResult.VerificationPending(SignUpVerificationMessage);
    }

    /// <summary>Signs in with email and password.</summary>
    public async Task<AuthResult> Auth_SignIn(string email, string password)
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);
        if (!IsValidEmail(email) || string.IsNullOrEmpty(password))
            return AuthResult.Fail(AuthErrorKind.InvalidInput);

        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, TokenPath + GrantPassword,
            new JObject { ["email"] = email.Trim(), ["password"] = password });
        return ApplyTokenResponse(response, "sign in");
    }

    /// <summary>Re-sends the sign-up verification email.</summary>
    public async Task<AuthResult> Auth_ResendVerification(string email)
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);
        if (!IsValidEmail(email)) return AuthResult.Fail(AuthErrorKind.InvalidInput);

        string path = ResendPath + "?redirect_to=" + Uri.EscapeDataString(GetEmailRedirectUrl());
        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, path,
            new JObject { ["type"] = "signup", ["email"] = email.Trim() });
        return response.Success ? AuthResult.Ok("Verification email sent.") : FailFrom(response, "resend verification");
    }

    /// <summary>
    /// Requests a one-time sign-in code by email (Supabase passwordless email OTP). Never creates an
    /// account (create_user = false): unknown addresses fail instead of producing a duplicate Auth user.
    /// </summary>
    public async Task<AuthResult> Auth_SendEmailOtp(string email)
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);
        if (!IsValidEmail(email)) return AuthResult.Fail(AuthErrorKind.InvalidInput, "Please enter a valid email address.");

        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, OtpPath,
            new JObject { ["email"] = email.Trim(), ["create_user"] = false });
        if (!response.Success)
            return FailFromEmailOtp(response, "send email code");

        Debug.Log("✅ Supabase Auth: email sign-in code requested.");
        return AuthResult.Ok("Code sent. Check your email.");
    }

    /// <summary>
    /// Verifies an email one-time code. On success the returned session is stored through the regular
    /// token-response path (<see cref="ApplyTokenResponse"/>), exactly like other sign-in methods.
    /// </summary>
    public async Task<AuthResult> Auth_VerifyEmailOtp(string email, string code)
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);
        if (!IsValidEmail(email)) return AuthResult.Fail(AuthErrorKind.InvalidInput, "Please enter a valid email address.");

        string token = code?.Trim() ?? string.Empty;
        if (token.Length < MinEmailOtpLength || token.Length > MaxEmailOtpLength || !IsAllDigits(token))
            return AuthResult.Fail(AuthErrorKind.InvalidOrExpiredCode, "Please enter the numeric code from your email.");

        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, VerifyPath,
            new JObject { ["type"] = EmailOtpVerifyType, ["email"] = email.Trim(), ["token"] = token });
        if (!response.Success)
            return FailFromEmailOtp(response, "verify email code");

        return ApplyTokenResponse(response, "email code sign-in");
    }

    /// <summary>
    /// Signs out: revokes this device's refresh token on Supabase (best effort) and always clears the
    /// local session. Does not delete the user's account or any GAAPP data.
    /// </summary>
    public async Task Auth_SignOut()
    {
        CancelPendingOAuth();
        string accessToken = session?.AccessToken;
        ClearSession();

        if (!IsConfigured || string.IsNullOrEmpty(accessToken))
            return;

        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, LogoutPath, null, accessToken);
        if (response.Success)
            Debug.Log("✅ Supabase Auth: signed out.");
        else
            Debug.LogWarning($"⚠️ Supabase Auth: server sign-out failed ({response.Code}); local session cleared anyway.");
    }

    #endregion

    #region Google Authentication (OAuth + PKCE)

#if GA_AUTH_WEBGL
    [DllImport("__Internal")] private static extern string GaAuth_ConsumeCallback();
    [DllImport("__Internal")] private static extern void GaAuth_NavigateSameTab(string url);
#endif

#if GA_AUTH_DESKTOP
    private const int DesktopOAuthTimeoutSeconds = 300;
    private const string DesktopCallbackHtml =
        "<html><body style=\"font-family:sans-serif;text-align:center;margin-top:20%\">" +
        "<h2>Gateway Adventure</h2><p>You can close this window and return to the app.</p></body></html>";
    private CancellationTokenSource desktopOAuthCancellation;
    private string desktopCodeVerifier;
#endif

#if GA_AUTH_MOBILE
    private const float MobileCancelGraceSeconds = 4f;
    private bool mobileBrowserOpened;
#endif

    /// <summary>
    /// Starts Google sign-in through Supabase OAuth (Authorization Code + PKCE).
    /// The returned result only says whether the browser step started; the final outcome is delivered
    /// through <see cref="RedirectSignInCompleted"/>. WebGL navigates away and finishes after reload.
    /// </summary>
    public Task<AuthResult> Auth_SignInWithGoogle()
    {
        if (!IsConfigured)
            return Task.FromResult(AuthResult.Fail(AuthErrorKind.NotConfigured));

        CancelPendingOAuth();
        string codeVerifier = PkceUtility.CreateCodeVerifier();
        string redirectUrl = GetOAuthRedirectUrl();
        string authorizeUrl = supabaseUrl + AuthorizePath +
            "?provider=" + GoogleProvider +
            "&redirect_to=" + Uri.EscapeDataString(redirectUrl) +
            "&code_challenge=" + Uri.EscapeDataString(PkceUtility.CreateCodeChallenge(codeVerifier)) +
            "&code_challenge_method=" + PkceUtility.ChallengeMethod;

#if GA_AUTH_WEBGL
        SavePendingPkce(codeVerifier);
        IsOAuthPending = true;
        GaAuth_NavigateSameTab(authorizeUrl);
        return Task.FromResult(AuthResult.Ok("Redirecting to Google…"));
#elif GA_AUTH_MOBILE
        SavePendingPkce(codeVerifier);
        IsOAuthPending = true;
        mobileBrowserOpened = false;
        Application.OpenURL(authorizeUrl);
        return Task.FromResult(AuthResult.Ok("Continue in your browser…"));
#else
        var listener = new HttpListener();
        listener.Prefixes.Add(DesktopRedirectUrl);
        try
        {
            listener.Start();
        }
        catch (Exception ex)
        {
            listener.Close();
            Debug.LogError($"❌ Supabase Auth: could not open the OAuth callback port {DesktopLoopbackPort}: {ex.Message}");
            return Task.FromResult(AuthResult.Fail(AuthErrorKind.OAuthCallbackFailed,
                "Google sign-in could not start (callback port in use). Close other GAAPP windows and try again."));
        }

        desktopCodeVerifier = codeVerifier;
        desktopOAuthCancellation = new CancellationTokenSource();
        IsOAuthPending = true;
        _ = AwaitDesktopCallbackAsync(listener, desktopOAuthCancellation.Token);
        Application.OpenURL(authorizeUrl);
        return Task.FromResult(AuthResult.Ok("Continue in your browser…"));
#endif
    }

    /// <summary>Exchanges an OAuth authorization code for a session using the pending PKCE verifier.</summary>
    public Task<AuthResult> Auth_ExchangeCode(string authCode) => ExchangeCodeAsync(authCode, TakePendingCodeVerifier());

    /// <summary>Cancels a pending Google sign-in (e.g. the user pressed a cancel button).</summary>
    public void CancelPendingOAuth()
    {
#if GA_AUTH_DESKTOP
        desktopOAuthCancellation?.Cancel();
        desktopOAuthCancellation = null;
        desktopCodeVerifier = null;
#endif
        IsOAuthPending = false;
    }

    /// <summary>
    /// Processes a callback present at app start: the WebGL page URL after the OAuth/email redirect,
    /// or the deep link that cold-started the mobile app. Returns null when there was no callback.
    /// </summary>
    public async Task<AuthResult> ConsumeStartupCallbackAsync()
    {
#if GA_AUTH_WEBGL
        string callbackJson = GaAuth_ConsumeCallback();
        if (string.IsNullOrEmpty(callbackJson))
            return null;

        var parameters = new Dictionary<string, string>();
        foreach (var property in ParseObject(callbackJson).Properties())
            parameters[property.Name] = property.Value.ToString();
        return await HandleCallbackParametersAsync(parameters, null);
#elif GA_AUTH_MOBILE
        string launchUrl = Application.absoluteURL;
        return IsAuthCallbackUrl(launchUrl) ? await HandleRedirectUrlAsync(launchUrl) : null;
#else
        await Task.CompletedTask;
        return null;
#endif
    }

    /// <summary>Processes an OAuth / email-confirmation callback URL (query and/or fragment parameters).</summary>
    public Task<AuthResult> HandleRedirectUrlAsync(string url) =>
        HandleCallbackParametersAsync(ParseUrlParameters(url), null);

#if GA_AUTH_DESKTOP
    private async Task AwaitDesktopCallbackAsync(HttpListener listener, CancellationToken cancellationToken)
    {
        Dictionary<string, string> parameters = null;
        try
        {
            Task<HttpListenerContext> contextTask = listener.GetContextAsync();
            Task finished = await Task.WhenAny(contextTask,
                Task.Delay(TimeSpan.FromSeconds(DesktopOAuthTimeoutSeconds), cancellationToken));

            if (finished == contextTask)
            {
                HttpListenerContext context = await contextTask;
                parameters = ParseUrlParameters(context.Request.Url.ToString());
                byte[] page = Encoding.UTF8.GetBytes(DesktopCallbackHtml);
                context.Response.ContentType = "text/html; charset=utf-8";
                context.Response.ContentLength64 = page.Length;
                await context.Response.OutputStream.WriteAsync(page, 0, page.Length);
                context.Response.OutputStream.Close();
            }
        }
        catch (Exception ex)
        {
            Debug.LogWarning("⚠️ Supabase Auth: OAuth callback listener stopped: " + ex.Message);
        }
        finally
        {
            listener.Close();
        }

        if (cancellationToken.IsCancellationRequested)
            return;

        string codeVerifier = desktopCodeVerifier;
        desktopCodeVerifier = null;

        if (parameters == null)
        {
            IsOAuthPending = false;
            RedirectSignInCompleted?.Invoke(AuthResult.Fail(AuthErrorKind.OAuthCancelled, "Google sign-in timed out or was cancelled."));
            return;
        }

        await HandleCallbackParametersAsync(parameters, codeVerifier);
    }
#endif

#if GA_AUTH_MOBILE
    private async void OnApplicationFocus(bool hasFocus)
    {
        if (!IsOAuthPending)
            return;

        if (!hasFocus)
        {
            mobileBrowserOpened = true;
            return;
        }

        if (!mobileBrowserOpened)
            return;

        // The callback deep link normally arrives right as focus returns; wait briefly before assuming cancel.
        await Awaitable.WaitForSecondsAsync(MobileCancelGraceSeconds);
        if (!IsOAuthPending)
            return;

        IsOAuthPending = false;
        SecureSessionStorage.Delete(PendingPkceStorageKey);
        RedirectSignInCompleted?.Invoke(AuthResult.Fail(AuthErrorKind.OAuthCancelled));
    }

    private static bool IsAuthCallbackUrl(string url) =>
        !string.IsNullOrEmpty(url) && url.StartsWith(MobileRedirectUrl, StringComparison.OrdinalIgnoreCase);
#endif

    /// <summary>Handles callback parameters: OAuth error, PKCE code, or implicit tokens from an email link.</summary>
    private async Task<AuthResult> HandleCallbackParametersAsync(Dictionary<string, string> parameters, string codeVerifierOverride)
    {
        IsOAuthPending = false;
        AuthResult result;

        if (parameters.TryGetValue("error", out string error))
        {
            parameters.TryGetValue("error_description", out string description);
            string safeDescription = Truncate(description, MaxCallbackErrorLength);
            Debug.LogWarning($"⚠️ Supabase Auth: OAuth callback returned an error: {error} {safeDescription}");
            ClearPendingPkce();
            result = error == OAuthAccessDenied
                ? AuthResult.Fail(AuthErrorKind.OAuthCancelled)
                : AuthResult.Fail(AuthErrorKind.OAuthCallbackFailed,
                    string.IsNullOrEmpty(safeDescription) ? null : "Sign-in failed: " + safeDescription);
        }
        else if (parameters.TryGetValue("code", out string authCode))
        {
            result = await ExchangeCodeAsync(authCode, codeVerifierOverride ?? TakePendingCodeVerifier());
        }
        else if (parameters.TryGetValue("access_token", out string accessToken) &&
                 parameters.TryGetValue("refresh_token", out string refreshToken))
        {
            parameters.TryGetValue("expires_at", out string expiresAtText);
            parameters.TryGetValue("expires_in", out string expiresInText);
            result = await AdoptImplicitSessionAsync(accessToken, refreshToken, expiresAtText, expiresInText);
        }
        else
        {
            result = AuthResult.Fail(AuthErrorKind.OAuthCallbackFailed);
        }

        RedirectSignInCompleted?.Invoke(result);
        return result;
    }

    private async Task<AuthResult> ExchangeCodeAsync(string authCode, string codeVerifier)
    {
        if (string.IsNullOrEmpty(authCode))
            return AuthResult.Fail(AuthErrorKind.OAuthCallbackFailed);
        if (string.IsNullOrEmpty(codeVerifier))
        {
            Debug.LogWarning("⚠️ Supabase Auth: OAuth code received but no pending PKCE verifier (expired or other device).");
            return AuthResult.Fail(AuthErrorKind.OAuthCallbackFailed, "This sign-in link has expired. Please try again.");
        }

        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, TokenPath + GrantPkce,
            new JObject { ["auth_code"] = authCode, ["code_verifier"] = codeVerifier });
        return ApplyTokenResponse(response, "code exchange");
    }

    /// <summary>
    /// Adopts tokens delivered in an email-confirmation redirect, after verifying them with /auth/v1/user
    /// so a forged link cannot inject an arbitrary session.
    /// </summary>
    private async Task<AuthResult> AdoptImplicitSessionAsync(string accessToken, string refreshToken, string expiresAtText, string expiresInText)
    {
        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbGET, UserPath, null, accessToken);
        if (!response.Success)
            return FailFrom(response, "verify redirect session");

        if (!long.TryParse(expiresAtText, out long expiresAt))
            expiresAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds() +
                (long.TryParse(expiresInText, out long expiresIn) ? expiresIn : DefaultAccessTokenLifetimeSeconds);

        var newSession = new SupabaseSession { AccessToken = accessToken, RefreshToken = refreshToken, ExpiresAt = expiresAt };
        newSession.ApplyUser(ParseObject(response.Text));
        if (string.IsNullOrEmpty(newSession.AuthUserId))
            return AuthResult.Fail(AuthErrorKind.OAuthCallbackFailed);

        SetSession(newSession);
        Debug.Log("✅ Supabase Auth: session adopted from email confirmation link.");
        return AuthResult.Ok("Email verified.");
    }

    #endregion

    #region Session Management

    /// <summary>
    /// Restores the persisted session at startup and refreshes it when expiring.
    /// A network failure keeps the session (offline); an invalid refresh token clears it.
    /// </summary>
    public async Task<AuthResult> Auth_RestoreSession()
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);

        if (session == null)
            session = LoadPersistedSession();

        if (session == null)
            return AuthResult.Fail(AuthErrorKind.NotAuthenticated);

        if (!string.IsNullOrEmpty(session.AccessToken) && !session.IsExpiring(RefreshMarginSeconds))
        {
            Debug.Log("✅ Supabase Auth: session restored.");
            return AuthResult.Ok();
        }

        return await Auth_RefreshSession();
    }

    /// <summary>Refreshes the access token. Concurrent callers share one request (refresh tokens rotate).</summary>
    public Task<AuthResult> Auth_RefreshSession()
    {
        if (!HasSession)
            return Task.FromResult(AuthResult.Fail(AuthErrorKind.NotAuthenticated));

        if (refreshTask == null || refreshTask.IsCompleted)
            refreshTask = RefreshSessionInternalAsync();
        return refreshTask;
    }

    /// <summary>
    /// Returns an access token that is valid for at least the refresh margin (refreshing if needed),
    /// or null when there is no session. Never returns the publishable key.
    /// </summary>
    public async Task<string> GetValidAccessTokenAsync()
    {
        if (!HasSession)
            return null;

        if (string.IsNullOrEmpty(session.AccessToken) || session.IsExpiring(RefreshMarginSeconds))
            await Auth_RefreshSession();

        return HasSession && !string.IsNullOrEmpty(session.AccessToken) ? session.AccessToken : null;
    }

    /// <summary>
    /// Looks up the numeric GAAPP Users.ID linked to the signed-in Supabase user (Users.SupabaseUserAuth = auth.uid())
    /// and caches it on the session.
    /// </summary>
    public async Task<GaappUserIdResult> Auth_GetGAAPPUserID()
    {
        if (!HasSession || string.IsNullOrEmpty(AuthUserId))
            return GaappUserIdResult.Failed(AuthResult.Fail(AuthErrorKind.NotAuthenticated));
        if (supabase == null)
            return GaappUserIdResult.Failed(AuthResult.Fail(AuthErrorKind.NotConfigured));

        GaappUserIdResult lookup = await supabase.User_Pull_Id_By_Auth(AuthUserId);
        if (lookup.Result.Success)
            SetLinkedGaappUserId(lookup.UserId);
        return lookup;
    }

    /// <summary>Caches the GAAPP Users.ID for this session (persisted with the session in secure storage).</summary>
    public void SetLinkedGaappUserId(string gaappUserId)
    {
        if (session == null)
            return;
        session.GaappUserId = gaappUserId;
        PersistSession();
    }

    private async Task<AuthResult> RefreshSessionInternalAsync()
    {
        var response = await SendAuthRequest(UnityWebRequest.kHttpVerbPOST, TokenPath + GrantRefreshToken,
            new JObject { ["refresh_token"] = session.RefreshToken });

        if (response.IsNetworkError)
        {
            Debug.LogWarning("⚠️ Supabase Auth: session refresh failed (network). Keeping session for retry.");
            return AuthResult.Fail(AuthErrorKind.NetworkError);
        }

        if (!response.Success)
        {
            Debug.LogWarning($"⚠️ Supabase Auth: session refresh rejected: {response.Code} {AuthErrorParser.SafeDescription(response.Text)}");
            ClearSession();
            var expired = AuthResult.Fail(AuthErrorKind.SessionExpired);
            SessionExpired?.Invoke(expired);
            return expired;
        }

        AuthResult result = ApplyTokenResponse(response, "refresh");
        return result.Success ? result : AuthResult.Fail(AuthErrorKind.RefreshFailed);
    }

    private AuthResult ApplyTokenResponse(AuthHttpResponse response, string operation)
    {
        if (!response.Success)
            return FailFrom(response, operation);

        SupabaseSession newSession = SupabaseSession.FromTokenResponse(ParseObject(response.Text), session);
        if (newSession == null)
        {
            Debug.LogError($"❌ Supabase Auth: {operation} returned no session.");
            return AuthResult.Fail(AuthErrorKind.Unknown);
        }

        SetSession(newSession);
        if (operation != "refresh")
            Debug.Log($"✅ Supabase Auth: {operation} succeeded.");
        return AuthResult.Ok();
    }

    private void SetSession(SupabaseSession newSession)
    {
        bool userChanged = session == null || session.AuthUserId != newSession.AuthUserId;
        session = newSession;
        PersistSession();
        if (userChanged)
            SessionChanged?.Invoke(session);
    }

    /// <summary>
    /// Clears the active session. When <paramref name="forgetAccount"/> is true, the account's stored
    /// copy (used for quick switching) is deleted too, so that account needs a fresh sign-in.
    /// </summary>
    private void ClearSession(bool forgetAccount = true)
    {
        bool hadSession = session != null;
        if (forgetAccount && !string.IsNullOrEmpty(session?.GaappUserId))
            SecureSessionStorage.Delete(AccountSessionStorageKey(session.GaappUserId));

        session = null;
        SecureSessionStorage.Delete(SessionStorageKey);
        ClearPendingPkce();
        if (hadSession)
            SessionChanged?.Invoke(null);
    }

    private void PersistSession()
    {
        if (session == null)
            return;

        string serializedSession = JsonConvert.SerializeObject(session);
        if (!SecureSessionStorage.Save(SessionStorageKey, serializedSession))
            Debug.LogWarning($"⚠️ Supabase Auth: could not persist session ({SecureSessionStorage.BackendName}); it will last until the app closes.");

        // Keep a per-account copy so the user can switch back to this account without signing in again.
        if (!string.IsNullOrEmpty(session.GaappUserId))
            SecureSessionStorage.Save(AccountSessionStorageKey(session.GaappUserId), serializedSession);
    }

    /// <summary>Secure-storage key of the stored session copy for a GAAPP account.</summary>
    private static string AccountSessionStorageKey(string gaappUserId) => AccountSessionStorageKeyPrefix + gaappUserId;

    #endregion

    #region Account Switching

    /// <summary>True when this device holds a stored session for the given GAAPP account.</summary>
    public bool HasStoredAccountSession(string gaappUserId)
    {
        if (string.IsNullOrWhiteSpace(gaappUserId))
            return false;
        if (session != null && session.GaappUserId == gaappUserId && HasSession)
            return true;
        return LoadAccountSession(gaappUserId) != null;
    }

    /// <summary>
    /// Puts the active session aside for account switching: it stays stored for its account and is NOT
    /// revoked on the server, so switching back does not require signing in again.
    /// </summary>
    public void Auth_ParkSession()
    {
        CancelPendingOAuth();
        if (session == null)
            return;

        PersistSession();
        ClearSession(forgetAccount: false);
        Debug.Log("🔁 Supabase Auth: session stored for account switching.");
    }

    /// <summary>
    /// Makes the stored session of the given GAAPP account the active one, refreshing it when expiring.
    /// Fails with <see cref="AuthErrorKind.NotAuthenticated"/> when no session is stored, and with
    /// <see cref="AuthErrorKind.SessionExpired"/> when the stored session was revoked (it is then forgotten).
    /// A network failure keeps the session (offline use).
    /// </summary>
    public async Task<AuthResult> Auth_SwitchToStoredAccount(string gaappUserId)
    {
        if (!IsConfigured) return AuthResult.Fail(AuthErrorKind.NotConfigured);

        if (session != null && session.GaappUserId == gaappUserId && HasSession)
            return await Auth_RestoreSession();

        SupabaseSession storedSession = LoadAccountSession(gaappUserId);
        if (storedSession == null)
            return AuthResult.Fail(AuthErrorKind.NotAuthenticated);

        if (session != null)
            Auth_ParkSession();

        SetSession(storedSession);
        Debug.Log($"🔁 Supabase Auth: switched to stored session of account {gaappUserId}.");
        return await Auth_RestoreSession();
    }

    /// <summary>Loads the stored session copy of a GAAPP account, or null when missing or unreadable.</summary>
    private SupabaseSession LoadAccountSession(string gaappUserId)
    {
        string storageKey = AccountSessionStorageKey(gaappUserId);
        string stored = SecureSessionStorage.Load(storageKey);
        if (string.IsNullOrEmpty(stored))
            return null;

        try
        {
            var restored = JsonConvert.DeserializeObject<SupabaseSession>(stored);
            if (restored != null && !string.IsNullOrEmpty(restored.RefreshToken) && restored.GaappUserId == gaappUserId)
                return restored;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("⚠️ Supabase Auth: stored account session unreadable, discarding: " + ex.Message);
        }

        SecureSessionStorage.Delete(storageKey);
        return null;
    }

    /// <summary>Loads the session from secure storage, migrating the legacy PlayerPrefs refresh token once.</summary>
    private SupabaseSession LoadPersistedSession()
    {
        string legacyRefreshToken = PlayerPrefs.GetString(LegacyRefreshTokenPrefKey, string.Empty);
        if (!string.IsNullOrEmpty(legacyRefreshToken))
        {
            // Old builds kept the refresh token in PlayerPrefs; move it out and never write it there again.
            PlayerPrefs.DeleteKey(LegacyRefreshTokenPrefKey);
            PlayerPrefs.Save();
        }

        string stored = SecureSessionStorage.Load(SessionStorageKey);
        if (!string.IsNullOrEmpty(stored))
        {
            try
            {
                var restored = JsonConvert.DeserializeObject<SupabaseSession>(stored);
                if (restored != null && !string.IsNullOrEmpty(restored.RefreshToken))
                    return restored;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("⚠️ Supabase Auth: stored session unreadable, discarding: " + ex.Message);
                SecureSessionStorage.Delete(SessionStorageKey);
            }
        }

        return string.IsNullOrEmpty(legacyRefreshToken) ? null : new SupabaseSession { RefreshToken = legacyRefreshToken };
    }

    #endregion

    #region PKCE Storage

    private void SavePendingPkce(string codeVerifier)
    {
        var pending = new JObject
        {
            ["verifier"] = codeVerifier,
            ["created_at"] = DateTimeOffset.UtcNow.ToUnixTimeSeconds()
        };
        SecureSessionStorage.Save(PendingPkceStorageKey, pending.ToString(Formatting.None));
    }

    /// <summary>Returns and removes the pending PKCE verifier (memory on desktop, secure storage elsewhere).</summary>
    private string TakePendingCodeVerifier()
    {
#if GA_AUTH_DESKTOP
        if (!string.IsNullOrEmpty(desktopCodeVerifier))
        {
            string verifier = desktopCodeVerifier;
            desktopCodeVerifier = null;
            return verifier;
        }
#endif
        string stored = SecureSessionStorage.Load(PendingPkceStorageKey);
        SecureSessionStorage.Delete(PendingPkceStorageKey);
        if (string.IsNullOrEmpty(stored))
            return null;

        JObject pending = ParseObject(stored);
        long createdAt = pending.Value<long?>("created_at") ?? 0;
        if (DateTimeOffset.UtcNow.ToUnixTimeSeconds() - createdAt > PendingPkceLifetimeSeconds)
            return null;
        return pending.Value<string>("verifier");
    }

    private void ClearPendingPkce()
    {
#if GA_AUTH_DESKTOP
        desktopCodeVerifier = null;
#endif
        SecureSessionStorage.Delete(PendingPkceStorageKey);
    }

    #endregion

    #region Redirect URLs

    /// <summary>Callback URL for Google OAuth on the current platform.</summary>
    public static string GetOAuthRedirectUrl()
    {
#if GA_AUTH_WEBGL
        return GetWebGLAppBaseUrl();
#elif GA_AUTH_MOBILE
        return MobileRedirectUrl;
#else
        return DesktopRedirectUrl;
#endif
    }

    /// <summary>Where email-confirmation links should return on the current platform.</summary>
    public string GetEmailRedirectUrl()
    {
#if GA_AUTH_WEBGL
        return GetWebGLAppBaseUrl();
#elif GA_AUTH_MOBILE
        return MobileRedirectUrl;
#else
        return desktopEmailRedirectUrl;
#endif
    }

#if GA_AUTH_WEBGL
    private static string GetWebGLAppBaseUrl()
    {
        string url = Application.absoluteURL ?? string.Empty;
        int cutIndex = url.IndexOfAny(new[] { '?', '#' });
        return cutIndex >= 0 ? url.Substring(0, cutIndex) : url;
    }
#endif

    #endregion

    #region HTTP & Helpers

    private class AuthHttpResponse
    {
        public bool Success;
        public bool IsNetworkError;
        public long Code;
        public string Text;
    }

    /// <summary>
    /// Sends a request to Supabase Auth. The publishable key goes in "apikey" only; "Authorization" carries a
    /// user access token when one is given and is omitted otherwise. Bodies are never logged.
    /// </summary>
    private async Task<AuthHttpResponse> SendAuthRequest(string method, string path, JObject body, string bearerAccessToken = null)
    {
        using (var request = new UnityWebRequest(supabaseUrl + path, method))
        {
            request.downloadHandler = new DownloadHandlerBuffer();
            if (body != null)
            {
                request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body.ToString(Formatting.None)));
                request.SetRequestHeader("Content-Type", JsonContentType);
            }
            request.SetRequestHeader("apikey", publishableKey);
            if (!string.IsNullOrEmpty(bearerAccessToken))
                request.SetRequestHeader("Authorization", "Bearer " + bearerAccessToken);

            await request.SendWebRequest();

            return new AuthHttpResponse
            {
                Success = request.result == UnityWebRequest.Result.Success,
                IsNetworkError = request.result == UnityWebRequest.Result.ConnectionError,
                Code = request.responseCode,
                Text = request.downloadHandler?.text
            };
        }
    }

    private static AuthResult FailFrom(AuthHttpResponse response, string operation)
    {
        AuthErrorKind kind = AuthErrorParser.Classify(response.Code, response.Text, response.IsNetworkError);
        Debug.LogWarning($"⚠️ Supabase Auth: {operation} failed: {response.Code} {kind} {AuthErrorParser.SafeDescription(response.Text)}");
        return AuthResult.Fail(kind);
    }

    /// <summary>Email-OTP failure: OTP-aware classification, raw error code kept for diagnostics, server wait time honored.</summary>
    private static AuthResult FailFromEmailOtp(AuthHttpResponse response, string operation)
    {
        AuthErrorKind kind = AuthErrorParser.ClassifyEmailOtp(response.Code, response.Text, response.IsNetworkError);
        string errorCode = AuthErrorParser.ErrorCodeOf(response.Text);
        int retryAfterSeconds = AuthErrorParser.RetryAfterSecondsOf(response.Text);
        Debug.LogWarning($"⚠️ Supabase Auth: {operation} failed: {response.Code} {kind} {AuthErrorParser.SafeDescription(response.Text)}");
        return AuthResult.Fail(kind, null, errorCode, retryAfterSeconds);
    }

    private static bool IsAllDigits(string text)
    {
        foreach (char character in text)
        {
            if (!char.IsDigit(character))
                return false;
        }
        return true;
    }

    private static JObject ParseObject(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new JObject();
        try { return JObject.Parse(json); }
        catch (Exception) { return new JObject(); }
    }

    /// <summary>Parses query and fragment parameters of a URL into one dictionary (fragment wins on duplicates).</summary>
    private static Dictionary<string, string> ParseUrlParameters(string url)
    {
        var parameters = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(url))
            return parameters;

        int queryIndex = url.IndexOf('?');
        int fragmentIndex = url.IndexOf('#');
        if (queryIndex >= 0)
        {
            int queryEnd = fragmentIndex > queryIndex ? fragmentIndex : url.Length;
            AddParameters(parameters, url.Substring(queryIndex + 1, queryEnd - queryIndex - 1));
        }
        if (fragmentIndex >= 0)
            AddParameters(parameters, url.Substring(fragmentIndex + 1));
        return parameters;
    }

    private static void AddParameters(Dictionary<string, string> parameters, string encoded)
    {
        foreach (string pair in encoded.Split('&'))
        {
            if (string.IsNullOrEmpty(pair))
                continue;
            int separatorIndex = pair.IndexOf('=');
            string key = separatorIndex >= 0 ? pair.Substring(0, separatorIndex) : pair;
            string value = separatorIndex >= 0 ? pair.Substring(separatorIndex + 1) : string.Empty;
            parameters[Uri.UnescapeDataString(key.Replace('+', ' '))] = Uri.UnescapeDataString(value.Replace('+', ' '));
        }
    }

    private static bool IsValidEmail(string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return false;
        string trimmed = email.Trim();
        int atIndex = trimmed.IndexOf('@');
        return atIndex > 0 && atIndex < trimmed.Length - 3 && trimmed.IndexOf('.', atIndex) > atIndex + 1 && !trimmed.Contains(" ");
    }

    private static string Truncate(string text, int maxLength) =>
        string.IsNullOrEmpty(text) || text.Length <= maxLength ? text : text.Substring(0, maxLength);

    #endregion
}

/// <summary>Result of looking up the GAAPP Users.ID linked to the signed-in Supabase user.</summary>
public class GaappUserIdResult
{
    /// <summary>The linked numeric GAAPP user ID, or null when none is linked or the lookup failed.</summary>
    public string UserId { get; private set; }

    /// <summary>Lookup outcome. <see cref="AuthErrorKind.ProfileMissing"/> means the lookup worked but no profile is linked.</summary>
    public AuthResult Result { get; private set; }

    /// <summary>A profile is linked.</summary>
    public static GaappUserIdResult Found(string userId) =>
        new GaappUserIdResult { UserId = userId, Result = AuthResult.Ok() };

    /// <summary>The lookup succeeded but no profile is linked.</summary>
    public static GaappUserIdResult NotLinked() =>
        new GaappUserIdResult { UserId = null, Result = AuthResult.Fail(AuthErrorKind.ProfileMissing) };

    /// <summary>The lookup failed (network, permissions, ...).</summary>
    public static GaappUserIdResult Failed(AuthResult failure) =>
        new GaappUserIdResult { UserId = null, Result = failure };
}
