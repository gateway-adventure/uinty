using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using TMPro;
using System.Text.RegularExpressions;

[ExecuteAlways]
[RequireComponent(typeof(Button))]
public class DevButton : MonoBehaviour
{
    [Tooltip("If true, only show the method name (e.g., 'Test Method' instead of 'SceneManager.TestMethod')")]
    public bool showOnlyMethodName = false;

#if UNITY_EDITOR
    // void OnValidate()
    // {
    //     // Prevent logging during Play mode
    //     if (Application.isPlaying) return;

    //     Button button = GetComponent<Button>();
    //     if (button == null || button.onClick == null)
    //     {
    //         Debug.LogWarning("Missing Button or OnClick event.");
    //         return;
    //     }

    //     string methodInfo = "";
    //     int count = button.onClick.GetPersistentEventCount();

    //     for (int i = 0; i < count; i++)
    //     {
    //         Object target = button.onClick.GetPersistentTarget(i);
    //         string methodName = button.onClick.GetPersistentMethodName(i);
    //         string formattedMethod = AddSpacesToCamelCase(methodName);

    //         methodInfo += showOnlyMethodName
    //             ? $"{formattedMethod}\n"
    //             : $"{target?.name}.{formattedMethod}\n";
    //     }

    //     Debug.Log($"DevButton: Method Info →\n{methodInfo}");

    //     TMP_Text tmpText = GetComponentInChildren<TMP_Text>(true);
    //     if (tmpText != null)
    //     {
    //         tmpText.text = methodInfo;
    //     }
    //     else
    //     {
    //         Debug.LogWarning("No TMP_Text child found.");
    //     }
    // }

    // private string AddSpacesToCamelCase(string input)
    // {
    //     if (string.IsNullOrEmpty(input)) return input;
    //     return Regex.Replace(input, "(\\B[A-Z])", " $1");
    // }
#endif
}