using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Text;

public class DevConsole : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("Single TMP_Text UI object for all logs")]
    public TMP_Text logText;

    [Tooltip("Slider controlling font size")]
    public Slider fontSizeSlider;

    [Header("Settings")]
    [Tooltip("Maximum LOG LINES to keep in memory")]
    public int maxLogLines = 10000;

    private StringBuilder logBuilder = new StringBuilder();
    private int lineCount = 0;

    private const string FontSizePrefKey = "DevConsole_FontSize";

    private bool hideLogs = false;
    private bool hideWarnings = false;
    private bool hideErrors = false;

    void OnEnable()
    {
        Application.logMessageReceived += HandleLog;

        if (fontSizeSlider != null)
        {
            fontSizeSlider.onValueChanged.AddListener(UpdateFontSize);
            LoadSavedFontSize();
        }
    }

    void OnDisable()
    {
        Application.logMessageReceived -= HandleLog;

        if (fontSizeSlider != null)
        {
            fontSizeSlider.onValueChanged.RemoveListener(UpdateFontSize);
        }
    }

    private void HandleLog(string message, string stackTrace, LogType type)
    {
        if (logText == null) return;

        if (hideLogs && type == LogType.Log) return;
        if (hideWarnings && type == LogType.Warning) return;
        if (hideErrors && (type == LogType.Error || type == LogType.Exception)) return;

        string color = type switch
        {
            LogType.Warning => "#FFFF00",
            LogType.Error => "#FF0000",
            LogType.Exception => "#FF0000",
            _ => "#FFFFFF"
        };

        string sanitizedMessage = SanitizeText(message);
        string formatted = $"<color={color}>[{type}] {sanitizedMessage}</color>\n";

        logBuilder.Append(formatted);
        lineCount++;

        if (lineCount > maxLogLines)
            TrimOldLines();

        logText.text = logBuilder.ToString();
    }

    private string SanitizeText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        StringBuilder sanitized = new StringBuilder(text.Length);
        
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            
            if (char.IsHighSurrogate(c))
            {
                if (i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    sanitized.Append("[emoji]");
                    i++;
                }
            }
            else if (!char.IsLowSurrogate(c))
            {
                sanitized.Append(c);
            }
        }
        
        return sanitized.ToString();
    }

    private void TrimOldLines()
    {
        int removeCount = 200;
        int removed = 0;

        for (int i = 0; i < logBuilder.Length; i++)
        {
            if (logBuilder[i] == '\n')
            {
                removed++;
                if (removed >= removeCount)
                {
                    logBuilder.Remove(0, i + 1);
                    lineCount -= removeCount;
                    return;
                }
            }
        }
    }

    public void ClearConsole()
    {
        logBuilder.Clear();
        lineCount = 0;

        if (logText != null)
            logText.text = "";
    }

    public void UpdateFontSize(float size)
    {
        if (logText != null)
            logText.fontSize = size;

        PlayerPrefs.SetFloat(FontSizePrefKey, size);
        PlayerPrefs.Save();
    }

    private void LoadSavedFontSize()
    {
        if (fontSizeSlider != null && PlayerPrefs.HasKey(FontSizePrefKey))
        {
            float savedSize = PlayerPrefs.GetFloat(FontSizePrefKey);
            fontSizeSlider.value = savedSize;
            UpdateFontSize(savedSize);
        }
    }

    public void ToggleLogs() => hideLogs = !hideLogs;
    public void ToggleWarnings() => hideWarnings = !hideWarnings;
    public void ToggleErrors() => hideErrors = !hideErrors;

    public static void CopyTMPTextToClipboard(TMP_Text tmp)
    {
        if (tmp != null)
            GUIUtility.systemCopyBuffer = tmp.text;
    }
}
