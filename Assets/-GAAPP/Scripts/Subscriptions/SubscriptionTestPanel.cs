using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Minimal Stripe (TEST MODE) subscription panel: Upgrade button, Manage button and a status label.
/// Unity never grants Premium — it only opens Stripe pages and displays the status the webhook wrote.
/// Buttons are wired in code, so no OnClick setup is needed in the Inspector.
/// </summary>
public class SubscriptionTestPanel : MonoBehaviour
{
    private const string StatusPrefix = "Subscription: ";
    private const string LoadingText = "Loading...";
    private const string SignedOutText = "Sign in to subscribe";
    private const string OpeningCheckoutText = "Opening checkout...";
    private const string OpeningPortalText = "Opening portal...";
    private const string LabelFree = "Free";
    private const string LabelPremium = "Premium";
    private const string LabelPastDue = "Payment Past Due";
    private const string LabelCanceled = "Canceled";

    private const string StripeStatusActive = "active";
    private const string StripeStatusTrialing = "trialing";
    private const string StripeStatusPastDue = "past_due";
    private const string StripeStatusCanceled = "canceled";
    private const string StripeStatusUnpaid = "unpaid";
    private const string StripeStatusIncompleteExpired = "incomplete_expired";

    [Header("References")]
    public Supabase supabase;
    public PageManager pageManager;

    [Header("UI")]
    public Button upgradeButton;
    public Button manageButton;
    public TMP_Text statusText;

    private bool isBusy;

    private void OnEnable()
    {
        if (upgradeButton != null) upgradeButton.onClick.AddListener(OnUpgradeButton);
        if (manageButton != null) manageButton.onClick.AddListener(OnManageButton);
        if (supabase != null) supabase.AuthFlow.StateChanged += OnAuthStateChanged;
        RefreshStatus();
    }

    private void OnDisable()
    {
        if (upgradeButton != null) upgradeButton.onClick.RemoveListener(OnUpgradeButton);
        if (manageButton != null) manageButton.onClick.RemoveListener(OnManageButton);
        if (supabase != null) supabase.AuthFlow.StateChanged -= OnAuthStateChanged;
    }

    /// <summary>Refreshes when the user returns from Stripe Checkout / Portal in another tab.</summary>
    private void OnApplicationFocus(bool hasFocus)
    {
        if (hasFocus && isActiveAndEnabled)
            RefreshStatus();
    }

    private void OnAuthStateChanged(AuthFlowState state, string message)
    {
        if (state == AuthFlowState.SignedIn || state == AuthFlowState.SignedOut)
            RefreshStatus();
    }

    /// <summary>Button: opens Stripe Checkout for the Premium test price.</summary>
    public async void OnUpgradeButton()
    {
        if (isBusy || !IsSignedIn()) return;

        SetBusy(true, OpeningCheckoutText);
        var result = await supabase.Subscription_CreateCheckout_Async();
        SetBusy(false, null);
        OpenOrShowError(result);
    }

    /// <summary>Button: opens the Stripe Customer Portal.</summary>
    public async void OnManageButton()
    {
        if (isBusy || !IsSignedIn()) return;

        SetBusy(true, OpeningPortalText);
        var result = await supabase.Subscription_CreatePortal_Async();
        SetBusy(false, null);
        OpenOrShowError(result);
    }

    /// <summary>Reloads the subscription status from Supabase and updates the label.</summary>
    public async void RefreshStatus()
    {
        if (supabase == null || isBusy) return;
        if (!IsSignedIn()) return;

        SetStatus(LoadingText);
        var result = await supabase.Subscription_GetStatus_Async();
        SetStatus(result.Success ? ToLabel(result.Status) : result.ErrorMessage);
    }

    private void OpenOrShowError(Supabase.StripeBillingResult result)
    {
        if (result.Success && !string.IsNullOrEmpty(result.Url))
        {
            if (pageManager != null) pageManager.OpenURL(result.Url);
            else Application.OpenURL(result.Url);
            RefreshStatus();
        }
        else
        {
            SetStatus(result.ErrorMessage);
        }
    }

    private bool IsSignedIn()
    {
        bool signedIn = supabase != null && supabase.Auth.IsAuthenticated;
        if (!signedIn) SetStatus(SignedOutText);
        return signedIn;
    }

    private static string ToLabel(string stripeStatus)
    {
        switch (stripeStatus)
        {
            case StripeStatusActive:
            case StripeStatusTrialing:
                return LabelPremium;
            case StripeStatusPastDue:
                return LabelPastDue;
            case StripeStatusCanceled:
            case StripeStatusUnpaid:
            case StripeStatusIncompleteExpired:
                return LabelCanceled;
            default:
                return LabelFree;
        }
    }

    private void SetBusy(bool busy, string message)
    {
        isBusy = busy;
        if (upgradeButton != null) upgradeButton.interactable = !busy;
        if (manageButton != null) manageButton.interactable = !busy;
        if (message != null) SetStatus(message);
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = StatusPrefix + message;
    }
}
