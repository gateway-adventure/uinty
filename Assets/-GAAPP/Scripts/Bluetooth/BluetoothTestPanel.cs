using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Dev Page panel for Bluetooth tests: init, host, scan, connect, send a bool, send an adventure, disconnect.
/// Discovered hosts are listed as clones of deviceButtonTemplate; clicking one connects to it.
/// </summary>
public class BluetoothTestPanel : MonoBehaviour
{
    private const string StatusPrefix = "Status: ";
    private const string SessionCodePrefix = "Session: ";
    private const string NoSessionCodeText = "Session: -";
    private const string NothingReceivedText = "Received: -";
    private const string ReceivedTimeFormat = "HH:mm:ss";
    private const string HardwareUnavailableSuffix = " (Editor loopback)";
    private const string AdventurePrefix = "Adventure: ";
    private const string NoAdventuresText = "Adventure: (none on this device)";
    private const string TransferStatusPrefix = "Transfer: ";
    private const string TransferIdleText = TransferStatusPrefix + "-";
    private const float PercentMultiplier = 100f;

    [Header("References")]
    public BluetoothSessionManager sessionManager;
    public TMP_Text statusText;
    public TMP_Text sessionCodeText;
    public TMP_Text receivedValueText;
    public Transform deviceListContainer;
    [Tooltip("Inactive button cloned once per discovered device.")]
    public Button deviceButtonTemplate;
    public Toggle sendValueToggle;

    [Header("Adventure Transfer")]
    public BluetoothFileTransfer fileTransfer;
    public BluetoothAdventureShare adventureShare;
    public Local local;
    public TMP_Text selectedAdventureText;
    public TMP_Text transferStatusText;

    private readonly List<Button> spawnedDeviceButtons = new List<Button>();
    private string lastErrorMessage;
    private int selectedAdventureIndex;

    private void OnEnable()
    {
        if (deviceButtonTemplate != null) deviceButtonTemplate.gameObject.SetActive(false);
        if (receivedValueText != null) receivedValueText.text = NothingReceivedText;
        if (transferStatusText != null) transferStatusText.text = TransferIdleText;
        RefreshSelectedAdventure();
        if (fileTransfer != null)
        {
            fileTransfer.ProgressChanged += HandleTransferProgress;
            fileTransfer.TransferFinished += HandleTransferFinished;
        }
        if (adventureShare != null) adventureShare.StatusChanged += ShowTransferStatus;
        if (sessionManager == null)
        {
            Debug.LogWarning("BluetoothTestPanel: sessionManager is not assigned.");
            return;
        }
        sessionManager.StateChanged += HandleStateChanged;
        sessionManager.PeerDiscovered += HandlePeerDiscovered;
        sessionManager.PeerConnected += HandlePeerChanged;
        sessionManager.PeerDisconnected += HandlePeerChanged;
        sessionManager.BoolReceived += HandleBoolReceived;
        sessionManager.ErrorRaised += HandleError;
        RefreshStatus();
    }

    private void OnDisable()
    {
        if (fileTransfer != null)
        {
            fileTransfer.ProgressChanged -= HandleTransferProgress;
            fileTransfer.TransferFinished -= HandleTransferFinished;
        }
        if (adventureShare != null) adventureShare.StatusChanged -= ShowTransferStatus;
        if (sessionManager == null) return;
        sessionManager.StateChanged -= HandleStateChanged;
        sessionManager.PeerDiscovered -= HandlePeerDiscovered;
        sessionManager.PeerConnected -= HandlePeerChanged;
        sessionManager.PeerDisconnected -= HandlePeerChanged;
        sessionManager.BoolReceived -= HandleBoolReceived;
        sessionManager.ErrorRaised -= HandleError;
    }

    /// <summary>Button: selects the next adventure on this device to send.</summary>
    public void OnNextAdventureClicked()
    {
        int adventureCount = local != null && local.AdventuresJson != null ? local.AdventuresJson.Count : 0;
        if (adventureCount > 0) selectedAdventureIndex = (selectedAdventureIndex + 1) % adventureCount;
        RefreshSelectedAdventure();
    }

    /// <summary>Button: exports the selected adventure and sends it to the connected device.</summary>
    public void OnSendAdventureClicked()
    {
        AdventuresTableData adventure = GetSelectedAdventure();
        if (adventureShare == null)
        {
            ShowTransferStatus("Adventure sharing is not set up.");
            return;
        }
        if (adventure == null)
        {
            ShowTransferStatus("No adventure selected.");
            return;
        }
        adventureShare.SendAdventure(adventure.ID);
    }

    /// <summary>Button: requests permissions and initializes Bluetooth.</summary>
    public void OnInitializeClicked()
    {
        lastErrorMessage = null;
        sessionManager?.InitializeBluetooth();
    }

    /// <summary>Button: starts hosting and shows the session code.</summary>
    public void OnHostClicked()
    {
        lastErrorMessage = null;
        sessionManager?.StartHosting();
        RefreshStatus();
    }

    /// <summary>Button: clears the device list and scans for hosts.</summary>
    public void OnScanClicked()
    {
        lastErrorMessage = null;
        ClearDeviceList();
        sessionManager?.StartScanning();
    }

    /// <summary>Button: sends the toggle's current value to the connected peer(s).</summary>
    public void OnSendClicked()
    {
        if (sessionManager == null || sendValueToggle == null) return;
        sessionManager.SendBool(sendValueToggle.isOn);
    }

    /// <summary>Button: disconnects everything and stops hosting/scanning.</summary>
    public void OnDisconnectClicked()
    {
        sessionManager?.DisconnectAll();
        ClearDeviceList();
        RefreshStatus();
    }

    private void HandleStateChanged(BluetoothSessionManager.SessionState state)
    {
        RefreshStatus();
    }

    private void HandlePeerChanged(BluetoothPeer peer)
    {
        RefreshStatus();
    }

    private void HandlePeerDiscovered(BluetoothPeer peer)
    {
        if (deviceButtonTemplate == null || deviceListContainer == null) return;
        Button deviceButton = Instantiate(deviceButtonTemplate, deviceListContainer);
        deviceButton.name = peer.DisplayName;
        deviceButton.gameObject.SetActive(true);
        TMP_Text label = deviceButton.GetComponentInChildren<TMP_Text>(true);
        if (label != null) label.text = $"{peer.DisplayName} ({peer.Rssi} dBm)";
        deviceButton.onClick.RemoveAllListeners();
        deviceButton.onClick.AddListener(() => sessionManager.ConnectToPeer(peer));
        spawnedDeviceButtons.Add(deviceButton);
    }

    private void HandleBoolReceived(string senderName, bool value)
    {
        if (receivedValueText == null) return;
        receivedValueText.text = $"Received: {value} from {senderName} at {DateTime.Now.ToString(ReceivedTimeFormat)}";
    }

    private void HandleError(string message)
    {
        lastErrorMessage = message;
        RefreshStatus();
    }

    private void RefreshStatus()
    {
        if (sessionManager == null) return;
        if (statusText != null)
        {
            string status = StatusPrefix + sessionManager.State;
            if (sessionManager.ConnectedPeers.Count > 0) status += $" ({sessionManager.ConnectedPeers.Count} peer)";
            if (!sessionManager.IsHardwareSupported && sessionManager.useEditorLoopback && Application.isEditor) status += HardwareUnavailableSuffix;
            if (!string.IsNullOrEmpty(lastErrorMessage)) status += $"\n{lastErrorMessage}";
            statusText.text = status;
        }
        if (sessionCodeText != null)
        {
            sessionCodeText.text = string.IsNullOrEmpty(sessionManager.SessionCode)
                ? NoSessionCodeText
                : SessionCodePrefix + BluetoothConstants.DeviceNamePrefix + sessionManager.SessionCode;
        }
    }

    private void ClearDeviceList()
    {
        foreach (Button deviceButton in spawnedDeviceButtons)
        {
            if (deviceButton != null) Destroy(deviceButton.gameObject);
        }
        spawnedDeviceButtons.Clear();
    }

    private AdventuresTableData GetSelectedAdventure()
    {
        if (local == null || local.AdventuresJson == null || local.AdventuresJson.Count == 0) return null;
        selectedAdventureIndex = Mathf.Clamp(selectedAdventureIndex, 0, local.AdventuresJson.Count - 1);
        return local.AdventuresJson[selectedAdventureIndex];
    }

    private void RefreshSelectedAdventure()
    {
        if (selectedAdventureText == null) return;
        AdventuresTableData adventure = GetSelectedAdventure();
        selectedAdventureText.text = adventure == null ? NoAdventuresText : AdventurePrefix + adventure.Name;
    }

    private void HandleTransferProgress(BluetoothFileTransfer.TransferDirection direction, string fileName, long bytesDone, long totalBytes)
    {
        string verb = direction == BluetoothFileTransfer.TransferDirection.Sending ? "Sending" : "Receiving";
        float percent = totalBytes > 0 ? bytesDone * PercentMultiplier / totalBytes : 0f;
        ShowTransferStatus($"{verb} '{fileName}': {percent:0}% ({BluetoothFileTransfer.FormatKilobytes(bytesDone)} / {BluetoothFileTransfer.FormatKilobytes(totalBytes)})");
    }

    private void HandleTransferFinished(BluetoothFileTransfer.TransferDirection direction, string fileName, bool isSuccess, string message)
    {
        // A successful receive is followed by the import result from BluetoothAdventureShare.
        if (isSuccess && direction == BluetoothFileTransfer.TransferDirection.Receiving) return;
        string verb = direction == BluetoothFileTransfer.TransferDirection.Sending ? "Send" : "Receive";
        ShowTransferStatus($"{verb} '{fileName}' {(isSuccess ? "succeeded" : "failed")}: {message}");
        if (direction == BluetoothFileTransfer.TransferDirection.Receiving) RefreshSelectedAdventure();
    }

    private void ShowTransferStatus(string message)
    {
        if (transferStatusText != null) transferStatusText.text = TransferStatusPrefix + message;
        RefreshSelectedAdventure();
    }
}
