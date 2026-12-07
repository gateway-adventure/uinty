using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Backup "Sign in with Email Code" screen (Supabase passwordless email OTP).
/// Google sign-in stays the primary method; this panel only signs in to accounts that are already linked.
/// Buttons are wired in code, so only the references below need to be assigned in the Inspector.
/// Codes and tokens are never logged.
/// </summary>
public class EmailCodeLoginUI : MonoBehaviour
{
    private const float ResendCooldownSeconds = 60f;
    private const string ResendLabel = "Resend Code";
    private const string ResendCooldownLabelFormat = "Resend in {0}s";
    private const string SendingMessage = "Sending code…";
    private const string VerifyingMessage = "Verifying code…";
    private const string ClipboardEmptyMessage = "No code found on the clipboard. Copy the code from your email first.";
    private const string EnterEmailFirstMessage = "Enter your email and press Send Code first.";

    [Header("References")]
    [Tooltip("The Supabase component (owns AuthFlowController).")]
    public Supabase supabase;
    [Tooltip("Optional panel to show when Back is pressed (e.g. the existing sign-in popup).")]
    public GameObject returnPanel;

    [Header("Fields")]
    public TMP_InputField emailInput;
    public TMP_InputField codeInput;
    [Tooltip("Optional group holding the code field and its buttons; shown after a code has been sent.")]
    public GameObject codeEntryGroup;

    [Header("Buttons")]
    public Button sendCodeButton;
    public Button pasteCodeButton;
    public Button verifyCodeButton;
    public Button resendCodeButton;
    public Button backButton;
    [Tooltip("Optional label on the Resend button, used to show the cooldown.")]
    public TMP_Text resendButtonLabel;

    [Header("Feedback")]
    public TMP_Text statusText;
    [Tooltip("Optional object shown while a request is running.")]
    public GameObject busyIndicator;

    private bool isBusy;
    private bool codeWasSent;
    private float cooldownEndTime;
    private int lastShownCooldownSeconds = -1;

    private AuthFlowController AuthFlow => supabase != null ? supabase.AuthFlow : null;
    private bool IsCoolingDown => Time.unscaledTime < cooldownEndTime;

    private void Awake()
    {
        AddListener(sendCodeButton, OnSendCodeButton);
        AddListener(resendCodeButton, OnSendCodeButton);
        AddListener(pasteCodeButton, OnPasteCodeButton);
        AddListener(verifyCodeButton, OnVerifyCodeButton);
        AddListener(backButton, OnBackButton);
    }

    private void OnEnable()
    {
        if (AuthFlow == null)
        {
            Debug.LogError("❌ EmailCodeLoginUI: assign the Supabase reference.");
            return;
        }

        if (emailInput != null && string.IsNullOrEmpty(emailInput.text) && !string.IsNullOrEmpty(AuthFlow.PendingSignInEmail))
            emailInput.text = AuthFlow.PendingSignInEmail;
        if (codeInput != null)
            codeInput.text = string.Empty;
        if (codeEntryGroup != null)
            codeEntryGroup.SetActive(codeWasSent);
        ShowStatus(null);
        RefreshButtons();
    }

    private void Update()
    {
        int remainingSeconds = IsCoolingDown ? Mathf.CeilToInt(cooldownEndTime - Time.unscaledTime) : 0;
        if (remainingSeconds != lastShownCooldownSeconds)
        {
            lastShownCooldownSeconds = remainingSeconds;
            RefreshButtons();
        }
    }

    /// <summary>Button: request (or re-request) a sign-in code for the entered email.</summary>
    public async void OnSendCodeButton()
    {
        if (isBusy || IsCoolingDown || AuthFlow == null)
            return;

        SetBusy(true);
        ShowStatus(SendingMessage);
        try
        {
            AuthResult result = await AuthFlow.SendEmailCodeAsync(ReadEmail());
            if (result.Success)
            {
                codeWasSent = true;
                if (codeEntryGroup != null)
                    codeEntryGroup.SetActive(true);
                StartCooldown(0);
            }
            else if (result.Error == AuthErrorKind.RateLimited)
            {
                StartCooldown(result.RetryAfterSeconds);
            }
            ShowStatus(result.Message);
        }
        finally { SetBusy(false); }
    }

    /// <summary>Button: paste the code from the clipboard using GAAPP's cross-platform clipboard.</summary>
    public void OnPasteCodeButton()
    {
        if (isBusy || codeInput == null)
            return;

        UniversalClipboard.Paste(OnClipboardText);
    }

    /// <summary>Button: verify the entered code and sign in to the linked GAAPP account.</summary>
    public async void OnVerifyCodeButton()
    {
        if (isBusy || AuthFlow == null)
            return;
        if (!codeWasSent)
        {
            ShowStatus(EnterEmailFirstMessage);
            return;
        }

        string code = codeInput != null ? ExtractDigits(codeInput.text) : string.Empty;
        SetBusy(true);
        ShowStatus(VerifyingMessage);
        try
        {
            AuthResult result = await AuthFlow.VerifyEmailCodeAsync(ReadEmail(), code);
            if (result.Success)
            {
                ResetScreen();
                gameObject.SetActive(false);
                return;
            }

            if (result.Error == AuthErrorKind.RateLimited)
                StartCooldown(result.RetryAfterSeconds);
            ShowStatus(result.Message);
        }
        finally { SetBusy(false); }
    }

    /// <summary>Button: leave the email-code screen and return to the previous panel.</summary>
    public void OnBackButton()
    {
        if (isBusy)
            return;

        ResetScreen();
        if (returnPanel != null)
            returnPanel.SetActive(true);
        gameObject.SetActive(false);
    }

    private void OnClipboardText(string text)
    {
        string digits = ExtractDigits(text);
        if (string.IsNullOrEmpty(digits))
        {
            ShowStatus(ClipboardEmptyMessage);
            return;
        }

        codeInput.text = digits;
        ShowStatus(null);
    }

    private void StartCooldown(int serverRetryAfterSeconds)
    {
        float seconds = Mathf.Max(ResendCooldownSeconds, serverRetryAfterSeconds);
        cooldownEndTime = Time.unscaledTime + seconds;
        lastShownCooldownSeconds = -1;
        RefreshButtons();
    }

    private void ResetScreen()
    {
        codeWasSent = false;
        if (codeInput != null)
            codeInput.text = string.Empty;
        if (codeEntryGroup != null)
            codeEntryGroup.SetActive(false);
        ShowStatus(null);
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;
        if (busyIndicator != null)
            busyIndicator.SetActive(busy);
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        bool canSend = !isBusy && !IsCoolingDown;
        SetInteractable(sendCodeButton, canSend);
        SetInteractable(resendCodeButton, canSend && codeWasSent);
        SetInteractable(pasteCodeButton, !isBusy);
        SetInteractable(verifyCodeButton, !isBusy && codeWasSent);
        SetInteractable(backButton, !isBusy);

        if (resendButtonLabel != null)
            resendButtonLabel.text = IsCoolingDown
                ? string.Format(ResendCooldownLabelFormat, Mathf.CeilToInt(cooldownEndTime - Time.unscaledTime))
                : ResendLabel;
    }

    private string ReadEmail() => emailInput != null ? emailInput.text.Trim() : string.Empty;

    private void ShowStatus(string message)
    {
        if (statusText != null)
            statusText.text = message ?? string.Empty;
    }

    private static string ExtractDigits(string text)
    {
        if (string.IsNullOrEmpty(text))
            return string.Empty;

        var digits = new StringBuilder(text.Length);
        foreach (char character in text)
        {
            if (char.IsDigit(character))
                digits.Append(character);
        }
        return digits.ToString();
    }

    private static void SetInteractable(Button button, bool interactable)
    {
        if (button != null)
            button.interactable = interactable;
    }

    private static void AddListener(Button button, UnityEngine.Events.UnityAction action)
    {
        if (button != null)
            button.onClick.AddListener(action);
    }
}
