using TMPro;
using UnityEngine;

/// <summary>
/// Connects the existing sign-in / sign-up popup UI to <see cref="AuthFlowController"/>.
/// Assign the input fields and wire the button OnClick events to the public methods below.
/// Passwords are never logged and are cleared from the field after each attempt.
/// </summary>
public class AuthUIController : MonoBehaviour
{
    private const int MinimumPasswordLength = 8;
    private const string PasswordTooShortMessage = "Password must be at least 8 characters.";
    private const string PasswordsDoNotMatchMessage = "Passwords do not match.";

    [Header("References")]
    [Tooltip("The Supabase component (the auth components are created on the same GameObject).")]
    public Supabase supabase;

    [Header("Fields")]
    public TMP_InputField emailInput;
    public TMP_InputField passwordInput;
    [Tooltip("Optional. When assigned, sign-up requires both passwords to match.")]
    public TMP_InputField confirmPasswordInput;

    [Header("Feedback")]
    [Tooltip("Status / error line (email verification, invalid password, ...).")]
    public TMP_Text statusText;
    [Tooltip("Optional object shown while a request is running.")]
    public GameObject busyIndicator;
    [Tooltip("Optional panel shown while waiting for email verification (e.g. with a Resend button).")]
    public GameObject verifyEmailPanel;

    private bool isBusy;

    private AuthFlowController AuthFlow => supabase != null ? supabase.AuthFlow : null;

    private void OnEnable()
    {
        if (AuthFlow == null)
        {
            Debug.LogError("❌ AuthUIController: assign the Supabase reference.");
            return;
        }

        AuthFlow.StateChanged += OnAuthStateChanged;
        if (emailInput != null && string.IsNullOrEmpty(emailInput.text) && !string.IsNullOrEmpty(AuthFlow.PendingSignInEmail))
            emailInput.text = AuthFlow.PendingSignInEmail;
        OnAuthStateChanged(AuthFlow.State, AuthFlow.StatusMessage);
    }

    private void OnDisable()
    {
        if (AuthFlow != null)
            AuthFlow.StateChanged -= OnAuthStateChanged;
    }

    /// <summary>Button: sign in with email and password.</summary>
    public async void OnSignInButton()
    {
        if (isBusy || AuthFlow == null)
            return;

        string password = ReadAndClearPassword();
        SetBusy(true);
        try { await AuthFlow.SignInWithEmailAsync(ReadEmail(), password); }
        finally { SetBusy(false); }
    }

    /// <summary>Button: register with email and password (sends a verification email).</summary>
    public async void OnSignUpButton()
    {
        if (isBusy || AuthFlow == null)
            return;

        string password = passwordInput != null ? passwordInput.text : string.Empty;
        string confirmation = confirmPasswordInput != null ? confirmPasswordInput.text : password;
        ClearPasswordFields();

        if (password.Length < MinimumPasswordLength)
        {
            ShowStatus(PasswordTooShortMessage);
            return;
        }
        if (password != confirmation)
        {
            ShowStatus(PasswordsDoNotMatchMessage);
            return;
        }

        SetBusy(true);
        try { await AuthFlow.SignUpWithEmailAsync(ReadEmail(), password); }
        finally { SetBusy(false); }
    }

    /// <summary>Button: sign in with Google (Supabase OAuth).</summary>
    public async void OnGoogleButton()
    {
        if (isBusy || AuthFlow == null)
            return;

        SetBusy(true);
        try { await AuthFlow.SignInWithGoogleAsync(); }
        finally { SetBusy(false); }
    }

    /// <summary>Button: resend the verification email.</summary>
    public async void OnResendVerificationButton()
    {
        if (isBusy || AuthFlow == null)
            return;

        SetBusy(true);
        try { await AuthFlow.ResendVerificationAsync(ReadEmail()); }
        finally { SetBusy(false); }
    }

    /// <summary>Button: cancel a pending Google sign-in.</summary>
    public void OnCancelGoogleButton()
    {
        if (supabase != null)
            supabase.Auth.CancelPendingOAuth();
        ShowStatus(AuthErrorMessages.For(AuthErrorKind.OAuthCancelled));
    }

    /// <summary>Button: log out (same behaviour as the existing profile Sign Out button).</summary>
    public void OnSignOutButton()
    {
        if (supabase != null && supabase.userManager != null)
            supabase.userManager.SignOut();
    }

    private void OnAuthStateChanged(AuthFlowState state, string message)
    {
        ShowStatus(message);
        if (verifyEmailPanel != null)
            verifyEmailPanel.SetActive(state == AuthFlowState.NeedsEmailVerification);
    }

    private string ReadEmail() => emailInput != null ? emailInput.text.Trim() : string.Empty;

    private string ReadAndClearPassword()
    {
        string password = passwordInput != null ? passwordInput.text : string.Empty;
        ClearPasswordFields();
        return password;
    }

    private void ClearPasswordFields()
    {
        if (passwordInput != null) passwordInput.text = string.Empty;
        if (confirmPasswordInput != null) confirmPasswordInput.text = string.Empty;
    }

    private void SetBusy(bool busy)
    {
        isBusy = busy;
        if (busyIndicator != null)
            busyIndicator.SetActive(busy);
    }

    private void ShowStatus(string message)
    {
        if (statusText != null)
            statusText.text = message ?? string.Empty;
    }
}
