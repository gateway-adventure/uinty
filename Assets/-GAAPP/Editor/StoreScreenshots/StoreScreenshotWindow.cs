using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor window for capturing App Store / Google Play screenshots at multiple resolutions from the Game View.
/// Open via Tools > GAAPP > Store Screenshots.
/// </summary>
public class StoreScreenshotWindow : EditorWindow
{
    private const string MenuPath = "Tools/GAAPP/Store Screenshots";
    private const string WindowTitle = "Store Screenshots";
    private const string SessionFolderDateFormat = "yyyy-MM-dd_HH-mm-ss";
    private const string ScreenshotExtension = ".png";
    private const string FallbackOutputFolder = "Screenshots";

    private const float RowPadding = 2f;
    private const float ColumnSpacing = 4f;
    private const float ToggleColumnWidth = 18f;
    private const float PlatformColumnWidth = 75f;
    private const float SizeColumnWidth = 55f;
    private const float SizeSeparatorWidth = 12f;
    private const float CaptureButtonWidth = 60f;
    private const float MinimumNameColumnWidth = 80f;
    private const float WindowMinWidth = 520f;
    private const float WindowMinHeight = 420f;

    private StoreScreenshotSettings settings;
    private SerializedObject serializedSettings;
    private UnityEditorInternal.ReorderableList presetList;
    private StoreScreenshotCaptureJob activeJob;
    private Vector2 scrollPosition;
    private string lastOutputFolder;

    /// <summary>
    /// Opens the Store Screenshots window.
    /// </summary>
    [MenuItem(MenuPath)]
    public static void Open()
    {
        StoreScreenshotWindow window = GetWindow<StoreScreenshotWindow>(WindowTitle);
        window.minSize = new Vector2(WindowMinWidth, WindowMinHeight);
        window.Show();
    }

    private void OnEnable()
    {
        settings = StoreScreenshotSettings.LoadOrCreate();
        serializedSettings = new SerializedObject(settings);
        BuildPresetList();
    }

    private void OnDisable()
    {
        activeJob?.Cancel();
    }

    private void BuildPresetList()
    {
        SerializedProperty presetsProperty = serializedSettings.FindProperty(nameof(StoreScreenshotSettings.presets));
        presetList = new UnityEditorInternal.ReorderableList(serializedSettings, presetsProperty, true, true, true, true)
        {
            elementHeight = EditorGUIUtility.singleLineHeight + RowPadding * 2f,
            drawHeaderCallback = DrawPresetHeader,
            drawElementCallback = DrawPresetElement,
            onAddCallback = AddPreset
        };
    }

    private void OnGUI()
    {
        if (settings == null)
        {
            OnEnable();
        }

        serializedSettings.Update();
        bool isCapturing = activeJob != null && activeJob.IsRunning;

        scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition);
        using (new EditorGUI.DisabledScope(isCapturing))
        {
            DrawOutputSettings();
            EditorGUILayout.Space();
            DrawPresetToolbar();
            presetList.DoLayoutList();
        }
        EditorGUILayout.EndScrollView();

        DrawCaptureFooter(isCapturing);
        serializedSettings.ApplyModifiedProperties();
    }

    private void DrawOutputSettings()
    {
        EditorGUILayout.LabelField("Output", EditorStyles.boldLabel);

        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.outputFolder)));
            if (GUILayout.Button("Browse", GUILayout.Width(CaptureButtonWidth)))
            {
                string picked = EditorUtility.OpenFolderPanel("Screenshot Output Folder", GetOutputRoot(), string.Empty);
                if (!string.IsNullOrEmpty(picked))
                {
                    serializedSettings.FindProperty(nameof(StoreScreenshotSettings.outputFolder)).stringValue = picked;
                }
            }

            if (GUILayout.Button("Open", GUILayout.Width(CaptureButtonWidth)))
            {
                Directory.CreateDirectory(GetOutputRoot());
                EditorUtility.RevealInFinder(GetOutputRoot());
            }
        }

        SerializedProperty useTimestampProperty = serializedSettings.FindProperty(nameof(StoreScreenshotSettings.useTimestampFolder));
        EditorGUILayout.PropertyField(useTimestampProperty);
        if (!useTimestampProperty.boolValue)
        {
            EditorGUI.indentLevel++;
            EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.customFolderName)));
            EditorGUI.indentLevel--;
        }

        EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.landscape)));
        EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.separateFolderPerPlatform)));
        EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.openFolderWhenDone)));
        EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.settleFrames)));
        EditorGUILayout.PropertyField(serializedSettings.FindProperty(nameof(StoreScreenshotSettings.settleSeconds)));
    }

    private void DrawPresetToolbar()
    {
        using (new EditorGUILayout.HorizontalScope())
        {
            EditorGUILayout.LabelField("Presets (portrait sizes)", EditorStyles.boldLabel);
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("All", EditorStyles.miniButtonLeft)) SetAllEnabled(true, null);
            if (GUILayout.Button("None", EditorStyles.miniButtonMid)) SetAllEnabled(false, null);
            if (GUILayout.Button("iOS", EditorStyles.miniButtonMid)) SetAllEnabled(true, StorePlatform.iOS);
            if (GUILayout.Button("Android", EditorStyles.miniButtonMid)) SetAllEnabled(true, StorePlatform.Android);

            if (GUILayout.Button("Reset", EditorStyles.miniButtonRight) &&
                EditorUtility.DisplayDialog(WindowTitle, "Replace all presets with the default store sizes?", "Reset", "Cancel"))
            {
                serializedSettings.ApplyModifiedProperties();
                Undo.RecordObject(settings, "Reset Screenshot Presets");
                settings.ResetPresetsToDefaults();
                EditorUtility.SetDirty(settings);
                serializedSettings.Update();
            }
        }
    }

    private void DrawCaptureFooter(bool isCapturing)
    {
        EditorGUILayout.Space();

        if (isCapturing)
        {
            float progress = activeJob.TotalCount == 0 ? 1f : (float)activeJob.CurrentIndex / activeJob.TotalCount;
            Rect progressRect = EditorGUILayout.GetControlRect(false, EditorGUIUtility.singleLineHeight);
            EditorGUI.ProgressBar(progressRect, progress,
                $"Capturing {activeJob.CurrentIndex + 1}/{activeJob.TotalCount}: {activeJob.CurrentLabel}");

            if (GUILayout.Button("Cancel", GUILayout.Height(EditorGUIUtility.singleLineHeight * 1.5f)))
            {
                activeJob.Cancel();
            }

            Repaint();
            return;
        }

        int enabledCount = CountEnabledPresets();
        EditorGUILayout.HelpBox("Captures the Game View at each enabled size. Keep the Game View tab visible while capturing. " +
                                "Works in Edit Mode and Play Mode.", MessageType.Info);

        using (new EditorGUI.DisabledScope(enabledCount == 0))
        {
            if (GUILayout.Button($"Capture {enabledCount} Screenshot(s)", GUILayout.Height(EditorGUIUtility.singleLineHeight * 2f)))
            {
                StartCapture(GetEnabledPresets());
            }
        }
    }

    private void DrawPresetHeader(Rect rect)
    {
        GetColumnRects(rect, out Rect toggleRect, out Rect nameRect, out Rect platformRect,
            out Rect widthRect, out Rect separatorRect, out Rect heightRect, out Rect buttonRect);
        EditorGUI.LabelField(nameRect, "Name");
        EditorGUI.LabelField(platformRect, "Platform");
        EditorGUI.LabelField(widthRect, "Width");
        EditorGUI.LabelField(heightRect, "Height");
    }

    private void DrawPresetElement(Rect rect, int index, bool isActive, bool isFocused)
    {
        SerializedProperty element = presetList.serializedProperty.GetArrayElementAtIndex(index);
        rect.y += RowPadding;
        rect.height = EditorGUIUtility.singleLineHeight;

        GetColumnRects(rect, out Rect toggleRect, out Rect nameRect, out Rect platformRect,
            out Rect widthRect, out Rect separatorRect, out Rect heightRect, out Rect buttonRect);

        EditorGUI.PropertyField(toggleRect, element.FindPropertyRelative(nameof(ScreenshotPreset.enabled)), GUIContent.none);
        EditorGUI.PropertyField(nameRect, element.FindPropertyRelative(nameof(ScreenshotPreset.displayName)), GUIContent.none);
        EditorGUI.PropertyField(platformRect, element.FindPropertyRelative(nameof(ScreenshotPreset.platform)), GUIContent.none);

        SerializedProperty widthProperty = element.FindPropertyRelative(nameof(ScreenshotPreset.width));
        SerializedProperty heightProperty = element.FindPropertyRelative(nameof(ScreenshotPreset.height));
        widthProperty.intValue = Mathf.Max(1, EditorGUI.IntField(widthRect, widthProperty.intValue));
        EditorGUI.LabelField(separatorRect, "x");
        heightProperty.intValue = Mathf.Max(1, EditorGUI.IntField(heightRect, heightProperty.intValue));

        if (GUI.Button(buttonRect, "Capture", EditorStyles.miniButton))
        {
            serializedSettings.ApplyModifiedProperties();
            StartCapture(new List<ScreenshotPreset> { settings.presets[index] });
        }
    }

    private static void GetColumnRects(Rect rect, out Rect toggleRect, out Rect nameRect, out Rect platformRect,
        out Rect widthRect, out Rect separatorRect, out Rect heightRect, out Rect buttonRect)
    {
        float fixedWidth = ToggleColumnWidth + PlatformColumnWidth + SizeColumnWidth * 2f + SizeSeparatorWidth +
                           CaptureButtonWidth + ColumnSpacing * 6f;
        float nameWidth = Mathf.Max(MinimumNameColumnWidth, rect.width - fixedWidth);

        float x = rect.x;
        toggleRect = new Rect(x, rect.y, ToggleColumnWidth, rect.height); x += ToggleColumnWidth + ColumnSpacing;
        nameRect = new Rect(x, rect.y, nameWidth, rect.height); x += nameWidth + ColumnSpacing;
        platformRect = new Rect(x, rect.y, PlatformColumnWidth, rect.height); x += PlatformColumnWidth + ColumnSpacing;
        widthRect = new Rect(x, rect.y, SizeColumnWidth, rect.height); x += SizeColumnWidth + ColumnSpacing;
        separatorRect = new Rect(x, rect.y, SizeSeparatorWidth, rect.height); x += SizeSeparatorWidth + ColumnSpacing;
        heightRect = new Rect(x, rect.y, SizeColumnWidth, rect.height); x += SizeColumnWidth + ColumnSpacing;
        buttonRect = new Rect(x, rect.y, CaptureButtonWidth, rect.height);
    }

    private void AddPreset(UnityEditorInternal.ReorderableList list)
    {
        serializedSettings.ApplyModifiedProperties();
        Undo.RecordObject(settings, "Add Screenshot Preset");
        settings.presets.Add(new ScreenshotPreset("New Preset", StorePlatform.Other, 1080, 1920, true));
        EditorUtility.SetDirty(settings);
        serializedSettings.Update();
    }

    private void SetAllEnabled(bool enabled, StorePlatform? onlyPlatform)
    {
        serializedSettings.ApplyModifiedProperties();
        Undo.RecordObject(settings, "Toggle Screenshot Presets");
        foreach (ScreenshotPreset preset in settings.presets)
        {
            preset.enabled = onlyPlatform.HasValue ? preset.platform == onlyPlatform.Value : enabled;
        }

        EditorUtility.SetDirty(settings);
        serializedSettings.Update();
    }

    private int CountEnabledPresets()
    {
        int count = 0;
        foreach (ScreenshotPreset preset in settings.presets)
        {
            if (preset.enabled) count++;
        }

        return count;
    }

    private List<ScreenshotPreset> GetEnabledPresets()
    {
        return settings.presets.FindAll(preset => preset.enabled);
    }

    private void StartCapture(List<ScreenshotPreset> presetsToCapture)
    {
        if (presetsToCapture.Count == 0)
        {
            return;
        }

        string sessionFolder = GetSessionFolder();
        List<ScreenshotRequest> requests = new List<ScreenshotRequest>();

        foreach (ScreenshotPreset preset in presetsToCapture)
        {
            int captureWidth = settings.landscape ? Mathf.Max(preset.width, preset.height) : Mathf.Min(preset.width, preset.height);
            int captureHeight = settings.landscape ? Mathf.Min(preset.width, preset.height) : Mathf.Max(preset.width, preset.height);

            string folder = settings.separateFolderPerPlatform
                ? Path.Combine(sessionFolder, preset.platform.ToString())
                : sessionFolder;
            string fileName = $"{SanitizeFileName(preset.displayName)}_{captureWidth}x{captureHeight}{ScreenshotExtension}";
            requests.Add(new ScreenshotRequest(preset.displayName, captureWidth, captureHeight, Path.Combine(folder, fileName)));
        }

        lastOutputFolder = sessionFolder;
        activeJob = new StoreScreenshotCaptureJob(requests, settings.settleFrames, settings.settleSeconds, OnCaptureFinished);
        activeJob.Start();
    }

    private void OnCaptureFinished(StoreScreenshotCaptureJob job)
    {
        string status = job.WasCanceled ? "canceled" : "finished";
        Debug.Log($"[Store Screenshots] Capture {status}: {job.SucceededCount} saved, {job.FailedCount} failed. Folder: {lastOutputFolder}");

        if (!job.WasCanceled && settings.openFolderWhenDone && job.SucceededCount > 0 && Directory.Exists(lastOutputFolder))
        {
            EditorUtility.RevealInFinder(lastOutputFolder);
        }

        Repaint();
    }

    /// <summary>
    /// Returns the folder for this capture run: a timestamp folder, a custom-named folder, or the output root itself.
    /// </summary>
    private string GetSessionFolder()
    {
        string outputRoot = GetOutputRoot();
        if (settings.useTimestampFolder)
        {
            return Path.Combine(outputRoot, DateTime.Now.ToString(SessionFolderDateFormat));
        }

        if (string.IsNullOrWhiteSpace(settings.customFolderName))
        {
            return outputRoot;
        }

        return Path.Combine(outputRoot, SanitizeFileName(settings.customFolderName));
    }

    private string GetOutputRoot()
    {
        string folder = string.IsNullOrWhiteSpace(settings.outputFolder) ? FallbackOutputFolder : settings.outputFolder;
        if (Path.IsPathRooted(folder))
        {
            return folder;
        }

        string projectRoot = Directory.GetParent(Application.dataPath).FullName;
        return Path.GetFullPath(Path.Combine(projectRoot, folder));
    }

    private static string SanitizeFileName(string name)
    {
        string sanitized = string.IsNullOrWhiteSpace(name) ? "Screenshot" : name.Trim();
        foreach (char invalidChar in Path.GetInvalidFileNameChars())
        {
            sanitized = sanitized.Replace(invalidChar, '_');
        }

        return sanitized.Replace(' ', '_');
    }
}
