using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put on the "Sign in with Email Code" button: hides the sign-in chooser and opens the email-code panel.
/// Wired in code so it does not depend on Inspector OnClick entries.
/// </summary>
[RequireComponent(typeof(Button))]
public class EmailCodeLoginOpener : MonoBehaviour
{
    [Tooltip("The email-code sign-in panel to open (has EmailCodeLoginUI).")]
    public GameObject emailCodePanel;
    [Tooltip("Optional panel to hide when opening (e.g. the sign-in chooser popup).")]
    public GameObject panelToClose;

    private void Awake() => GetComponent<Button>().onClick.AddListener(OpenEmailCodePanel);

    /// <summary>Hides <see cref="panelToClose"/> and shows <see cref="emailCodePanel"/>.</summary>
    public void OpenEmailCodePanel()
    {
        if (panelToClose != null)
            panelToClose.SetActive(false);
        if (emailCodePanel != null)
            emailCodePanel.SetActive(true);
    }
}
