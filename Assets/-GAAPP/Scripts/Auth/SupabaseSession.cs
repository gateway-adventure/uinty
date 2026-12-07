using System;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>
/// A Supabase Auth session. Persisted ONLY through <see cref="SecureSessionStorage"/> —
/// never in Users.json, the Users table, PlayerPrefs, or a serialized scene field.
/// </summary>
[Serializable]
public class SupabaseSession
{
    private const long DefaultAccessTokenLifetimeSeconds = 3600;

    [JsonProperty("access_token")] public string AccessToken { get; set; }
    [JsonProperty("refresh_token")] public string RefreshToken { get; set; }
    [JsonProperty("expires_at")] public long ExpiresAt { get; set; }
    [JsonProperty("user_id")] public string AuthUserId { get; set; }
    [JsonProperty("email")] public string Email { get; set; }
    [JsonProperty("email_confirmed")] public bool IsEmailConfirmed { get; set; }

    /// <summary>
    /// Numeric GAAPP Users.ID resolved for this session (cached so the profile can be shown offline).
    /// Only trusted together with a valid refresh token from secure storage.
    /// </summary>
    [JsonProperty("gaapp_user_id")] public string GaappUserId { get; set; }

    /// <summary>True when the access token expires within <paramref name="marginSeconds"/>.</summary>
    public bool IsExpiring(long marginSeconds) =>
        DateTimeOffset.UtcNow.ToUnixTimeSeconds() >= ExpiresAt - marginSeconds;

    /// <summary>True when the session has the tokens required to authenticate or refresh.</summary>
    [JsonIgnore]
    public bool HasTokens => !string.IsNullOrEmpty(AccessToken) && !string.IsNullOrEmpty(RefreshToken);

    /// <summary>
    /// Builds a session from a GoTrue /token response, or returns null when the response is not a session.
    /// The cached GAAPP user ID is kept only when the auth user did not change.
    /// </summary>
    public static SupabaseSession FromTokenResponse(JObject response, SupabaseSession previous = null)
    {
        string accessToken = response?.Value<string>("access_token");
        string refreshToken = response?.Value<string>("refresh_token");
        if (string.IsNullOrEmpty(accessToken) || string.IsNullOrEmpty(refreshToken))
            return null;

        long expiresIn = response.Value<long?>("expires_in") ?? DefaultAccessTokenLifetimeSeconds;
        var session = new SupabaseSession
        {
            AccessToken = accessToken,
            RefreshToken = refreshToken,
            ExpiresAt = response.Value<long?>("expires_at") ?? DateTimeOffset.UtcNow.ToUnixTimeSeconds() + expiresIn
        };
        session.ApplyUser(response["user"] as JObject);

        if (previous != null && previous.AuthUserId == session.AuthUserId)
            session.GaappUserId = previous.GaappUserId;

        return session;
    }

    /// <summary>Copies the auth user ID, email and confirmation status from a GoTrue user object.</summary>
    public void ApplyUser(JObject user)
    {
        if (user == null)
            return;

        AuthUserId = user.Value<string>("id");
        Email = user.Value<string>("email");
        IsEmailConfirmed = IsUserEmailConfirmed(user);
    }

    /// <summary>True when a GoTrue user object has a confirmed email (email_confirmed_at or legacy confirmed_at).</summary>
    public static bool IsUserEmailConfirmed(JObject user) =>
        user != null &&
        (!string.IsNullOrEmpty(user.Value<string>("email_confirmed_at")) ||
         !string.IsNullOrEmpty(user.Value<string>("confirmed_at")));
}
