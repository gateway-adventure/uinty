using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Delete Account" popup: explains that deletion is permanent, requires a second explicit
/// confirmation tap, shows progress, blocks duplicate submissions and displays safe errors.
/// Deletion itself runs through <see cref="UserManager.DeleteAccountAsync"/> (server-side function).
/// </summary>
public class DeleteAccountPopUp : MonoBehaviour
{
    private const string InitialWarningText =
        "Deleting your account is permanent and cannot be undone.\n\n" +
        "Your profile, profile picture and sign-in will be removed. Adventures you created are kept.";
    private const string SecondConfirmationText =
        "Are you absolutely sure?\n\nTap \"Delete Forever\" to permanently delete your account.";
    private const string DeletingText = "Deleting your account…";
    private const string FailurePrefixText = "Your account was not deleted.\n\n";
    private const string DeleteLabel = "Delete";
    private const string ConfirmDeleteLabel = "Delete Forever";
    private const string DeletingLabel = "Deleting…";

    [Header("References")]
    public UserManager userManager;
    public TMP_Text warningText;
    public Button deleteButton;
    public TMP_Text deleteButtonLabel;
    public Button cancelButton;
    public GameObject busyIndicator;

    private bool isConfirmationArmed;
    private bool isDeleting;

    private void OnEnable() => ResetToInitialState();

    /// <summary>Delete button: the first tap arms the confirmation, the second tap deletes the account.</summary>
    public async void OnDeleteButton()
    {
        if (isDeleting)
            return;

        if (!isConfirmationArmed)
        {
            isConfirmationArmed = true;
            SetTexts(SecondConfirmationText, ConfirmDeleteLabel);
            return;
        }

        SetBusy(true);
        AuthResult result = await userManager.DeleteAccountAsync();
        SetBusy(false);

        if (result.Success)
        {
            if (userManager.notificationManager != null)
                userManager.notificationManager.String(result.Message);
            gameObject.SetActive(false);
            return;
        }

        isConfirmationArmed = false;
        SetTexts(FailurePrefixText + result.Message, DeleteLabel);
    }

    /// <summary>Cancel button: closes the popup unless a deletion is in progress.</summary>
    public void OnCancelButton()
    {
        if (!isDeleting)
            gameObject.SetActive(false);
    }

    private void ResetToInitialState()
    {
        isConfirmationArmed = false;
        SetBusy(false);
        SetTexts(InitialWarningText, DeleteLabel);
    }

    private void SetBusy(bool busy)
    {
        isDeleting = busy;
        if (deleteButton != null)
            deleteButton.interactable = !busy;
        if (cancelButton != null)
            cancelButton.interactable = !busy;
        if (busyIndicator != null)
            busyIndicator.SetActive(busy);
        if (busy)
            SetTexts(DeletingText, DeletingLabel);
    }

    private void SetTexts(string warning, string buttonLabel)
    {
        if (warningText != null)
            warningText.text = warning;
        if (deleteButtonLabel != null)
            deleteButtonLabel.text = buttonLabel;
    }
}
