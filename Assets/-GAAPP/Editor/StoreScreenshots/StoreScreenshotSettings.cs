using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Store the screenshot preset belongs to. Used for grouping output into sub-folders.
/// </summary>
public enum StorePlatform
{
    iOS,
    Android,
    Other
}

/// <summary>
/// A single screenshot resolution (defined in portrait orientation).
/// </summary>
[Serializable]
public class ScreenshotPreset
{
    public bool enabled = true;
    public string displayName = "New Preset";
    public StorePlatform platform = StorePlatform.Other;
    public int width = 1080;
    public int height = 1920;

    /// <summary>
    /// Creates a new preset with the given values.
    /// </summary>
    public ScreenshotPreset(string displayName, StorePlatform platform, int width, int height, bool enabled)
    {
        this.displayName = displayName;
        this.platform = platform;
        this.width = width;
        this.height = height;
        this.enabled = enabled;
    }
}

/// <summary>
/// Persistent, version-controllable settings for the Store Screenshot tool.
/// </summary>
public class StoreScreenshotSettings : ScriptableObject
{
    private const string DefaultAssetFolder = "Assets/-GAAPP/Editor/StoreScreenshots";
    private const string DefaultAssetPath = DefaultAssetFolder + "/StoreScreenshotSettings.asset";
    private const string DefaultOutputFolder = "Screenshots";
    private const int DefaultSettleFrames = 4;
    private const float DefaultSettleSeconds = 0.35f;

    [Tooltip("Output folder. Relative paths are resolved from the project root (next to Assets).")]
    public string outputFolder = DefaultOutputFolder;

    [Tooltip("Put each capture run in its own date/time-stamped sub-folder. Disable to use a custom folder name instead.")]
    public bool useTimestampFolder = true;

    [Tooltip("Sub-folder name used when the timestamp folder is disabled. Leave empty to save directly into the output folder. Existing files with the same name are overwritten.")]
    public string customFolderName = string.Empty;

    [Tooltip("Swap width/height of every preset to capture landscape screenshots.")]
    public bool landscape;

    [Tooltip("Put each platform's screenshots into its own sub-folder.")]
    public bool separateFolderPerPlatform = true;

    [Tooltip("Open the output folder in the file explorer once capturing is done.")]
    public bool openFolderWhenDone = true;

    [Tooltip("Minimum editor frames to wait after resizing the Game View before capturing.")]
    [Min(1)] public int settleFrames = DefaultSettleFrames;

    [Tooltip("Minimum seconds to wait after resizing the Game View before capturing (lets UI layout rebuild).")]
    [Min(0f)] public float settleSeconds = DefaultSettleSeconds;

    public List<ScreenshotPreset> presets = new List<ScreenshotPreset>();

    /// <summary>
    /// Finds the existing settings asset in the project, or creates one with default presets.
    /// </summary>
    public static StoreScreenshotSettings LoadOrCreate()
    {
        string[] guids = AssetDatabase.FindAssets("t:" + nameof(StoreScreenshotSettings));
        if (guids.Length > 0)
        {
            string existingPath = AssetDatabase.GUIDToAssetPath(guids[0]);
            StoreScreenshotSettings existing = AssetDatabase.LoadAssetAtPath<StoreScreenshotSettings>(existingPath);
            if (existing != null)
            {
                return existing;
            }
        }

        if (!AssetDatabase.IsValidFolder(DefaultAssetFolder))
        {
            Directory.CreateDirectory(DefaultAssetFolder);
            AssetDatabase.Refresh();
        }

        StoreScreenshotSettings created = CreateInstance<StoreScreenshotSettings>();
        created.ResetPresetsToDefaults();
        AssetDatabase.CreateAsset(created, DefaultAssetPath);
        AssetDatabase.SaveAssets();
        return created;
    }

    /// <summary>
    /// Replaces the preset list with current App Store / Google Play recommended sizes (portrait).
    /// </summary>
    public void ResetPresetsToDefaults()
    {
        presets = new List<ScreenshotPreset>
        {
            new ScreenshotPreset("iPhone 6.9 inch", StorePlatform.iOS, 1320, 2868, true),
            new ScreenshotPreset("iPhone 6.7 inch", StorePlatform.iOS, 1290, 2796, false),
            new ScreenshotPreset("iPhone 6.5 inch", StorePlatform.iOS, 1284, 2778, true),
            new ScreenshotPreset("iPhone 5.5 inch", StorePlatform.iOS, 1242, 2208, false),
            new ScreenshotPreset("iPad 13 inch", StorePlatform.iOS, 2064, 2752, true),
            new ScreenshotPreset("iPad 12.9 inch", StorePlatform.iOS, 2048, 2732, false),
            new ScreenshotPreset("Android Phone", StorePlatform.Android, 1080, 1920, true),
            new ScreenshotPreset("Android Phone Tall", StorePlatform.Android, 1080, 2400, false),
            new ScreenshotPreset("Android Tablet 7 inch", StorePlatform.Android, 1200, 1920, true),
            new ScreenshotPreset("Android Tablet 10 inch", StorePlatform.Android, 1600, 2560, true),
        };
    }
}
