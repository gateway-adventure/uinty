using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Shares adventures over Bluetooth: exports an adventure package (zip) with AdventurePackage, sends it
/// with BluetoothFileTransfer, and on the receiving device saves, imports and shows it on the adventure board
/// (Local.Adventure_Import rebuilds the board).
/// </summary>
public class BluetoothAdventureShare : MonoBehaviour
{
    private const string InboxFolderName = "BluetoothInbox";
    private const string GuidFileNameFormat = "N";
    private const int DefaultMaxImageDimension = 1024;
    private const int DefaultJpegQuality = 75;

    [Tooltip("Transfers the package bytes.")]
    public BluetoothFileTransfer fileTransfer;

    [Tooltip("Owns the local adventure data and the adventure board.")]
    public Local local;

    [Header("Image Shrinking (smaller = faster Bluetooth transfer)")]
    [Tooltip("Shrink images before sending. Off sends the original image files.")]
    public bool shrinkImages = true;

    [Tooltip("Longest image side in pixels after shrinking.")]
    [Min(1)] public int maxImageDimension = DefaultMaxImageDimension;

    [Tooltip("JPEG quality (1-100) for images without transparency. Transparent images stay PNG.")]
    [Range(1, 100)] public int jpegQuality = DefaultJpegQuality;

    /// <summary>Raised with a human-readable status line (export, import result, errors).</summary>
    public event Action<string> StatusChanged;

    /// <summary>Raised on the receiving device after an adventure was imported: (adventure ID, adventure name).</summary>
    public event Action<string, string> AdventureImported;

    private static string InboxDirectory => Path.Combine(Application.persistentDataPath, InboxFolderName);

    private void OnEnable()
    {
        if (fileTransfer == null)
        {
            Debug.LogWarning("BluetoothAdventureShare: fileTransfer is not assigned.");
            return;
        }
        fileTransfer.FileReceived += HandleFileReceived;
    }

    private void OnDisable()
    {
        if (fileTransfer != null) fileTransfer.FileReceived -= HandleFileReceived;
    }

    /// <summary>
    /// Exports the adventure with the given ID and sends it to the connected device.
    /// Returns false (and raises StatusChanged with the reason) if it could not start.
    /// </summary>
    public bool SendAdventure(string adventureId)
    {
        if (fileTransfer == null || local == null)
        {
            ReportStatus("Adventure sharing is not set up (missing references).");
            return false;
        }

        AdventuresTableData adventure = local.Adventure_Pull(adventureId);
        if (adventure == null)
        {
            ReportStatus("Choose an adventure to send first.");
            return false;
        }

        var imageOptions = shrinkImages ? new AdventurePackageImageOptions(maxImageDimension, jpegQuality) : null;
        string packagePath = AdventurePackage.Export(adventureId, imageOptions);
        if (string.IsNullOrEmpty(packagePath) || !File.Exists(packagePath))
        {
            ReportStatus($"Could not export '{adventure.Name}'.");
            return false;
        }

        byte[] packageBytes;
        try
        {
            packageBytes = File.ReadAllBytes(packagePath);
        }
        catch (IOException exception)
        {
            ReportStatus($"Could not read the exported package: {exception.Message}");
            return false;
        }

        if (!fileTransfer.SendFile(packageBytes, adventure.Name, BluetoothFileTransfer.ContentKind.AdventurePackage, out string errorMessage))
        {
            ReportStatus(errorMessage);
            return false;
        }
        ReportStatus($"Sending '{adventure.Name}' ({BluetoothFileTransfer.FormatKilobytes(packageBytes.Length)})...");
        return true;
    }

    private void HandleFileReceived(BluetoothFileTransfer.ContentKind kind, string fileName, byte[] fileBytes)
    {
        if (kind != BluetoothFileTransfer.ContentKind.AdventurePackage) return;
        if (local == null)
        {
            ReportStatus("Received an adventure, but Local is not assigned.");
            return;
        }

        string packagePath = Path.Combine(InboxDirectory, Guid.NewGuid().ToString(GuidFileNameFormat) + AdventurePackage.PackageFileExtension);
        try
        {
            Directory.CreateDirectory(InboxDirectory);
            File.WriteAllBytes(packagePath, fileBytes);
            string adventureId = local.Adventure_Import(packagePath);
            if (string.IsNullOrEmpty(adventureId))
            {
                ReportStatus($"Received '{fileName}', but the import failed.");
                return;
            }
            ReportStatus($"Added '{fileName}' to the adventure board.");
            AdventureImported?.Invoke(adventureId, fileName);
        }
        catch (Exception exception)
        {
            Debug.LogError($"BluetoothAdventureShare: import failed: {exception}");
            ReportStatus($"Received '{fileName}', but the import failed: {exception.Message}");
        }
        finally
        {
            TryDeleteFile(packagePath);
        }
    }

    private void ReportStatus(string message)
    {
        Debug.Log($"BluetoothAdventureShare: {message}");
        StatusChanged?.Invoke(message);
    }

    private static void TryDeleteFile(string path)
    {
        try
        {
            if (File.Exists(path)) File.Delete(path);
        }
        catch (IOException exception)
        {
            Debug.LogWarning($"BluetoothAdventureShare: could not delete {path}: {exception.Message}");
        }
    }
}
