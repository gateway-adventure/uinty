using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;

/// <summary>
/// How ID collisions are resolved when importing an adventure package.
/// Only IncomingOverrides is implemented for now; a popup will select this later.
/// </summary>
public enum AdventureImportConflictMode
{
    IncomingOverrides,
    LocalOverrides
}

/// <summary>Serialized content of manifest.json inside an adventure package.</summary>
[Serializable]
public class AdventurePackageManifest
{
    [JsonProperty("FormatVersion")]
    public int FormatVersion { get; set; }

    [JsonProperty("ExportedAt")]
    public long ExportedAt { get; set; }

    [JsonProperty("Adventure")]
    public AdventuresTableData Adventure { get; set; }

    [JsonProperty("Tasks")]
    public List<TasksTableData> Tasks { get; set; } = new List<TasksTableData>();

    /// <summary>Component type (e.g. "Image") -> raw component records.</summary>
    [JsonProperty("Components")]
    public Dictionary<string, List<JObject>> Components { get; set; } = new Dictionary<string, List<JObject>>();

    [JsonProperty("ImageIDs")]
    public List<string> ImageIDs { get; set; } = new List<string>();
}

/// <summary>
/// Optional image shrinking for AdventurePackage.Export (e.g. for slow Bluetooth sharing).
/// Images are scaled to fit MaxImageDimension and opaque ones re-encoded as JPEG at JpegQuality.
/// </summary>
public class AdventurePackageImageOptions
{
    /// <summary>Longest image side in pixels after shrinking (0 = keep the size).</summary>
    public int MaxImageDimension { get; }

    /// <summary>JPEG quality 1-100 for opaque images.</summary>
    public int JpegQuality { get; }

    /// <summary>Creates image options with the given maximum size and JPEG quality.</summary>
    public AdventurePackageImageOptions(int maxImageDimension, int jpegQuality)
    {
        MaxImageDimension = maxImageDimension;
        JpegQuality = jpegQuality;
    }
}

/// <summary>
/// Exports an adventure (tasks, components and images) into a single compressed
/// .gaadv file (ZIP archive) and imports it back.
/// </summary>
public static class AdventurePackage
{
    public const string PackageFileExtension = ".zip";

    private const int CurrentFormatVersion = 1;
    private const string ManifestEntryName = "manifest.json";
    private const string ImagesEntryFolder = "images/";
    private const string ImageFileExtension = ".png";
    private const string ExportFolderName = "Exports";
    private const string AdventuresFileName = "Adventures.json";
    private const string TasksFileName = "Tasks.json";
    private const string ComponentsFolderName = "Tasks_Components";
    private const string ImagesFolderName = "Images";
    private const string ComponentFileSuffix = "s.json";
    private const string ComponentSeparator = ",";
    private const string ImageIdFieldSuffix = "ImageID";
    private const string ImageIdListFieldSuffix = "ImageIDs";
    private const string IdField = "ID";
    private const string TaskComponentType = "Task";
    private const string ComponentTaskReferenceField = "Tasks";
    private const long BytesPerKilobyte = 1024;

    private static string DataRoot => Application.persistentDataPath;
    private static string AdventuresFilePath => Path.Combine(DataRoot, AdventuresFileName);
    private static string TasksFilePath => Path.Combine(DataRoot, TasksFileName);
    private static string ComponentsDirectory => Path.Combine(DataRoot, ComponentsFolderName);
    private static string ImagesDirectory => Path.Combine(DataRoot, ImagesFolderName);

    /// <summary>Default export folder: persistentDataPath/Exports.</summary>
    public static string ExportDirectory => Path.Combine(DataRoot, ExportFolderName);

    #region Export

    /// <summary>
    /// Exports the adventure with the given ID to persistentDataPath/Exports.
    /// Returns the full path of the written file, or null on failure.
    /// Pass imageOptions to shrink images (smaller package); null keeps the original image files.
    /// </summary>
    public static string Export(string adventureID, AdventurePackageImageOptions imageOptions = null)
    {
        var adventure = ReadList<AdventuresTableData>(AdventuresFilePath).FirstOrDefault(a => a.ID == adventureID);
        if (adventure == null)
        {
            Debug.LogError($"Export failed: adventure '{adventureID}' not found.");
            return null;
        }

        var manifest = BuildManifest(adventure);

        Directory.CreateDirectory(ExportDirectory);
        string outputPath = Path.Combine(ExportDirectory, MakeSafeFileName(adventure.Name, adventure.ID) + PackageFileExtension);

        WritePackage(manifest, outputPath, imageOptions);
        Debug.Log($"Exported adventure '{adventure.Name}' ({manifest.Tasks.Count} tasks, " +
                  $"{manifest.Components.Values.Sum(c => c.Count)} components, {manifest.ImageIDs.Count} images) to {outputPath}");
        return outputPath;
    }

    private static AdventurePackageManifest BuildManifest(AdventuresTableData adventure)
    {
        var manifest = new AdventurePackageManifest
        {
            FormatVersion = CurrentFormatVersion,
            ExportedAt = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
            Adventure = adventure
        };

        var imageIDs = new HashSet<string>();
        AddIfNotEmpty(imageIDs, adventure.ImageID);

        var tasksByID = new Dictionary<string, TasksTableData>();
        foreach (var task in ReadList<TasksTableData>(TasksFilePath))
            if (!string.IsNullOrEmpty(task.ID)) tasksByID[task.ID] = task;

        // Root task comes from the adventure's Task field (legacy adventures fall back to the adventure ID);
        // children are linked via "Task,<ID>" component entries.
        var pendingTaskIDs = new Queue<string>();
        var visitedTaskIDs = new HashSet<string>();
        void EnqueueTask(string taskID)
        {
            if (!string.IsNullOrWhiteSpace(taskID) && visitedTaskIDs.Add(taskID)) pendingTaskIDs.Enqueue(taskID);
        }

        string rootTaskID = adventure.GetRootTaskID();
        EnqueueTask(rootTaskID);
        EnqueueTask(adventure.InfoTaskID);

        var componentFileCache = new Dictionary<string, List<JObject>>();
        while (pendingTaskIDs.Count > 0)
        {
            string taskID = pendingTaskIDs.Dequeue();
            if (!tasksByID.TryGetValue(taskID, out var task))
            {
                if (taskID != rootTaskID) Debug.LogWarning($"Export: task '{taskID}' not found, skipping.");
                continue;
            }
            manifest.Tasks.Add(task);

            if (task.Components == null) continue;
            foreach (var componentEntry in task.Components)
            {
                if (!TryParseComponentEntry(componentEntry, out string componentType, out string componentID)) continue;

                if (componentType == TaskComponentType)
                {
                    EnqueueTask(componentID);
                    continue;
                }

                if (!componentFileCache.TryGetValue(componentType, out var componentRecords))
                {
                    componentRecords = ReadComponentFile(componentType);
                    componentFileCache[componentType] = componentRecords;
                }

                var record = componentRecords.FirstOrDefault(r => (string)r[IdField] == componentID);
                if (record == null)
                {
                    Debug.LogWarning($"Export: component '{componentEntry}' not found, skipping.");
                    continue;
                }

                if (!manifest.Components.TryGetValue(componentType, out var exportedRecords))
                {
                    exportedRecords = new List<JObject>();
                    manifest.Components[componentType] = exportedRecords;
                }
                if (exportedRecords.All(r => (string)r[IdField] != componentID))
                    exportedRecords.Add(record);

                CollectImageIDs(record, imageIDs);

                // Components (e.g. Password) can reference further tasks via a "Tasks" field.
                var referencedTasks = record[ComponentTaskReferenceField];
                if (referencedTasks?.Type == JTokenType.String) EnqueueTaskReference((string)referencedTasks);
                else if (referencedTasks is JArray referencedArray)
                    foreach (var token in referencedArray)
                        if (token.Type == JTokenType.String) EnqueueTaskReference((string)token);
            }
        }

        void EnqueueTaskReference(string reference)
        {
            // Accepts either "<ID>" or "Task,<ID>"; only follows IDs that are real tasks.
            string referencedID = TryParseComponentEntry(reference, out _, out string parsedID) ? parsedID : reference?.Trim();
            if (!string.IsNullOrEmpty(referencedID) && tasksByID.ContainsKey(referencedID)) EnqueueTask(referencedID);
        }

        manifest.ImageIDs = imageIDs.ToList();
        return manifest;
    }

    private static void WritePackage(AdventurePackageManifest manifest, string outputPath, AdventurePackageImageOptions imageOptions)
    {
        long originalImageBytes = 0;
        long writtenImageBytes = 0;
        using (var fileStream = new FileStream(outputPath, FileMode.Create))
        using (var archive = new ZipArchive(fileStream, ZipArchiveMode.Create))
        {
            var manifestEntry = archive.CreateEntry(ManifestEntryName, System.IO.Compression.CompressionLevel.Optimal);
            using (var writer = new StreamWriter(manifestEntry.Open()))
                writer.Write(JsonConvert.SerializeObject(manifest, Formatting.None));

            foreach (var imageID in manifest.ImageIDs)
            {
                string imagePath = Path.Combine(ImagesDirectory, imageID + ImageFileExtension);
                if (!File.Exists(imagePath))
                {
                    Debug.LogWarning($"Export: image '{imageID}' missing on disk, skipping.");
                    continue;
                }
                string entryName = ImagesEntryFolder + imageID + ImageFileExtension;
                if (imageOptions == null)
                {
                    // PNGs are already compressed, so skip extra compression work.
                    archive.CreateEntryFromFile(imagePath, entryName, System.IO.Compression.CompressionLevel.NoCompression);
                    continue;
                }

                // The entry keeps the ".png" name even when the bytes are JPEG: the app's loaders detect the format.
                byte[] originalBytes = File.ReadAllBytes(imagePath);
                byte[] imageBytes = AdventureImageCompressor.Shrink(originalBytes, imageOptions.MaxImageDimension, imageOptions.JpegQuality);
                originalImageBytes += originalBytes.Length;
                writtenImageBytes += imageBytes.Length;

                var imageEntry = archive.CreateEntry(entryName, System.IO.Compression.CompressionLevel.NoCompression);
                using (var entryStream = imageEntry.Open())
                    entryStream.Write(imageBytes, 0, imageBytes.Length);
            }
        }

        if (imageOptions != null)
            Debug.Log($"Export: images shrunk from {originalImageBytes / BytesPerKilobyte} KB to {writtenImageBytes / BytesPerKilobyte} KB.");
    }

    #endregion

    #region Import

    /// <summary>
    /// Imports a .gaadv package into local storage. Returns the imported adventure ID, or null on failure.
    /// Call your normal reload (e.g. re-read Adventures/Tasks JSON) afterwards so in-memory caches refresh.
    /// </summary>
    public static string Import(string packagePath, AdventureImportConflictMode conflictMode = AdventureImportConflictMode.IncomingOverrides)
    {
        if (!File.Exists(packagePath))
        {
            Debug.LogError($"Import failed: file not found at {packagePath}");
            return null;
        }

        try
        {
            using (var archive = ZipFile.OpenRead(packagePath))
            {
                var manifestEntry = archive.GetEntry(ManifestEntryName);
                if (manifestEntry == null)
                {
                    Debug.LogError("Import failed: package has no manifest.json.");
                    return null;
                }

                AdventurePackageManifest manifest;
                using (var reader = new StreamReader(manifestEntry.Open()))
                    manifest = JsonConvert.DeserializeObject<AdventurePackageManifest>(reader.ReadToEnd());

                if (manifest?.Adventure == null)
                {
                    Debug.LogError("Import failed: manifest has no adventure.");
                    return null;
                }
                if (manifest.FormatVersion > CurrentFormatVersion)
                    Debug.LogWarning($"Import: package format v{manifest.FormatVersion} is newer than supported v{CurrentFormatVersion}.");

                bool incomingWins = conflictMode == AdventureImportConflictMode.IncomingOverrides;

                manifest.Adventure.DownLoaded = true;
                MergeTyped(AdventuresFilePath, new List<AdventuresTableData> { manifest.Adventure }, incomingWins);
                MergeTyped(TasksFilePath, manifest.Tasks, incomingWins);

                foreach (var componentGroup in manifest.Components)
                    MergeComponentFile(componentGroup.Key, componentGroup.Value, incomingWins);

                ExtractImages(archive, incomingWins);

                Debug.Log($"Imported adventure '{manifest.Adventure.Name}' ({manifest.Adventure.ID}).");
                return manifest.Adventure.ID;
            }
        }
        catch (Exception exception)
        {
            Debug.LogError($"Import failed: {exception.Message}");
            return null;
        }
    }

    private static void ExtractImages(ZipArchive archive, bool incomingWins)
    {
        Directory.CreateDirectory(ImagesDirectory);
        foreach (var entry in archive.Entries)
        {
            if (!entry.FullName.StartsWith(ImagesEntryFolder) || string.IsNullOrEmpty(entry.Name)) continue;

            string destination = Path.Combine(ImagesDirectory, entry.Name);
            if (File.Exists(destination) && !incomingWins) continue;
            entry.ExtractToFile(destination, overwrite: true);
        }
    }

    private static void MergeTyped<T>(string filePath, List<T> incoming, bool incomingWins) where T : IHasID
    {
        if (incoming == null || incoming.Count == 0) return;

        var existing = ReadList<T>(filePath);
        foreach (var item in incoming)
        {
            int index = existing.FindIndex(e => e.ID == item.ID);
            if (index < 0) existing.Add(item);
            else if (incomingWins) existing[index] = item;
        }
        WriteJson(filePath, existing);
    }

    private static void MergeComponentFile(string componentType, List<JObject> incoming, bool incomingWins)
    {
        if (incoming == null || incoming.Count == 0) return;

        var existing = ReadComponentFile(componentType);
        foreach (var record in incoming)
        {
            string id = (string)record[IdField];
            int index = existing.FindIndex(e => (string)e[IdField] == id);
            if (index < 0) existing.Add(record);
            else if (incomingWins) existing[index] = record;
        }

        Directory.CreateDirectory(ComponentsDirectory);
        WriteJson(GetComponentFilePath(componentType), existing);
    }

    #endregion

    #region Helpers

    private static bool TryParseComponentEntry(string entry, out string componentType, out string componentID)
    {
        componentType = componentID = null;
        if (string.IsNullOrWhiteSpace(entry)) return false;

        string[] parts = entry.Split(new[] { ComponentSeparator }, StringSplitOptions.None);
        if (parts.Length < 2) return false;

        componentType = parts[0].Trim();
        componentID = parts[1].Trim();
        return componentType.Length > 0 && componentID.Length > 0;
    }

    /// <summary>Finds every field ending in "ImageID" or "ImageIDs" (string or array) and collects the values.</summary>
    private static void CollectImageIDs(JObject record, HashSet<string> imageIDs)
    {
        foreach (var property in record.Properties())
        {
            bool isImageField = property.Name.EndsWith(ImageIdFieldSuffix, StringComparison.OrdinalIgnoreCase) ||
                                property.Name.EndsWith(ImageIdListFieldSuffix, StringComparison.OrdinalIgnoreCase);
            if (!isImageField) continue;

            if (property.Value.Type == JTokenType.String)
                AddIfNotEmpty(imageIDs, (string)property.Value);
            else if (property.Value is JArray array)
                foreach (var token in array)
                    if (token.Type == JTokenType.String) AddIfNotEmpty(imageIDs, (string)token);
        }
    }

    private static string GetComponentFilePath(string componentType) =>
        Path.Combine(ComponentsDirectory, componentType + ComponentFileSuffix);

    private static List<JObject> ReadComponentFile(string componentType) =>
        ReadList<JObject>(GetComponentFilePath(componentType));

    private static List<T> ReadList<T>(string filePath)
    {
        if (!File.Exists(filePath)) return new List<T>();
        var list = JsonConvert.DeserializeObject<List<T>>(File.ReadAllText(filePath));
        return list?.Where(item => item != null).ToList() ?? new List<T>();
    }

    private static void WriteJson<T>(string filePath, List<T> list)
    {
        var settings = new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore, Formatting = Formatting.Indented };
        File.WriteAllText(filePath, JsonConvert.SerializeObject(list, settings));
    }

    private static void AddIfNotEmpty(HashSet<string> set, string value)
    {
        if (!string.IsNullOrWhiteSpace(value)) set.Add(value);
    }

    private static string MakeSafeFileName(string name, string fallback)
    {
        string baseName = string.IsNullOrWhiteSpace(name) ? fallback : name;
        foreach (char invalid in Path.GetInvalidFileNameChars())
            baseName = baseName.Replace(invalid, '_');
        return baseName;
    }

    #endregion
}
