using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class TPM_InputWatcher : MonoBehaviour
{
    public TMP_InputField TPM_inputfild;
    public ContentSizeFitter contentSizeFitter;
    public RectTransform rectTransform;

    private bool hasEnabledFitter = false;

    void Start()
    {
        if (TPM_inputfild == null || contentSizeFitter == null || rectTransform == null)
        {
            Debug.LogWarning("Missing references on TPM_InputWatcher.");
            return;
        }

        TPM_inputfild.onValueChanged.AddListener(OnInputChanged);
    }

    void OnInputChanged(string newText)
    {
        TPM_inputfild.textComponent.ForceMeshUpdate();
        int lineCount = TPM_inputfild.textComponent.textInfo.lineCount;

        if (string.IsNullOrWhiteSpace(newText))
        {
            contentSizeFitter.enabled = false;
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.x, 100f);
        }
        else if (!hasEnabledFitter && lineCount > 1)
        {
            contentSizeFitter.enabled = true;
            hasEnabledFitter = true;
            Debug.Log("Multiline detected—ContentSizeFitter enabled.");
        }
    }
}