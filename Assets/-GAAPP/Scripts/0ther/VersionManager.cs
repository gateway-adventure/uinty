using UnityEngine;
using TMPro;

#if UNITY_EDITOR
using UnityEditor;
#endif

[ExecuteAlways]
public class VersionManager : MonoBehaviour
{
    public TMP_Text version;

    private void OnEnable()
    {
        UpdateVersionLabel();
    }

    private void OnValidate()
    {
        UpdateVersionLabel();
    }

    private void Awake()
    {
        UpdateVersionLabel();
    }

    private void UpdateVersionLabel()
    {
        if (version == null) return;

#if UNITY_EDITOR
        int code = PlayerSettings.Android.bundleVersionCode;
#else
        // Use Application.version and try to parse it as an int if possible
        int code;
        if (!int.TryParse(Application.version.Replace(".", ""), out code))
        {
            version.text = Application.version;
            return;
        }
#endif
        version.text = FormatVersionCode(code);
    }

    private string FormatVersionCode(int code)
    {
        string raw = code.ToString("D10"); // Ensure 10 digits

        string year     = raw.Substring(0, 4);
        string month    = raw.Substring(4, 2);
        string day      = raw.Substring(6, 2);
        string revision = raw.Substring(8, 2);

        return $"{year}.{int.Parse(month)}.{int.Parse(day)}.{int.Parse(revision)}";
    }
}