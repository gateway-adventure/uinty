using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;

/// <summary>
/// Platform-appropriate storage for Supabase session secrets (never PlayerPrefs or Users.json):
/// <list type="bullet">
/// <item>WebGL: browser localStorage (same origin only), via GaSupabaseAuth.jslib.</item>
/// <item>Android: AES-GCM with a non-exportable Android Keystore key, via GaSecureStorage.java.</item>
/// <item>iOS: Keychain (this device only), via GaKeychain.mm.</item>
/// <item>Windows (player + editor): DPAPI, bound to the current Windows user.</item>
/// <item>macOS / Linux: AES file encrypted with a device-derived key (obfuscation only, see report).</item>
/// </list>
/// </summary>
public static class SecureSessionStorage
{
    private const string StorageFolderName = "auth";
    private const string StorageFileExtension = ".dat";

#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern int GaAuth_StorageSet(string key, string value);
    [DllImport("__Internal")] private static extern string GaAuth_StorageGet(string key);
    [DllImport("__Internal")] private static extern void GaAuth_StorageRemove(string key);

    /// <summary>Human-readable name of the storage backend in use.</summary>
    public const string BackendName = "Browser localStorage";

    /// <summary>Stores a secret value. Returns true on success.</summary>
    public static bool Save(string key, string value) => GaAuth_StorageSet(key, value) == 1;

    /// <summary>Loads a secret value, or null when missing.</summary>
    public static string Load(string key) => GaAuth_StorageGet(key);

    /// <summary>Deletes a secret value.</summary>
    public static void Delete(string key) => GaAuth_StorageRemove(key);

#elif UNITY_ANDROID && !UNITY_EDITOR
    private const string AndroidStorageClassName = "com.gatewayadventure.auth.GaSecureStorage";
    private const string UnityPlayerClassName = "com.unity3d.player.UnityPlayer";
    private const string CurrentActivityField = "currentActivity";

    /// <summary>Human-readable name of the storage backend in use.</summary>
    public const string BackendName = "Android Keystore (AES-GCM)";

    /// <summary>Stores a secret value. Returns true on success.</summary>
    public static bool Save(string key, string value) =>
        CallAndroid(storage => storage.CallStatic<bool>("set", CurrentActivity(), key, value), false);

    /// <summary>Loads a secret value, or null when missing.</summary>
    public static string Load(string key) =>
        CallAndroid(storage => storage.CallStatic<string>("get", CurrentActivity(), key), null);

    /// <summary>Deletes a secret value.</summary>
    public static void Delete(string key) =>
        CallAndroid(storage => { storage.CallStatic("remove", CurrentActivity(), key); return true; }, false);

    private static AndroidJavaObject CurrentActivity()
    {
        using (var unityPlayer = new AndroidJavaClass(UnityPlayerClassName))
            return unityPlayer.GetStatic<AndroidJavaObject>(CurrentActivityField);
    }

    private static T CallAndroid<T>(Func<AndroidJavaClass, T> call, T fallback)
    {
        try
        {
            using (var storage = new AndroidJavaClass(AndroidStorageClassName))
                return call(storage);
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ SecureSessionStorage (Android): " + ex.Message);
            return fallback;
        }
    }

#elif UNITY_IOS && !UNITY_EDITOR
    [DllImport("__Internal")] private static extern bool GaKeychain_Set(string key, string value);
    [DllImport("__Internal")] private static extern string GaKeychain_Get(string key);
    [DllImport("__Internal")] private static extern void GaKeychain_Delete(string key);

    /// <summary>Human-readable name of the storage backend in use.</summary>
    public const string BackendName = "iOS Keychain";

    /// <summary>Stores a secret value. Returns true on success.</summary>
    public static bool Save(string key, string value) => GaKeychain_Set(key, value);

    /// <summary>Loads a secret value, or null when missing.</summary>
    public static string Load(string key) => GaKeychain_Get(key);

    /// <summary>Deletes a secret value.</summary>
    public static void Delete(string key) => GaKeychain_Delete(key);

#else
    /// <summary>Stores a secret value. Returns true on success.</summary>
    public static bool Save(string key, string value)
    {
        try
        {
            string path = FilePathFor(key);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, Protect(Encoding.UTF8.GetBytes(value ?? string.Empty)));
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogError("❌ SecureSessionStorage: could not save: " + ex.Message);
            return false;
        }
    }

    /// <summary>Loads a secret value, or null when missing or unreadable.</summary>
    public static string Load(string key)
    {
        string path = FilePathFor(key);
        if (!File.Exists(path))
            return null;

        try
        {
            return Encoding.UTF8.GetString(Unprotect(File.ReadAllBytes(path)));
        }
        catch (Exception ex)
        {
            // Unreadable (e.g. copied from another user/machine): drop it so the user signs in again.
            Debug.LogWarning("⚠️ SecureSessionStorage: stored session unreadable, discarding: " + ex.Message);
            Delete(key);
            return null;
        }
    }

    /// <summary>Deletes a secret value.</summary>
    public static void Delete(string key)
    {
        try
        {
            string path = FilePathFor(key);
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("⚠️ SecureSessionStorage: could not delete: " + ex.Message);
        }
    }

    private static string FilePathFor(string key)
    {
        var safeName = new StringBuilder();
        foreach (char character in key)
            safeName.Append(char.IsLetterOrDigit(character) ? character : '_');
        return Path.Combine(Application.persistentDataPath, StorageFolderName, safeName + StorageFileExtension);
    }

#if UNITY_STANDALONE_WIN || UNITY_EDITOR_WIN
    /// <summary>Human-readable name of the storage backend in use.</summary>
    public const string BackendName = "Windows DPAPI (current user)";

    private const int CryptProtectUiForbidden = 0x1;
    private static readonly byte[] DpapiEntropy = Encoding.UTF8.GetBytes("GAAPP.SupabaseAuth.v1");

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref DataBlob dataIn, string description, ref DataBlob entropy,
        IntPtr reserved, IntPtr prompt, int flags, ref DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(ref DataBlob dataIn, IntPtr description, ref DataBlob entropy,
        IntPtr reserved, IntPtr prompt, int flags, ref DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);

    private static byte[] Protect(byte[] plain) => RunDpapi(plain, true);

    private static byte[] Unprotect(byte[] protectedBytes) => RunDpapi(protectedBytes, false);

    private static byte[] RunDpapi(byte[] input, bool protect)
    {
        var inputBlob = ToBlob(input);
        var entropyBlob = ToBlob(DpapiEntropy);
        var outputBlob = new DataBlob();
        try
        {
            bool succeeded = protect
                ? CryptProtectData(ref inputBlob, null, ref entropyBlob, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref outputBlob)
                : CryptUnprotectData(ref inputBlob, IntPtr.Zero, ref entropyBlob, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref outputBlob);
            if (!succeeded)
                throw new CryptographicException("DPAPI error " + Marshal.GetLastWin32Error());

            var output = new byte[outputBlob.Size];
            Marshal.Copy(outputBlob.Data, output, 0, outputBlob.Size);
            return output;
        }
        finally
        {
            Marshal.FreeHGlobal(inputBlob.Data);
            Marshal.FreeHGlobal(entropyBlob.Data);
            if (outputBlob.Data != IntPtr.Zero)
                LocalFree(outputBlob.Data);
        }
    }

    private static DataBlob ToBlob(byte[] bytes)
    {
        var blob = new DataBlob { Size = bytes.Length, Data = Marshal.AllocHGlobal(Math.Max(bytes.Length, 1)) };
        Marshal.Copy(bytes, 0, blob.Data, bytes.Length);
        return blob;
    }
#else
    /// <summary>Human-readable name of the storage backend in use.</summary>
    public const string BackendName = "Device-key AES file (obfuscation)";

    private const int AesBlockSizeBytes = 16;

    // No OS keychain bridge is available on this platform without a native plugin, so the file is
    // encrypted with a key derived from the device ID. This prevents casual reading/copying, but is
    // NOT equivalent to a hardware-backed keychain.
    private static byte[] DeviceKey()
    {
        using (var sha = SHA256.Create())
            return sha.ComputeHash(Encoding.UTF8.GetBytes(SystemInfo.deviceUniqueIdentifier + "|" + Application.identifier + "|GAAPP.SupabaseAuth.v1"));
    }

    private static byte[] Protect(byte[] plain)
    {
        using (var aes = Aes.Create())
        {
            aes.Key = DeviceKey();
            aes.GenerateIV();
            using (var encryptor = aes.CreateEncryptor())
            {
                byte[] cipher = encryptor.TransformFinalBlock(plain, 0, plain.Length);
                var output = new byte[AesBlockSizeBytes + cipher.Length];
                Buffer.BlockCopy(aes.IV, 0, output, 0, AesBlockSizeBytes);
                Buffer.BlockCopy(cipher, 0, output, AesBlockSizeBytes, cipher.Length);
                return output;
            }
        }
    }

    private static byte[] Unprotect(byte[] stored)
    {
        if (stored.Length <= AesBlockSizeBytes)
            throw new CryptographicException("stored data too short");

        using (var aes = Aes.Create())
        {
            aes.Key = DeviceKey();
            var iv = new byte[AesBlockSizeBytes];
            Buffer.BlockCopy(stored, 0, iv, 0, AesBlockSizeBytes);
            aes.IV = iv;
            using (var decryptor = aes.CreateDecryptor())
                return decryptor.TransformFinalBlock(stored, AesBlockSizeBytes, stored.Length - AesBlockSizeBytes);
        }
    }
#endif
#endif
}
