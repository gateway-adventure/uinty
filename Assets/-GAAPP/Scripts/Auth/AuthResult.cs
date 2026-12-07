using System;
using System.Text.RegularExpressions;
using Newtonsoft.Json.Linq;

/// <summary>Categories of authentication failures that the UI can react to.</summary>
public enum AuthErrorKind
{
    None,
    InvalidCredentials,
    EmailNotConfirmed,
    UserAlreadyExists,
    WeakPassword,
    InvalidInput,
    SessionExpired,
    RefreshFailed,
    OAuthCancelled,
    OAuthCallbackFailed,
    ProfileMissing,
    AccountLinkConflict,
    ServerSupportMissing,
    PermissionDenied,
    RateLimited,
    NetworkError,
    NotConfigured,
    NotAuthenticated,
    Unknown,
    InvalidOrExpiredCode,
    EmailCodeUnavailable,
    EmailDeliveryFailed,
    AccountNotLinked
}

/// <summary>Outcome of an authentication operation. Never contains tokens or passwords.</summary>
public class AuthResult
{
    /// <summary>True when the operation succeeded.</summary>
    public bool Success { get; private set; }

    /// <summary>Failure category (None on success).</summary>
    public AuthErrorKind Error { get; private set; }

    /// <summary>User-facing message that is safe to display and log.</summary>
    public string Message { get; private set; }

    /// <summary>True when sign-up finished but the user must confirm their email first.</summary>
    public bool RequiresEmailVerification { get; private set; }

    /// <summary>Original Supabase error code (e.g. "otp_disabled") for internal diagnostics only, or null.</summary>
    public string ErrorCode { get; private set; }

    /// <summary>Seconds the server asked the client to wait before retrying (0 when unknown).</summary>
    public int RetryAfterSeconds { get; private set; }

    /// <summary>Creates a successful result.</summary>
    public static AuthResult Ok(string message = null) =>
        new AuthResult { Success = true, Error = AuthErrorKind.None, Message = message };

    /// <summary>Creates a successful sign-up result that still needs email verification.</summary>
    public static AuthResult VerificationPending(string message) =>
        new AuthResult { Success = true, Error = AuthErrorKind.None, Message = message, RequiresEmailVerification = true };

    /// <summary>Creates a failed result.</summary>
    public static AuthResult Fail(AuthErrorKind error, string message = null, string errorCode = null, int retryAfterSeconds = 0) =>
        new AuthResult
        {
            Success = false,
            Error = error,
            Message = message ?? AuthErrorMessages.For(error),
            ErrorCode = errorCode,
            RetryAfterSeconds = retryAfterSeconds
        };
}

/// <summary>User-facing messages for each error category.</summary>
public static class AuthErrorMessages
{
    /// <summary>Returns the default message for an error category.</summary>
    public static string For(AuthErrorKind error)
    {
        switch (error)
        {
            case AuthErrorKind.InvalidCredentials: return "Incorrect email or password.";
            case AuthErrorKind.EmailNotConfirmed: return "Please verify your email address, then sign in again.";
            case AuthErrorKind.UserAlreadyExists: return "An account with this email already exists. Try signing in instead.";
            case AuthErrorKind.WeakPassword: return "That password is too weak. Please choose a stronger one.";
            case AuthErrorKind.InvalidInput: return "Please enter a valid email and password.";
            case AuthErrorKind.SessionExpired: return "Your session has expired. Please sign in again.";
            case AuthErrorKind.RefreshFailed: return "Could not refresh your session. Please sign in again.";
            case AuthErrorKind.OAuthCancelled: return "Google sign-in was cancelled.";
            case AuthErrorKind.OAuthCallbackFailed: return "Google sign-in could not be completed. Please try again.";
            case AuthErrorKind.ProfileMissing: return "No GAAPP profile is linked to this account yet.";
            case AuthErrorKind.AccountLinkConflict: return "This GAAPP account is already linked to a different sign-in.";
            case AuthErrorKind.ServerSupportMissing: return "This action needs a server update. Please contact support.";
            case AuthErrorKind.PermissionDenied: return "You don't have permission to do that.";
            case AuthErrorKind.RateLimited: return "Too many attempts. Please wait a moment and try again.";
            case AuthErrorKind.NetworkError: return "Network error. Check your connection and try again.";
            case AuthErrorKind.NotConfigured: return "Sign-in is not configured.";
            case AuthErrorKind.NotAuthenticated: return "Please sign in first.";
            case AuthErrorKind.InvalidOrExpiredCode: return "That code is invalid or has expired. Check the latest email or request a new code.";
            case AuthErrorKind.EmailCodeUnavailable:
                return "Email code sign-in isn't available for this address. Use the email on your GAAPP account, or sign in with Google.";
            case AuthErrorKind.EmailDeliveryFailed: return "We couldn't send the email. Please try again later or sign in with Google.";
            case AuthErrorKind.AccountNotLinked:
                return "No GAAPP account is linked to this sign-in yet. Sign in with Google first, or contact support.";
            default: return "Something went wrong. Please try again.";
        }
    }
}

/// <summary>Maps Supabase Auth (GoTrue) and PostgREST error responses to <see cref="AuthErrorKind"/>.</summary>
public static class AuthErrorParser
{
    private const long HttpUnauthorized = 401;
    private const long HttpForbidden = 403;
    private const long HttpNotFound = 404;
    private const long HttpConflict = 409;
    private const long HttpUnprocessable = 422;
    private const long HttpTooManyRequests = 429;
    private const string PostgresInsufficientPrivilege = "42501";
    private const string PostgresUniqueViolation = "23505";
    private const string PostgrestFunctionNotFound = "PGRST202";
    private const string PostgrestJwtExpired = "PGRST301";
    private const string OtpExpiredCode = "otp_expired";
    private const string OtpDisabledCode = "otp_disabled";
    private const string SignupDisabledCode = "signup_disabled";
    private const string EmailProviderDisabledCode = "email_provider_disabled";
    private const string EmailAddressNotAuthorizedCode = "email_address_not_authorized";
    private const string EmailSendFailureText = "error sending";
    private static readonly Regex RetryAfterPattern = new Regex(@"after\s+(\d+)\s+second", RegexOptions.IgnoreCase);

    /// <summary>Classifies an HTTP failure. <paramref name="isNetworkError"/> is true when no response was received.</summary>
    public static AuthErrorKind Classify(long statusCode, string responseText, bool isNetworkError)
    {
        if (isNetworkError || statusCode == 0)
            return AuthErrorKind.NetworkError;

        string errorCode = ReadErrorCode(responseText);
        string lowerText = (responseText ?? string.Empty).ToLowerInvariant();

        switch (errorCode)
        {
            case "invalid_credentials":
            case "invalid_grant" when lowerText.Contains("invalid login credentials"):
                return AuthErrorKind.InvalidCredentials;
            case "email_not_confirmed":
                return AuthErrorKind.EmailNotConfirmed;
            case "user_already_exists":
            case "email_exists":
                return AuthErrorKind.UserAlreadyExists;
            case "weak_password":
                return AuthErrorKind.WeakPassword;
            case "validation_failed":
            case "email_address_invalid":
                return AuthErrorKind.InvalidInput;
            case "refresh_token_not_found":
            case "refresh_token_already_used":
            case "session_not_found":
            case "session_expired":
                return AuthErrorKind.SessionExpired;
            case "flow_state_not_found":
            case "flow_state_expired":
            case "bad_code_verifier":
            case "bad_oauth_callback":
            case "bad_oauth_state":
                return AuthErrorKind.OAuthCallbackFailed;
            case "over_request_rate_limit":
            case "over_email_send_rate_limit":
                return AuthErrorKind.RateLimited;
            case PostgresInsufficientPrivilege:
                return AuthErrorKind.PermissionDenied;
            case PostgresUniqueViolation:
                return AuthErrorKind.AccountLinkConflict;
            case PostgrestFunctionNotFound:
                return AuthErrorKind.ServerSupportMissing;
            case PostgrestJwtExpired:
                return AuthErrorKind.SessionExpired;
        }

        if (lowerText.Contains("email not confirmed")) return AuthErrorKind.EmailNotConfirmed;
        if (lowerText.Contains("invalid login credentials")) return AuthErrorKind.InvalidCredentials;
        if (lowerText.Contains("row-level security")) return AuthErrorKind.PermissionDenied;

        switch (statusCode)
        {
            case HttpUnauthorized: return AuthErrorKind.SessionExpired;
            case HttpForbidden: return AuthErrorKind.PermissionDenied;
            case HttpNotFound: return AuthErrorKind.ServerSupportMissing;
            case HttpConflict: return AuthErrorKind.AccountLinkConflict;
            case HttpUnprocessable: return AuthErrorKind.InvalidInput;
            case HttpTooManyRequests: return AuthErrorKind.RateLimited;
            default: return AuthErrorKind.Unknown;
        }
    }

    /// <summary>
    /// Classifies a failed email-OTP request (/otp or /verify). OTP-specific codes are handled here so the
    /// shared <see cref="Classify"/> mapping used by Google and password sign-in stays unchanged.
    /// otp_disabled / signup_disabled are mapped to a neutral category: they can mean "no account for this
    /// email" (create_user = false) or "email OTP disabled on the server", so they never claim the account is missing.
    /// </summary>
    public static AuthErrorKind ClassifyEmailOtp(long statusCode, string responseText, bool isNetworkError)
    {
        if (isNetworkError || statusCode == 0)
            return AuthErrorKind.NetworkError;

        switch (ReadErrorCode(responseText))
        {
            case OtpExpiredCode:
                return AuthErrorKind.InvalidOrExpiredCode;
            case OtpDisabledCode:
            case SignupDisabledCode:
            case EmailProviderDisabledCode:
                return AuthErrorKind.EmailCodeUnavailable;
            case EmailAddressNotAuthorizedCode:
                return AuthErrorKind.EmailDeliveryFailed;
        }

        string lowerText = (responseText ?? string.Empty).ToLowerInvariant();
        if (lowerText.Contains(EmailSendFailureText))
            return AuthErrorKind.EmailDeliveryFailed;

        return Classify(statusCode, responseText, isNetworkError);
    }

    /// <summary>Returns the raw Supabase error code from an error body for diagnostics, or null.</summary>
    public static string ErrorCodeOf(string responseText) => ReadErrorCode(responseText);

    /// <summary>
    /// Reads the wait time from a GoTrue rate-limit message ("...only request this after 42 seconds."),
    /// or 0 when the body does not contain one.
    /// </summary>
    public static int RetryAfterSecondsOf(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return 0;

        Match match = RetryAfterPattern.Match(responseText);
        return match.Success && int.TryParse(match.Groups[1].Value, out int seconds) ? seconds : 0;
    }

    /// <summary>
    /// Returns a short, secret-free description of an error body (error code + message only),
    /// suitable for logs. Never returns the raw body.
    /// </summary>
    public static string SafeDescription(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return string.Empty;

        try
        {
            var json = JObject.Parse(responseText);
            string code = ReadErrorCode(responseText);
            string message = json.Value<string>("msg")
                ?? json.Value<string>("message")
                ?? json.Value<string>("error_description")
                ?? json.Value<string>("error");
            return $"{code} {message}".Trim();
        }
        catch (Exception)
        {
            return "(unparsable error body)";
        }
    }

    /// <summary>Reads "error_code" (GoTrue), "code" (PostgREST, string) or "error" (OAuth) from an error body.</summary>
    private static string ReadErrorCode(string responseText)
    {
        if (string.IsNullOrWhiteSpace(responseText))
            return null;

        try
        {
            var json = JObject.Parse(responseText);
            string errorCode = json.Value<string>("error_code");
            if (!string.IsNullOrEmpty(errorCode))
                return errorCode;

            JToken codeToken = json["code"];
            if (codeToken != null && codeToken.Type == JTokenType.String)
                return codeToken.ToString();

            return json.Value<string>("error");
        }
        catch (Exception)
        {
            return null;
        }
    }
}
