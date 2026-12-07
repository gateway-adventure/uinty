using System;
using System.Security.Cryptography;
using System.Text;

/// <summary>Generates PKCE (RFC 7636) code verifiers and S256 code challenges.</summary>
public static class PkceUtility
{
    private const int VerifierEntropyBytes = 32;

    /// <summary>The challenge method Supabase expects for S256.</summary>
    public const string ChallengeMethod = "s256";

    /// <summary>Creates a cryptographically random, URL-safe code verifier (43 characters).</summary>
    public static string CreateCodeVerifier()
    {
        var randomBytes = new byte[VerifierEntropyBytes];
        using (var generator = RandomNumberGenerator.Create())
            generator.GetBytes(randomBytes);
        return Base64UrlEncode(randomBytes);
    }

    /// <summary>Returns BASE64URL(SHA256(verifier)).</summary>
    public static string CreateCodeChallenge(string codeVerifier)
    {
        using (var sha = SHA256.Create())
            return Base64UrlEncode(sha.ComputeHash(Encoding.ASCII.GetBytes(codeVerifier)));
    }

    private static string Base64UrlEncode(byte[] bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
