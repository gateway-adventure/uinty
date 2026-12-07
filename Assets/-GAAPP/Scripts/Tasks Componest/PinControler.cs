using NUnit.Framework;
using TMPro;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI; 
/// <summary>
/// Persists the Board's dropped X/Y position to the DragNDrop JSON whenever a drag ends.
/// Kept separate from DraggableObject so that script stays focused on drag behavior only.
/// Attach this to the same GameObject as DraggableObject (the draggable pin/board).
/// </summary>

public class PinControler : MonoBehaviour, IEndDragHandler, IBeginDragHandler
{
    public DragNDropComponentScript dragNDropComponent;
public Image Image;

public TMP_InputField pinImageID;
public TMP_InputField pinID;
 public Local localDataBase;
public string Precision;
public PinSpawner pinSpawner;
public RectTransform rectTransform;

 public void OnBeginDrag(PointerEventData eventData)
    {
    

    }




    public void OnEndDrag(PointerEventData eventData)
    {
        
       
  

           

        dragNDropComponent.selectedPin=this.gameObject;
        
        if (dragNDropComponent == null || dragNDropComponent.localDataBase == null)
        {
            Debug.LogWarning("⚠️ PinControler is missing its DragNDropComponentScript reference.");
            return;
        }
        if(dragNDropComponent)
        {

            if (PlayerPrefs.HasKey("editing"))
            {
              placepoint();  
            }
            else
            {
                placingPins();
            }
       
         
        }
      
        
 
    }
 public void placepoint()
    {
          localDataBase.TC_DragNDrops_Pull();

        var point = localDataBase.TC_DragNDrop_Pull(dragNDropComponent.ID);

        if (point == null)
        {
            Debug.LogWarning($"⚠️ No DragNDrop JSON entry found for ID '{dragNDropComponent.ID}'. Was TC_DragNDrop_Push_New() called for this component?");
            return;
        }

     
        int o = dragNDropComponent.selectedPin.transform.GetSiblingIndex();

        // Guard against older/persisted JSON entries that predate one of these fields,
        // or entries created without a full initializer, leaving the list null.
        point.PinIDs ??= new System.Collections.Generic.List<string>();
        point.PinImageIDs ??= new System.Collections.Generic.List<string>();
        point.X ??= new System.Collections.Generic.List<float>();
        point.Y ??= new System.Collections.Generic.List<float>();
        point.Precisions ??= new System.Collections.Generic.List<string>();
        point.Locks ??= new System.Collections.Generic.List<string>();

        while (point.X.Count <= o) point.X.Add(0f);
        while (point.Locks.Count <= o) point.Locks.Add(string.Empty);
        while (point.Y.Count <= o) point.Y.Add(0f);
        
       
       
       
        if (point.Precisions.Count <= o)
        {
            point.Precisions.Add(Precision);
        } 
        else
        {
            point.Precisions[o] = Precision;
        }
            
        

    


        while (point.PinIDs.Count <= o) point.PinIDs.Add(string.Empty);
        while (point.PinImageIDs.Count <= o) point.PinImageIDs.Add(string.Empty);
      float  Xrec = rectTransform.anchoredPosition.x;
     float Yrec = rectTransform.anchoredPosition.y;
      
     //    print(point.X+"  "+point.Y);
      if ((Xrec > 250 || Yrec > 250) || (Xrec < -250 ||  Yrec < -250))
{
//DELETx//DELETx//DELETx//DELETx
//DELETx//DELETx//DELETx//DELETx
//DELETx//DELETx//DELETx//DELETx

      pinSpawner.maxCount--;
 if (o < point.PinIDs.Count) point.PinIDs.RemoveAt(o);
 if (o < point.PinImageIDs.Count) point.PinImageIDs.RemoveAt(o);
 if (o < point.X.Count) point.X.RemoveAt(o);
 if (o < point.Y.Count) point.Y.RemoveAt(o);
 if (o < point.Precisions.Count) point.Precisions.RemoveAt(o);
 if (o < point.Locks.Count) point.Locks.RemoveAt(o);

 



  pinSpawner.pointsSpawned.Remove(this);

 Destroy(dragNDropComponent.selectedPin);














   
}
      
     else       

{

        point.PinIDs[o]= this.name;
        point.PinImageIDs[o]= pinImageID.text;
        point.X[o] = Xrec;
        point.Y[o] = Yrec;
        
}

        localDataBase.TC_DragNDrop_Push();

    }

    // Fallback pull radius used when a matched target's own Precisions entry
    // is missing or fails to parse. Mirrors DragNDropComponentScript.submit()'s
    // DefaultPrecision so "close enough to snap" lines up with "close enough
    // to score correct".
    private const float DefaultMagnetPrecision = 20f;

    /// <summary>
    /// When the task's magnet assist is enabled (DragNDropComponentScript.MagnetToggle),
    /// finds this pin's target position -- set in editing mode via placepoint() --
    /// and returns it if the pin's current drop already landed within that
    /// target's own scoring precision. When magnet mode is "1", only targets
    /// matching this pin's own name are considered; when "2", any target is
    /// considered regardless of pin type. Does not move the pin; the caller
    /// applies the returned position.
    /// </summary>
    private bool TryGetMagnetSnapPosition(out Vector2 snapPosition)
    {
        snapPosition = Vector2.zero;

        localDataBase.TC_DragNDrops_Pull();
        var point = localDataBase.TC_DragNDrop_Pull(dragNDropComponent.ID);

        if (point == null || point.Magnets == null || point.Magnets.Count == 0)
        {
            // Magnet assist is off for this task, or no data entry exists yet.
            return false;
        }

        point.PinIDs ??= new System.Collections.Generic.List<string>();
        point.X ??= new System.Collections.Generic.List<float>();
        point.Y ??= new System.Collections.Generic.List<float>();
        point.Precisions ??= new System.Collections.Generic.List<string>();

        // Magnet "2" pulls any pin type onto the nearest target; magnet "1"
        // (the default) only pulls pins whose type matches the target's own
        // answer-key entry. Scoring in DragNDropComponentScript.submit() still
        // matches by pin type either way -- this only affects where the pin
        // visually snaps, not whether it counts as correct.
        bool pullAnyPinType = point.Magnets.Contains("2");

        Vector2 currentPosition = rectTransform.anchoredPosition;

        // Among the candidate answer-key entries, pick whichever target
        // position is closest to where the pin was just dropped.
        int bestIndex = -1;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < point.PinIDs.Count; i++)
        {
            bool typeMatches = pullAnyPinType || point.PinIDs[i] == this.name;
            if (!typeMatches || i >= point.X.Count || i >= point.Y.Count)
            {
                continue;
            }

            float distance = Vector2.Distance(currentPosition, new Vector2(point.X[i], point.Y[i]));
            if (distance < bestDistance)
            {
                bestDistance = distance;
                bestIndex = i;
            }
        }

        if (bestIndex < 0)
        {
            return false;
        }

        float magnetRadius = DefaultMagnetPrecision;
        if (bestIndex < point.Precisions.Count)
        {
            float.TryParse(point.Precisions[bestIndex], out magnetRadius);
        }

        if (bestDistance > magnetRadius)
        {
            return false;
        }

        snapPosition = new Vector2(point.X[bestIndex], point.Y[bestIndex]);
        return true;
    }

   public void placingPins()
    {
        // When magnet assist is on and the drop already landed close enough to
        // this pin's answer-key target, pull it exactly onto that target
        // before running the out-of-bounds check below.
        if (TryGetMagnetSnapPosition(out Vector2 snapPosition))
        {
            rectTransform.anchoredPosition = snapPosition;
        }

        // NOTE: point.X/point.Y hold the answer-key positions that submit()
        // compares placed pins against. Unlike placepoint() (the editing-mode
        // path, which is meant to define that answer key), this play-mode path
        // must NOT write the pin's dropped position into point.X/point.Y --
        // doing so overwrote the answer key with the pin's own position on
        // every drop, which made DragNDropComponentScript.submit()'s
        // bestDistance always come out as 0. Use a local variable instead.
        Vector2 currentPinPosition = rectTransform.anchoredPosition;

        const float BoardBoundsLimit = 250f;
        bool droppedOutsideBoard =
            currentPinPosition.x > BoardBoundsLimit || currentPinPosition.y > BoardBoundsLimit ||
            currentPinPosition.x < -BoardBoundsLimit || currentPinPosition.y < -BoardBoundsLimit;

       // print(currentPinPosition.x + "  " + currentPinPosition.y);

        if (droppedOutsideBoard)
        {
            if (pinSpawner.usedCount <= pinSpawner.maxCount)
            {
                pinSpawner.image.enabled = true;
                pinSpawner.layoutElement.ignoreLayout = false;
                
            }

            pinSpawner.usedCount--;
            pinSpawner.RefreshLockState();
      
                pinSpawner.pinsSpawned.Remove(this);
            Destroy(dragNDropComponent.selectedPin);
        }
    }




public void focues()
    {
          
        if (PlayerPrefs.HasKey("editing"))
            {
                dragNDropComponent.editPinSpawnerBar.SetActive(false);
                 dragNDropComponent.editPinBar.SetActive(true);
                 dragNDropComponent.selectedPin = this.gameObject;
                 dragNDropComponent.ShowSelectedPointLock();
     
            }
    }










    
}
