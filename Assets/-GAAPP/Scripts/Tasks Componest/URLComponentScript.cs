using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class URLComponentScript : MonoBehaviour, InTaskComponent
{
    private const string DefaultTextCaption = "Default: Text";
    private const string DefaultQRCaption = "Default: QR";
    private const string SwapToQRCaption = "QR";
    private const string SwapToTextCaption = "Text";

    public Local localDataBase;
    public TaskComponentScript taskComponentScript;
    public PageManager pageManager;
    public GameObject URLG;
    public TMP_InputField URL_TMP;
    public GameObject editBar;
    public TMP_InputField ID_TMP;
    public string ID;
    public GameObject LabelG;
    public TMP_InputField Label_TMP;
    public GameObject Cover;

    [Header("QR Display")]
    public QRGenerator qrGenerator;
    public GameObject TextButtonG;               // Text/label view.
    public GameObject QRButtonG;                 // QR code view.
    public Image QR_Image;                       // Image that receives the generated QR sprite.
    public TMP_Text DefaultViewButtonLabel;      // Edit bar button caption ("Default: Text/QR").
    public GameObject SwapViewButtonG;           // Play-mode button that flips text <-> QR.
    public TMP_Text SwapViewButtonLabel;         // Caption of the play-mode swap button.

    /// <summary>Saved default view chosen by the author in edit mode.</summary>
    public bool DefaultShowAsQR;

    private bool isEditing;
    private bool isShowingQR;
    private string lastGeneratedQRUrl;

    /// <summary>Enters edit mode: shows editing tools, the label, and a QR preview if QR is the default.</summary>
    public void EditOn()
    {
        print("EditOn()  URLComponentScript ");
        isEditing = true;
        Cover.SetActive(false);
        editBar.SetActive(true);
        URLG.SetActive(true);
        SetActiveIfAssigned(SwapViewButtonG, false);
        ShowView(DefaultShowAsQR);
    }

    /// <summary>Leaves edit mode: hides editing tools and shows the default view with the swap button.</summary>
    public void EditOff()
    {
        print("EditOff()  URLComponentScript ");
        isEditing = false;
        Cover.SetActive(true);
        editBar.SetActive(false);
        URLG.SetActive(false);
        SetActiveIfAssigned(SwapViewButtonG, true);
        ShowView(DefaultShowAsQR);
    }

    /// <summary>Applies the loaded default view. Call after loading component data from JSON.</summary>
    public void InitializeDisplay(bool showAsQR)
    {
        DefaultShowAsQR = showAsQR;
        lastGeneratedQRUrl = null;
        UpdateDefaultViewCaption();
        ShowView(showAsQR);
    }

    /// <summary>Edit bar button callback: flips the default view and saves it.</summary>
    public void ToggleDefaultView()
    {
        DefaultShowAsQR = !DefaultShowAsQR;
        UpdateDefaultViewCaption();
        ShowView(DefaultShowAsQR);
        localDataBase.TC_URL_Push_DisplayMode(this);
    }

    /// <summary>Play-mode swap button callback: flips the current view without saving.</summary>
    public void SwapView()
    {
        ShowView(!isShowingQR);
    }

    /// <summary>Call when the URL text changes so the QR code stays in sync.</summary>
    public void RefreshQR()
    {
        lastGeneratedQRUrl = null;
        if (isShowingQR)
        {
            GenerateQRIfNeeded();
        }
    }

    public void UpdateURL()
    {
        localDataBase.TC_URL_Push_Label(this);
    }

    /// <summary>
    /// Opens the URL. Used by both the text view and the QR view.
    /// Gateway Adventure links (https://gatewayadventure.app/?...) are routed in-app through the
    /// DeepLinkManager, the same way scanned QR codes are; any other URL opens in a browser tab.
    /// </summary>
    public void OpenURL()
    {
        pageManager.OpenURLOrDeepLink(URL_TMP.text);
    }

    public void Delete()
    {
        localDataBase.TC_URL_Delete(ID);
        localDataBase.TC_URL_Delete_in_Task(ID);
    }

    /// <summary>Detaches this URL component from the active task without deleting its data.</summary>
    public void Remove()
    {
        localDataBase.TC_URL_Delete_in_Task(ID);
    }

    string InTaskComponent.GetID()
    {
        return ID;
    }

    private void ShowView(bool showQR)
    {
        isShowingQR = showQR;

        // In edit mode the label stays visible so it can still be edited while the QR preview shows.
        SetActiveIfAssigned(TextButtonG, isEditing || !showQR);
        SetActiveIfAssigned(QRButtonG, showQR);

        if (SwapViewButtonLabel != null)
        {
            SwapViewButtonLabel.text = showQR ? SwapToTextCaption : SwapToQRCaption;
        }

        if (showQR)
        {
            GenerateQRIfNeeded();
        }
    }

    private void UpdateDefaultViewCaption()
    {
        if (DefaultViewButtonLabel != null)
        {
            DefaultViewButtonLabel.text = DefaultShowAsQR ? DefaultQRCaption : DefaultTextCaption;
        }
    }

    private void GenerateQRIfNeeded()
    {
        if (qrGenerator == null || QR_Image == null || URL_TMP == null)
        {
            return;
        }

        string url = URL_TMP.text;
        if (string.IsNullOrWhiteSpace(url) || url == lastGeneratedQRUrl)
        {
            return;
        }

        qrGenerator.GenerateQRCodeImage(url, QR_Image);
        lastGeneratedQRUrl = url;
    }

    private static void SetActiveIfAssigned(GameObject target, bool isActive)
    {
        if (target != null)
        {
            target.SetActive(isActive);
        }
    }
}
