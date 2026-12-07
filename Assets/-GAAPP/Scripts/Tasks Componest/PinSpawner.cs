using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Spawns a new pin under the press position the moment a drag actually
/// begins, then forwards the rest of the gesture (drag/end) into the
/// spawned pin's own drag handlers. Spawning happens in OnBeginDrag (not
/// OnPointerDown) so that a plain click/tap with no movement never spawns a
/// pin at all -- Unity only calls OnBeginDrag once the pointer moves past its
/// drag threshold, which is exactly the "did the user actually drag?" check.
/// </summary>
public class PinSpawner : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const string EditingPrefsKey = "editing";

    public int maxCount = 0;
    public int usedCount = 0;
      public LayoutElement layoutElement ;


    /// <summary>
    /// Number of answer entries for this PinID whose lock is blank or has a matching key in Completed.
    /// </summary>
    public int unlockedCount = 0;

    /// <summary>
    /// Overlay that is shown (and blocks dragging via raycast) while the next pin of this type is locked.
    /// </summary>
    public GameObject lockIcon;

    private bool hasWarnedMissingLockIcon;

    /// <summary>
    /// True when outside edit mode, the unlocked pins are used up, but locked ones remain.
    /// </summary>
    public bool IsLocked => !PlayerPrefs.HasKey(EditingPrefsKey) && usedCount >= unlockedCount && usedCount < maxCount;

    /// <summary>
    /// Shows or hides the lock overlay based on edit mode, usedCount, unlockedCount and maxCount.
    /// </summary>
    public void RefreshLockState()
    {
        if (lockIcon == null)
        {
            if (!hasWarnedMissingLockIcon)
            {
                hasWarnedMissingLockIcon = true;
                Debug.LogWarning($"PinSpawner '{name}' has no lockIcon assigned; lock visual is skipped.");
            }
            return;
        }

        if (PlayerPrefs.HasKey(EditingPrefsKey) || usedCount >= maxCount)
        {
            lockIcon.SetActive(false);
            return;
        }

        lockIcon.SetActive(usedCount >= unlockedCount);
    }
    public PinControler pinControler;
    public Image image;
    public string Precision;
     public TMP_InputField PrecisionTMP;
    public TMP_InputField pinImageID;
    public DragNDropComponentScript dragNDropComponentScript;

public List<PinControler> pinsSpawned;
public List<PinControler> pointsSpawned;
    // The pin spawned by the current drag gesture, or null between gestures.
    private GameObject activePin;
    // True once usedCount has reached maxCount; the spawner deactivates only after
    // the in-progress drag finishes so it keeps receiving drag/end-drag events.
   // private bool pendingDeactivate;

    public void OnBeginDrag(PointerEventData eventData)
    {
      
        if (!PlayerPrefs.HasKey("editing"))
            {
             
             if (usedCount >= maxCount) return;
             if (usedCount >= unlockedCount) return;
     
            }
        
         SpawnPin(eventData);
        ExecuteEvents.Execute<IBeginDragHandler>(activePin, eventData, ExecuteEvents.beginDragHandler);
      
       

        if (PlayerPrefs.HasKey("editing"))
            {
             maxCount++;
            }
            else
            {
            usedCount++;

                 if(usedCount >= maxCount)
            {
                   this.image.enabled = false;
        this.layoutElement.ignoreLayout = true;
         
            }
     
            RefreshLockState();


         
            }
        
    
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (activePin == null) return;
        ExecuteEvents.Execute<IDragHandler>(activePin, eventData, ExecuteEvents.dragHandler);
        
       
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (activePin == null) return;
        ExecuteEvents.Execute<IEndDragHandler>(activePin, eventData, ExecuteEvents.endDragHandler);
        activePin = null;

        // if (pendingDeactivate)
        // {
        //     pendingDeactivate = false;
        //     this.gameObject.SetActive(false);
        // }
    }


public void focues()
    {
          
        if (PlayerPrefs.HasKey("editing"))
            {
                dragNDropComponentScript.editPinSpawnerBar.SetActive(true);
                 dragNDropComponentScript.editPinBar.SetActive(false);
                 dragNDropComponentScript.selectedpinSpawner = this;
        PrecisionTMP.text= Precision;
            }
            
    }

    private void SpawnPin(PointerEventData eventData)
    {

         GameObject g;

          if (PlayerPrefs.HasKey("editing"))
            {
            g = Instantiate(dragNDropComponentScript.newPin, dragNDropComponentScript.pointBar.transform);
         
            }
        else
        {
             g = Instantiate(dragNDropComponentScript.newPin, dragNDropComponentScript.pinBar.transform);
        }
        
        g.name = this.name;
        pinControler = g.GetComponent<PinControler>();
 if (!string.IsNullOrWhiteSpace(Precision))
{
   pinControler.Precision = Precision;
}
      
      
        pinControler.pinID.text = this.name;
        pinControler.pinImageID.text = pinImageID.text;
        pinControler.pinSpawner = this;
        dragNDropComponentScript.selectedpinSpawner =this;
      
        pinControler.Image.sprite = image.sprite;
        activePin = g;

        // Position the new pin under the original press point (not the current,
        // slightly-moved drag position), in the board's local space.
        RectTransform boardRect = dragNDropComponentScript.pinBar.GetComponent<RectTransform>();
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            boardRect, eventData.pressPosition, eventData.pressEventCamera, out Vector2 localPoint);
        pinControler.rectTransform.anchoredPosition = localPoint;

      




          if (PlayerPrefs.HasKey("editing"))
            {
             pointsSpawned.Add(pinControler);
            }
        else
        {
             pinsSpawned.Add(pinControler);
           
        }









        // Defer actually deactivating the spawner until the drag ends, otherwise
        // Unity stops delivering OnDrag/OnEndDrag to it mid-gesture.
      //  pendingDeactivate = usedCount >= maxCount;

        RectTransform rect = this.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
    }
}
