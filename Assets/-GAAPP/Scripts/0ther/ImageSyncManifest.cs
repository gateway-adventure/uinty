using System;
using System.Collections.Generic;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Newtonsoft.Json;
using UnityEngine;

/// <summary>
/// Sync state for a single image: which remote version the local copy matches
/// and what the local file looked like the last time it was synced.
/// </summary>
[Serializable]
public class ImageSyncEntry
{
    /// <summary>Remote version token (Images sheet "LastUpdated") the local copy matches.</summary>
    public string LastUpdated;

    /// <summary>Hash of the local PNG bytes at the last upload or download.</summary>
    public string LocalHash;

    /// <summary>Spreadsheet ID whose Images sheet holds this version.</summary>
    public string SheetID;

    /// <summary>Google Drive file ID of the remote image.</summary>
    public string GID;
}

/// <summary>
/// Persists per-image sync state next to the cached PNGs so unchanged images
/// are neither re-uploaded nor re-downloaded.
/// </summary>
public class ImageSyncManifest
{
    private const string ManifestFileName = "ImageSyncManifest.json";
    private const string VersionPrefix = "v";
    private const string VersionTimeFormat = "yyyyMMddHHmmssfff";

    private readonly string manifestFilePath;
    private readonly Dictionary<string, ImageSyncEntry> entriesByImageID;

    private ImageSyncManifest(string manifestFilePath, Dictionary<string, ImageSyncEntry> entriesByImageID)
    {
        this.manifestFilePath = manifestFilePath;
        this.entriesByImageID = entriesByImageID;
    }

    /// <summary>
    /// Loads the manifest from the images folder, or returns an empty one if missing or unreadable.
    /// </summary>
    public static ImageSyncManifest Load(string imagesFolderPath)
    {
        string path = Path.Combine(imagesFolderPath, ManifestFileName);
        var entries = new Dictionary<string, ImageSyncEntry>();

        try
        {
            if (File.Exists(path))
            {
                var loaded = JsonConvert.DeserializeObject<Dictionary<string, ImageSyncEntry>>(File.ReadAllText(path));
                if (loaded != null)
                    entries = loaded;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"⚠️ ImageSyncManifest — could not read '{path}', starting fresh: {e.Message}");
        }

        return new ImageSyncManifest(path, entries);
    }

    /// <summary>
    /// Creates a new remote version token. Prefixed so Google Sheets keeps it as plain text
    /// instead of converting it to a number or date.
    /// </summary>
    public static string NewVersion()
    {
        return VersionPrefix + DateTime.UtcNow.ToString(VersionTimeFormat);
    }

    /// <summary>
    /// Returns a hex MD5 hash of the given bytes, used to detect local image changes.
    /// </summary>
    public static string ComputeHash(byte[] bytes)
    {
        using (MD5 md5 = MD5.Create())
        {
            byte[] hashBytes = md5.ComputeHash(bytes);
            var builder = new StringBuilder(hashBytes.Length * 2);
            foreach (byte b in hashBytes)
                builder.Append(b.ToString("x2"));
            return builder.ToString();
        }
    }

    /// <summary>
    /// True when the local bytes are unchanged since they were last synced with the given sheet,
    /// so an upload can be skipped. Outputs the known Drive file ID.
    /// </summary>
    public bool IsUploadUpToDate(string imageID, string sheetID, string localHash, out string gid)
    {
        gid = null;
        if (!entriesByImageID.TryGetValue(imageID, out ImageSyncEntry entry))
            return false;

        bool isUpToDate = entry.SheetID == sheetID
                          && !string.IsNullOrEmpty(entry.GID)
                          && !string.IsNullOrEmpty(entry.LastUpdated)
                          && entry.LocalHash == localHash;

        if (isUpToDate)
            gid = entry.GID;
        return isUpToDate;
    }

    /// <summary>
    /// True when the cached local copy already matches the given remote version,
    /// so a download can be skipped.
    /// </summary>
    public bool IsDownloadUpToDate(string imageID, string remoteVersion)
    {
        if (string.IsNullOrEmpty(remoteVersion))
            return false;

        return entriesByImageID.TryGetValue(imageID, out ImageSyncEntry entry)
               && entry.LastUpdated == remoteVersion;
    }

    /// <summary>
    /// Records a successful upload or download and saves the manifest to disk.
    /// </summary>
    public void Record(string imageID, string sheetID, string gid, string version, string localHash)
    {
        entriesByImageID[imageID] = new ImageSyncEntry
        {
            LastUpdated = version,
            LocalHash = localHash,
            SheetID = sheetID,
            GID = gid
        };
        Save();
    }

    private void Save()
    {
        try
        {
            string directory = Path.GetDirectoryName(manifestFilePath);
            if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                Directory.CreateDirectory(directory);

            File.WriteAllText(manifestFilePath, JsonConvert.SerializeObject(entriesByImageID, Formatting.Indented));
            WebGLFileSystemSync.Sync();
        }
        catch (Exception e)
        {
            Debug.LogWarning($"⚠️ ImageSyncManifest — could not save '{manifestFilePath}': {e.Message}");
        }
    }
}
