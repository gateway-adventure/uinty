
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.UI;

public class DragNDropComponentScript : MonoBehaviour, InTaskComponent
{

    public Local localDataBase;
    public TaskComponentScript taskComponentScript;

    public NativeGalleryManager nativeGalleryManager;
    public UserManager userManager;
    public Image image;
    public GameObject editBar;
    public TMP_InputField ID_TMP;
    public string ID;
    public GameObject ImageIDG;
    public TMP_Text BoardImageID;
    public GameObject Cover;
    public bool go;
    public GameObject photofind;
    public GameObject regular;

    public GameObject selectedPin;
    public PinControler pinControler;
    public GameObject newPin;
    public GameObject pinSpawnerO;
    public PinSpawner selectedpinSpawner;
    public GameObject pinSpawnerBar;
    public GameObject pinBar;
    public GameObject pointBar;
    public GameObject editPinSpawnerBar;
    public GameObject editPinBar;
    public GameObject addnewpinbutton;

    /// <summary>PlayerPrefs key set while the user is replaying an adventure.</summary>
    private const string ReadventurePrefsKey = "Readventure";

    /// <summary>First pinSpawnerBar child index that holds a PinSpawner (child 0 is skipped).</summary>
    private const int FirstPinSpawnerChildIndex = 1;

    /// <summary>Longest side (px) a picked pin image is saved at; pins are small icons.</summary>
    private const int PinImageMaxPickSize = 256;

    /// <summary>Edit-mode input field (in Edit Pin Bar) that edits the selected point's lock.</summary>
    public TMP_InputField lockInput;

    /// <summary>
    /// Wires the lock input's end-edit event to changePointLock at runtime.
    /// </summary>
    private void Awake()
    {
        if (lockInput != null)
        {
            lockInput.onEndEdit.AddListener(_ => changePointLock(lockInput));
        }
    }



    [Header("Board Position")]
    [Tooltip("RectTransform whose anchored position (X, Y) is saved to the DragNDrop JSON.")]
    //public RectTransform pinrec;

    public GameObject completeImage;
 public GameObject wrong;

    public String type;




    public void AddNewPin()
    {

        GameObject g = Instantiate(pinSpawnerO, pinSpawnerBar.transform);

        g.name = localDataBase.StanderTimeStamp().ToString();//IDGenerator




    }


    public void Regular()
    {
        //   type="Image";
        // localDataBase.TC_Image_Push_type(this);
        // Cover.GetComponent<Button>().enabled = false;
        //  regular.GetComponent<Button>().interactable = false;
        //   photofind.GetComponent<Button>().interactable = true;
    }

    public void Photofind()
    {
        //    type="PhotoFind";
        //   localDataBase.TC_Image_Push_type(this);
        //  Cover.GetComponent<Button>().enabled = true;
        //   regular.GetComponent<Button>().interactable = true;
        //   photofind.GetComponent<Button>().interactable = false;

    }


    public void AddToCompleteList()
    {
        var targetTask = localDataBase.Task_Pull(localDataBase.activeTaskID);

        if (targetTask.ToComplete == null)
        {
            targetTask.ToComplete = new List<string>();
        }

        targetTask.ToComplete.Add("DragNDrop" + "," + ID);
        print("AddToCompleteList()");

        localDataBase.Tasks_Push();

    }

    public void RemoveToCompleteList()
    {
        var targetTask = localDataBase.Task_Pull(localDataBase.activeTaskID);

        if (targetTask.ToComplete == null)
        {
            targetTask.ToComplete = new List<string>();
        }

        targetTask.ToComplete.Remove("DragNDrop" + "," + ID);
        print(" RemoveToCompleteList()");
        localDataBase.Tasks_Push();
    }

    public void typechange()
    {
        switch (type)
        {
            case "Image":
                Regular();
                break;

            case "PhotoFind":
                Photofind();
                break;

            default:
                Regular();
                break;
        }
    }


    public void EditOn()
    {
        print("EditOn()  URLComponentScript ");

        editBar.SetActive(true);
        pointBar.SetActive(true);
        pinBar.SetActive(false);
        ImageIDG.SetActive(true);
        addnewpinbutton.SetActive(true);

        for (int i = 1; i < pinSpawnerBar.transform.childCount; i++)
        {
            Transform child = pinSpawnerBar.transform.GetChild(i);

            selectedpinSpawner = child.gameObject.GetComponent<PinSpawner>();
            selectedpinSpawner.image.enabled = true;
            selectedpinSpawner.layoutElement.ignoreLayout = false;
            if (selectedpinSpawner.lockIcon != null)
            {
                selectedpinSpawner.lockIcon.SetActive(false);
            }
        }


        // bar.SetActive(true);
    }
    public void EditOff()
    {
        print("EditOff()  URLComponentScript ");
        //   Cover.SetActive(true);
        editBar.SetActive(false);
        pointBar.SetActive(false);
        pinBar.SetActive(true);
        editPinSpawnerBar.SetActive(false);
        editPinBar.SetActive(false);
        ImageIDG.SetActive(false);
        addnewpinbutton.SetActive(false);

        for (int i = 1; i < pinSpawnerBar.transform.childCount; i++)
        {
            Transform child = pinSpawnerBar.transform.GetChild(i);
            PinSpawner pinSpawner = child.gameObject.GetComponent<PinSpawner>();

            if (pinSpawner.maxCount <= pinSpawner.usedCount)
            {
                pinSpawner.image.enabled = false;
                  pinSpawner.layoutElement.ignoreLayout = true;
           
            }
        }

        RefreshPinLocks();
    }


    public void Delete()
    {

        RemoveToCompleteList();

        localDataBase.TC_DragNDrop_Delete(ID);
        localDataBase.TC_DragNDrop_Delete_in_Task(ID);

    }

    /// <summary>Detaches this DragNDrop component from the active task without deleting its data.</summary>
    public void Remove()
    {
        RemoveToCompleteList();
        localDataBase.TC_DragNDrop_Delete_in_Task(ID);
    }


    public void Complete()
    {
        localDataBase.User_completed_Push("DragNDrop", ID);


        localDataBase.ToCompleteTaskChecker(localDataBase.Task_Pull(localDataBase.activeTaskID));
    }
    public void UnComplete()
    {
        localDataBase.Users_Delete_ToCompleted("PhotoFind" + "," + ID);
    }



    string InTaskComponent.GetID()
    {
        return ID;
    }




    public void submitold()
    {

        var points = localDataBase.TC_DragNDrop_Pull(ID);
        int i = 0;



        foreach (string pinID in points.PinIDs)
        {
            Debug.Log(pinID);

            foreach (Transform child in pinBar.transform)
            {
                int o = child.GetSiblingIndex();

                RectTransform rect = child.GetComponent<RectTransform>();
                if (points.X[i] == rect.rect.width)
                {
                    if (points.Y[i] == rect.rect.height)
                    {

                    }
                }


            }



            i++;
        }



        //  Complete();
        completeImage.SetActive(true);






    }
  public void submit() => _=submit_Async();

public async Task submit_Async()
{
        localDataBase.TC_DragNDrops_Pull();
        var points = localDataBase.TC_DragNDrop_Pull(ID);

        if (points == null)
        {
            Debug.LogWarning($"⚠️ submit(): no DragNDrop JSON entry found for ID '{ID}'.");
            return;
        }

        // Guard against JSON entries saved before one of these fields existed,
        // which deserialize with the list left null instead of empty.
        points.PinIDs ??= new List<string>();
        points.PinImageIDs ??= new List<string>();
        points.Precisions ??= new List<string>();
        points.X ??= new List<float>();
        points.Y ??= new List<float>();

        // Constant fallback tolerance if a Precisions entry is missing/invalid.
        const float DefaultPrecision = 20f;

        bool allPinsCorrect = true;

        // Tracks which pinBar children have already been matched to an
        // answer-key entry, so the same placed pin can't satisfy two entries.
        var usedPinIndices = new HashSet<int>();

        for (int i = 0; i < points.PinIDs.Count; i++)
        {
            string pinID = points.PinIDs[i];
            Vector2 targetPosition = new Vector2(points.X[i], points.Y[i]);

            // Parse this pin's precision, falling back to the default if invalid.
            float precision = DefaultPrecision;
            if (i < points.Precisions.Count)
            {
                float.TryParse(points.Precisions[i], out precision);
            }

            // Among the unused placed pins that share this entry's PinID, pick
            // whichever is closest to the target — pins with the same PinID are
            // interchangeable, so any of them may satisfy any matching entry.
            Transform bestPin = null;
            int bestChildIndex = -1;
            float bestDistance = float.MaxValue;

            for (int c = 0; c < pinBar.transform.childCount; c++)
            {
                if (usedPinIndices.Contains(c))
                {
                    continue;
                }

                Transform child = pinBar.transform.GetChild(c);
                if (child.name != pinID)
                {
                    continue;
                }

                RectTransform rect = child.GetComponent<RectTransform>();
                float distance = Vector2.Distance(rect.anchoredPosition, targetPosition);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestPin = child;
                    bestChildIndex = c;
                }
            }

            if (bestPin == null)
            {
                Debug.LogWarning($"submit(): no unused placed pin named '{pinID}' found for entry {i}.");
                allPinsCorrect = false;
                continue;
            }

            bool isPinCorrect = bestDistance <= precision;

            Debug.Log($"PinID '{pinID}': {isPinCorrect}   distance={bestDistance:F1}, precision={precision:F1}, ");
            //Debug.Log(isPinCorrect);
            if (isPinCorrect)
            {
                // Consume this pin so it can't also satisfy another entry.
                usedPinIndices.Add(bestChildIndex);
            }
            else
            {
                allPinsCorrect = false;
            }
        }

        if (allPinsCorrect)
        {
            Complete();
            completeImage.SetActive(true);
        }
        else
        {
            wrong.SetActive(true);
        await Awaitable.WaitForSecondsAsync(0.5f);
            wrong.SetActive(false);
        }
    }



    public void changePinImage() => _ = changePinImage_Async();




    public async Task changePinImage_Async()
    {


        localDataBase.TC_DragNDrops_Pull();
        var point = localDataBase.TC_DragNDrop_Pull(ID);

string pinImageID = selectedpinSpawner.pinImageID.text;
  string newID  =  nativeGalleryManager.newimage_Pick(selectedpinSpawner.image,pinImageID, PinImageMaxPickSize);
      
      if(newID!=null)
        {
            pinImageID = newID;
        }



        await nativeGalleryManager.done.Task;

        selectedpinSpawner.pinImageID.text = pinImageID;


        int i = 0;
        if (selectedpinSpawner.pinsSpawned != null)
        {
            foreach (PinControler pc in selectedpinSpawner.pinsSpawned)
            {
                print("pin");
                nativeGalleryManager.Pull_TaskImageToUI(pinImageID, pc.Image);
                pc.pinImageID.text = pinImageID;
                point.PinImageIDs[i] = pinImageID;


                i++;
            }
        }

        i = 0;
        print(selectedpinSpawner.pointsSpawned.Count);
        foreach (PinControler pc in selectedpinSpawner.pointsSpawned)
        {
            print("point");
            nativeGalleryManager.Pull_TaskImageToUI(pinImageID, pc.Image);
            pc.pinImageID.text = pinImageID;
            point.PinImageIDs[i] = pinImageID;
            pc.placepoint();
            i++;
        }

        localDataBase.TC_DragNDrop_Push();




    }

    public void changeBoardImage() => _ = changeBoardImage_Async();


    public async Task changeBoardImage_Async()
    {


        localDataBase.TC_DragNDrops_Pull();
        var point = localDataBase.TC_DragNDrop_Pull(ID);


        string newID = nativeGalleryManager.newimage_Pick(image);

        await nativeGalleryManager.done.Task;

        BoardImageID.text = newID;

        point.BoardImageID = newID;


        localDataBase.TC_DragNDrop_Push();




    }

    public void changePinsPrecision(TMP_InputField newPrecision)
    {




        localDataBase.TC_DragNDrops_Pull();
        var point = localDataBase.TC_DragNDrop_Pull(ID);







        int i = 0;
        if (selectedpinSpawner.pinsSpawned != null)
        {
            foreach (PinControler pc in selectedpinSpawner.pointsSpawned)
            {

                int o = pc.gameObject.transform.GetSiblingIndex();
                pc.Precision = newPrecision.text;
                selectedpinSpawner.Precision = newPrecision.text;


                if (point.Precisions.Count <= o)
                {
                    point.Precisions.Add(newPrecision.text);
                }
                else
                {
                    point.Precisions[o] = newPrecision.text;
                }




                i++;
            }
        }



        localDataBase.TC_DragNDrop_Push();




    }


    // Cycles magnet assist through three states each time it's pressed:
    // off -> "1" (pull only pins whose type matches the target) ->
    // "2" (pull any pin type onto the nearest target) -> off.
    public void MagnetToggle()
    {
        localDataBase.TC_DragNDrops_Pull();
        var point = localDataBase.TC_DragNDrop_Pull(ID);


        print("start");
        point.Magnets ??= new List<string>();

        if (point.Magnets.Count == 0)
        {
            print("Magnet ON - same pin type only");
            point.Magnets.Add("1");
        }
        else if (point.Magnets.Contains("1"))
        {
            print("Magnet ON - any pin type");
            point.Magnets.Clear();
            point.Magnets.Add("2");
        }
        else
        {
            print("Magnet OFF");
            point.Magnets.Clear();
        }

        localDataBase.TC_DragNDrop_Push();
    }

    /// <summary>
    /// Returns true when the lock is blank, or when Completed has an entry matching the "Type,ID" lock.
    /// In Readventure mode the key only counts if it was earned after the adventure restart
    /// (timestamp later than LocalDataBase.UserCompletedAdventureTime), matching the load code.
    /// </summary>
    private bool IsLockOpen(string lockValue, List<CompletedEntry> completed)
    {
        if (string.IsNullOrWhiteSpace(lockValue))
        {
            return true;
        }

        if (completed == null)
        {
            return false;
        }

        bool requireFreshKey = PlayerPrefs.HasKey(ReadventurePrefsKey);

        return completed.Any(entry =>
            entry != null
            && entry.MatchesReference(lockValue)
            && (!requireFreshKey || IsKeyFromCurrentAdventure(entry)));
    }

    /// <summary>
    /// True when the Completed entry's timestamp is later than the user's adventure restart time.
    /// </summary>
    private bool IsKeyFromCurrentAdventure(CompletedEntry completedEntry)
    {
        return localDataBase.StampString2Int(completedEntry) >= localDataBase.UserCompletedAdventureTime + 1;
    }

    /// <summary>
    /// Recounts unlockedCount on every PinSpawner from the data's Locks and the user's Completed list,
    /// then refreshes each spawner's lock overlay.
    /// </summary>
    public void RefreshPinLocks(TC_DragNDropTableData data, List<CompletedEntry> completed)
    {
        if (data == null || pinSpawnerBar == null)
        {
            return;
        }

        for (int i = FirstPinSpawnerChildIndex; i < pinSpawnerBar.transform.childCount; i++)
        {
            PinSpawner spawner = pinSpawnerBar.transform.GetChild(i).GetComponent<PinSpawner>();
            if (spawner != null)
            {
                spawner.unlockedCount = 0;
            }
        }

        if (data.PinIDs != null)
        {
            for (int i = 0; i < data.PinIDs.Count; i++)
            {
                string lockValue = (data.Locks != null && i < data.Locks.Count) ? data.Locks[i] : string.Empty;
                if (!IsLockOpen(lockValue, completed))
                {
                    continue;
                }

                Transform spawnerTransform = pinSpawnerBar.transform.Find(data.PinIDs[i]);
                PinSpawner spawner = spawnerTransform != null ? spawnerTransform.GetComponent<PinSpawner>() : null;
                if (spawner != null)
                {
                    spawner.unlockedCount++;
                }
            }
        }

        for (int i = FirstPinSpawnerChildIndex; i < pinSpawnerBar.transform.childCount; i++)
        {
            PinSpawner spawner = pinSpawnerBar.transform.GetChild(i).GetComponent<PinSpawner>();
            if (spawner != null)
            {
                spawner.RefreshLockState();
            }
        }
    }

    /// <summary>
    /// Pulls this component's DragNDrop data and the current user's Completed list, then refreshes all pin locks.
    /// </summary>
    public void RefreshPinLocks()
    {
        localDataBase.TC_DragNDrops_Pull();
        TC_DragNDropTableData data = localDataBase.TC_DragNDrop_Pull(ID);

        localDataBase.Users_pull();
        UsersTableData user = localDataBase.User_pull(userManager.ID);

        if (data == null || user == null)
        {
            Debug.LogWarning($"RefreshPinLocks(): missing DragNDrop data for '{ID}' or user '{userManager.ID}'.");
            return;
        }

        RefreshPinLocks(data, user.Completed);
    }

    /// <summary>
    /// Shows the selected point's lock value in the edit-mode lock input.
    /// </summary>
    public void ShowSelectedPointLock()
    {
        if (lockInput == null || selectedPin == null)
        {
            return;
        }

        localDataBase.TC_DragNDrops_Pull();
        TC_DragNDropTableData data = localDataBase.TC_DragNDrop_Pull(ID);

        int pointIndex = selectedPin.transform.GetSiblingIndex();
        bool hasLock = data != null && data.Locks != null && pointIndex < data.Locks.Count;
        lockInput.SetTextWithoutNotify(hasLock ? data.Locks[pointIndex] : string.Empty);
    }

    /// <summary>
    /// Saves the given lock ("Type,ID", or blank to unlock) for the selected point.
    /// </summary>
    public void changePointLock(TMP_InputField newLock)
    {
        if (selectedPin == null || newLock == null)
        {
            Debug.LogWarning("changePointLock(): no point selected.");
            return;
        }

        localDataBase.TC_DragNDrops_Pull();
        TC_DragNDropTableData data = localDataBase.TC_DragNDrop_Pull(ID);
        if (data == null)
        {
            Debug.LogWarning($"changePointLock(): no DragNDrop JSON entry found for ID '{ID}'.");
            return;
        }

        int pointIndex = selectedPin.transform.GetSiblingIndex();
        data.Locks ??= new List<string>();
        while (data.Locks.Count <= pointIndex) data.Locks.Add(string.Empty);
        data.Locks[pointIndex] = newLock.text.Trim();

        localDataBase.TC_DragNDrop_Push();
    }





}

