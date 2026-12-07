using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

public class ScannerTestScript : MonoBehaviour
{
	public GameObject ScannedItemPrefab;
	public RectTransform ScannedItemsContent;
	public Text NameSortLabel;
	public Text AddressSortLabel;
	public Text SignalSortLabel;

	private enum SortMode
	{
		Name,
		Address,
		Signal
	}

	public float ItemHeight = 180f;

	private float _timeout;
	private float _startScanTimeout = 10f;
	private float _startScanDelay = 0.5f;
	private bool _startScan = true;
	private Dictionary<string, ScannedItemScript> _scannedItems;
	private RectTransform _content;
	private SortMode _sortMode = SortMode.Name;
	private bool _sortAscending = true;

	public void OnStopScanning()
	{
		BluetoothLEHardwareInterface.Log ("**************** stopping");
		BluetoothLEHardwareInterface.StopScan ();
	}

	public void OnSortByName()
	{
		SetSortMode (SortMode.Name);
	}

	public void OnSortByAddress()
	{
		SetSortMode (SortMode.Address);
	}

	public void OnSortBySignal()
	{
		SetSortMode (SortMode.Signal);
	}

	// Use this for initialization
	void Start ()
	{
		BluetoothLEHardwareInterface.Log ("Start");
		_scannedItems = new Dictionary<string, ScannedItemScript> ();
		CacheBakedUiReferences ();
		UpdateSortButtonLabels ();

		BluetoothLEHardwareInterface.Initialize (true, false, () => {

			_timeout = _startScanDelay;
		},
		(error) => {

			BluetoothLEHardwareInterface.Log ("Error: " + error);

			if (error.Contains ("Bluetooth LE Not Enabled"))
				BluetoothLEHardwareInterface.BluetoothEnable (true);
		});
	}

	// Update is called once per frame
	void Update ()
	{
		if (_timeout > 0f)
		{
			_timeout -= Time.deltaTime;
			if (_timeout <= 0f)
			{
				if (_startScan)
				{
					_startScan = false;
					_timeout = _startScanTimeout;

					BluetoothLEHardwareInterface.ScanForPeripheralsWithServices (null, null, (address, name, rssi, bytes) => {

						BluetoothLEHardwareInterface.Log ("item scanned: " + address);
						if (_scannedItems.ContainsKey (address))
						{
							var scannedItem = _scannedItems[address];
							scannedItem.TextRSSIValue.text = rssi.ToString ();
							BluetoothLEHardwareInterface.Log ("already in list " + rssi.ToString ());
							SortScannedItems ();
						}
						else
						{
							BluetoothLEHardwareInterface.Log ("item new: " + address);
							var newItem = Instantiate (ScannedItemPrefab);
							if (newItem != null)
							{
								BluetoothLEHardwareInterface.Log ("item created: " + address);
								newItem.transform.SetParent (_content != null ? (Transform)_content : transform, false);
								ConfigureScannedItemLayout (newItem);

								var scannedItem = newItem.GetComponent<ScannedItemScript> ();
								if (scannedItem != null)
								{
									BluetoothLEHardwareInterface.Log ("item set: " + address);
									scannedItem.TextAddressValue.text = address;
									scannedItem.TextNameValue.text = name;
									scannedItem.TextRSSIValue.text = rssi.ToString ();

									_scannedItems[address] = scannedItem;
									SortScannedItems ();
								}
							}
						}
					}, true);
				}
				else
				{
					BluetoothLEHardwareInterface.StopScan ();
					_startScan = true;
					_timeout = _startScanDelay;
				}
			}
		}
	}

	private void CacheBakedUiReferences ()
	{
		_content = ScannedItemsContent;
		if (_content == null)
		{
			var content = transform.Find ("Viewport/Content");
			if (content != null)
				_content = content as RectTransform;
		}
	}

	private void SetSortMode (SortMode sortMode)
	{
		if (_sortMode == sortMode)
			_sortAscending = !_sortAscending;
		else
		{
			_sortMode = sortMode;
			_sortAscending = sortMode != SortMode.Signal;
		}

		UpdateSortButtonLabels ();
		SortScannedItems ();
	}

	private void UpdateSortButtonLabels ()
	{
		SetSortButtonLabel (NameSortLabel, "Name", SortMode.Name);
		SetSortButtonLabel (AddressSortLabel, "Addr", SortMode.Address);
		SetSortButtonLabel (SignalSortLabel, "Signal", SortMode.Signal);
	}

	private void SetSortButtonLabel (Text text, string label, SortMode sortMode)
	{
		if (text == null)
			return;

		if (_sortMode == sortMode)
			text.text = label + (_sortAscending ? " ^" : " v");
		else
			text.text = label;
	}

	private void SortScannedItems ()
	{
		if (_content == null || _scannedItems == null || _scannedItems.Count <= 1)
			return;

		var items = new List<ScannedItemScript> (_scannedItems.Values);
		items.Sort (CompareScannedItems);

		for (var index = 0; index < items.Count; index++)
			items[index].transform.SetSiblingIndex (index);
	}

	private int CompareScannedItems (ScannedItemScript left, ScannedItemScript right)
	{
		var comparison = 0;
		switch (_sortMode)
		{
		case SortMode.Address:
			comparison = string.Compare (GetTextValue (left.TextAddressValue), GetTextValue (right.TextAddressValue), true);
			break;
		case SortMode.Signal:
			comparison = GetRssiValue (left).CompareTo (GetRssiValue (right));
			break;
		default:
			comparison = string.Compare (GetTextValue (left.TextNameValue), GetTextValue (right.TextNameValue), true);
			if (comparison == 0)
				comparison = string.Compare (GetTextValue (left.TextAddressValue), GetTextValue (right.TextAddressValue), true);
			break;
		}

		return _sortAscending ? comparison : -comparison;
	}

	private string GetTextValue (Text text)
	{
		return text != null ? text.text : string.Empty;
	}

	private int GetRssiValue (ScannedItemScript item)
	{
		var rssiText = GetTextValue (item.TextRSSIValue);
		var rssi = 0;
		int.TryParse (rssiText, out rssi);
		return rssi;
	}

	private void ConfigureScannedItemLayout (GameObject item)
	{
		var itemRect = item.transform as RectTransform;
		if (itemRect != null)
		{
			itemRect.anchorMin = new Vector2 (0f, 1f);
			itemRect.anchorMax = new Vector2 (1f, 1f);
			itemRect.pivot = new Vector2 (0.5f, 1f);
			itemRect.sizeDelta = new Vector2 (0f, ItemHeight);
		}

		ConfigureScannedItemColumns (item.transform);

		var layoutElement = item.GetComponent<LayoutElement> ();
		if (layoutElement == null)
			layoutElement = item.AddComponent<LayoutElement> ();
		layoutElement.minHeight = ItemHeight;
		layoutElement.preferredHeight = ItemHeight;
		layoutElement.flexibleHeight = 0f;

		foreach (var text in item.GetComponentsInChildren<Text> ())
		{
			text.resizeTextForBestFit = true;
			text.resizeTextMinSize = 12;
			text.resizeTextMaxSize = 30;
		}
	}

	private void ConfigureScannedItemColumns (Transform item)
	{
		ConfigureTextRect (item, "TextNameLabel", 0f, 0.32f, 0.666f, 1f, new Vector2 (12f, 2f), new Vector2 (-6f, -2f));
		ConfigureTextRect (item, "TextNameValue", 0.32f, 1f, 0.666f, 1f, new Vector2 (6f, 2f), new Vector2 (-12f, -2f));
		ConfigureTextRect (item, "TextAddressLabel", 0f, 0.32f, 0.333f, 0.666f, new Vector2 (12f, 2f), new Vector2 (-6f, -2f));
		ConfigureTextRect (item, "TextAddressValue", 0.32f, 1f, 0.333f, 0.666f, new Vector2 (6f, 2f), new Vector2 (-12f, -2f));
		ConfigureTextRect (item, "TextRSSILabel", 0f, 0.32f, 0f, 0.333f, new Vector2 (12f, 2f), new Vector2 (-6f, -2f));
		ConfigureTextRect (item, "TextRSSIValue", 0.32f, 1f, 0f, 0.333f, new Vector2 (6f, 2f), new Vector2 (-12f, -2f));
	}

	private void ConfigureTextRect (Transform parent, string childName, float xMin, float xMax, float yMin, float yMax, Vector2 offsetMin, Vector2 offsetMax)
	{
		var child = parent.Find (childName);
		if (child == null)
			return;

		var rect = child as RectTransform;
		if (rect == null)
			return;

		rect.anchorMin = new Vector2 (xMin, yMin);
		rect.anchorMax = new Vector2 (xMax, yMax);
		rect.offsetMin = offsetMin;
		rect.offsetMax = offsetMax;
		rect.pivot = new Vector2 (0.5f, 0.5f);
	}
}
