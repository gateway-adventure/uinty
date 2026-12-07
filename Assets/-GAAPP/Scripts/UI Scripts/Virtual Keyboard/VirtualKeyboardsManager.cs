using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.IO;
using UnityEngine.EventSystems;
using System;
using System.Reflection.Emit;
using System.Linq;

public class VirtualKeyboardsManager : MonoBehaviour
{
    public static VirtualKeyboardsManager Instance;
   public NativeGalleryManager nativeGalleryManager;

    [Header("Prefabs & UI")]
    public GameObject Keyboards;
    public GameObject KeyboardPrefab;
    public GameObject BedPrefab;
    public GameObject RowPrefab;
    public GameObject KeyPrefab;
    public GameObject PreviewPrefab;
    public Text2Field activetext2Field;

    [Header("Extra Preview Texts")]
    public List<TMP_Text> previewTexts = new(); // All preview texts

    private TMP_Text activePreviewText; // Main preview prefab
    private Dictionary<string, List<List<string>>> layouts = new();
    private Dictionary<string, GameObject> generatedKeyboards = new();
    private GameObject currentKeyboard;

    private string filePathEnglishKeyboard;

    // Hold-to-repeat
    private Coroutine holdCoroutine;
    private float holdDelay = 0.5f;  // Delay before repeating starts
    private float repeatRate = 0.05f; // Repeat interval


    public void manulstart()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);

            filePathEnglishKeyboard = Path.Combine(Application.persistentDataPath, "Keyboards/Languages/english.json");
            InitializeKeyboards();
        }
        else
        {
            Destroy(gameObject);
        }
    }

private void InitializeKeyboards()
{
    string folder = Path.GetDirectoryName(filePathEnglishKeyboard);

    if (!Directory.Exists(folder))
        Directory.CreateDirectory(folder);

    // If persistent file does NOT exist → copy from Resources
    if (!File.Exists(filePathEnglishKeyboard))
    {
        TextAsset resourceKeyboard =
            Resources.Load<TextAsset>("Keyboards/english");

        if (resourceKeyboard != null)
        {
            File.WriteAllText(filePathEnglishKeyboard, resourceKeyboard.text);
            Debug.Log("English keyboard created from Resources.");
        }
        else
        {
            // Fallback (optional)
            Debug.LogWarning("Resources/Keyboards/english.json not found. Using default JSON.");
           // File.WriteAllText(filePathEnglishKeyboard, DefaultEnglishKeyboardJson);
        }
    }

    LoadKeyboardFromFile(filePathEnglishKeyboard);
    GenerateAllKeyboards();
    ShowKeyboard("abc");
}


    #region Load / Save

    public void LoadKeyboardFromFile(string path)
    {
        if (!File.Exists(path))
        {
            Debug.LogError("Keyboard file not found: " + path);
            return;
        }

        string json = File.ReadAllText(path);
        JObject obj = JObject.Parse(json);


        foreach (var property in obj.Properties())
        {
            layouts[property.Name] =
                property.Value.ToObject<List<List<string>>>();
        }
    }

    public void SaveKeyboardToFile(string layoutName)
    {
        
        if (!layouts.ContainsKey(layoutName)) return;

        string json = JsonConvert.SerializeObject(
            new Dictionary<string, List<List<string>>> { { layoutName, layouts[layoutName] } },
            Formatting.Indented
        );

        string folder = Path.Combine(Application.persistentDataPath, "Keyboards/Languages");
        if (!Directory.Exists(folder))
            Directory.CreateDirectory(folder);

        string savePath = Path.Combine(folder, layoutName + ".json");
        File.WriteAllText(savePath, json);
        Debug.Log($"Saved keyboard '{layoutName}' to {savePath}");
    }

    #endregion

    #region Generate Keyboard UI

    private void GenerateAllKeyboards()
    {
        foreach (var kb in generatedKeyboards.Values)
            Destroy(kb);

        generatedKeyboards.Clear();
        previewTexts.Clear();
        activePreviewText = null;

        foreach (var layout in layouts)
        {
            GameObject keyboard = Instantiate(KeyboardPrefab, Keyboards.transform);
            keyboard.name = layout.Key;

            GameObject bed = Instantiate(BedPrefab, keyboard.transform);
               int i=1;
            foreach (var row in layout.Value)
            {
                GameObject newRow = Instantiate(RowPrefab, bed.transform);
                   
            
                foreach (var key in row)
                {
                     
                    

                     string label="";
                      string  type="";
                   string ImageID =""; 
                    float size=0;
                
                      string[] parts =  key.Split(',');
                       label = parts[0];
                      if(parts.Length>1)
                      {
                       type = parts[1];     
                       }
                    
                        if(parts.Length>2)
                      {
                        ImageID = parts[2];
                       }
                        if(parts.Length>3)
                      {
                       size = float.Parse(parts[3]);
                       }
                  if (key == ",")
                    {
                        label=",";
                      
                    }
                   
                     


  switch (type)
    {
        case "row":
        ImageID ="";
          size=0;
                    if(parts.Length>2)
                      {
                            if(parts[2] != "")
                                {
                      newRow.GetComponent<HorizontalLayoutGroup>().padding.left= int.Parse(parts[2]);
                                }
                       }
                          if(parts.Length>3)
                      {
                        if(parts[3] != "")
                                {
                      newRow.GetComponent<HorizontalLayoutGroup>().padding.right= int.Parse(parts[3]);
                                }
                       
                       }
                          if(parts.Length>4)
                      {
                           if(parts[4] != "")
                                {
                      newRow.GetComponent<HorizontalLayoutGroup>().padding.top= int.Parse(parts[4]);
                                }
                       }
                          if(parts.Length>5)
                      {
                              if(parts[5] != "")
                                {
                      newRow.GetComponent<HorizontalLayoutGroup>().padding.bottom= int.Parse(parts[5]);
                                }
                       }
               
                  
                  
                    print("continue");
            continue;
            
      case "keyboard":
       label= type+","+label;
       break;
        case "preview":
        GameObject previewObj = Instantiate(PreviewPrefab, newRow.transform);
                        TMP_Text previewText = previewObj.GetComponentInChildren<TMP_Text>();
                        if (previewText != null)
                        {
                            if (activePreviewText == null)
                                activePreviewText = previewText;

                            if (!previewTexts.Contains(previewText))
                                previewTexts.Add(previewText);

                                
                        }
     continue;
            

        default:
           
            break;
    }





//               

                    GameObject Gkey = Instantiate(KeyPrefab, newRow.transform);
                 VirtualKeyManager v = Gkey.GetComponent<VirtualKeyManager>();

                    if (ImageID != "")
                    {
                          v.image.gameObject.SetActive(true);
                        if (ImageID.StartsWith("0-"))
                        {
                               string[] icon =  key.Split('-');
                            v.image.sprite = Resources.Load<Sprite>("Icons/"+icon[1]);
                          

                        }
                        else
                        {
                            
                     nativeGalleryManager.Pull_ImageToUI(ImageID,v.image);
                        }
                   
                           
                        
                   
                    }
                    else
                    {
                        
                         v.text.text = label; 
                    }
                        Gkey.name = label;
                    if (size != 0)
                    {
                      LayoutElement l =  Gkey.GetComponent<LayoutElement>();
                      l.preferredWidth = size;

                    }

                    AddHoldButtonEvents(Gkey);
                }

            newRow.name = "row"+i;
            i++;
            }

            keyboard.SetActive(false);
            generatedKeyboards.Add(layout.Key, keyboard);
        }

        UpdatePreviewText();
    }

 private void AddHoldButtonEvents(GameObject keyObj)
{
    // Keyboard switch keys should NOT repeat
    if (keyObj.name.StartsWith("keyboard"))
    {
        Button btn = keyObj.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.RemoveAllListeners();
            btn.onClick.AddListener(() => OnKeyPress(keyObj.name));
        }
        return;
    }

    // Normal keys → hold-to-repeat
    EventTrigger trigger = keyObj.GetComponent<EventTrigger>();
    if (trigger == null) trigger = keyObj.AddComponent<EventTrigger>();

    trigger.triggers.Clear();

    // Pointer Down
    EventTrigger.Entry pointerDown = new EventTrigger.Entry
    {
        eventID = EventTriggerType.PointerDown
    };
    pointerDown.callback.AddListener((data) => StartHoldKey(keyObj.name));
    trigger.triggers.Add(pointerDown);

    // Pointer Up
    EventTrigger.Entry pointerUp = new EventTrigger.Entry
    {
        eventID = EventTriggerType.PointerUp
    };
    pointerUp.callback.AddListener((data) => EndHoldKey());
    trigger.triggers.Add(pointerUp);

    // Pointer Exit
    EventTrigger.Entry pointerExit = new EventTrigger.Entry
    {
        eventID = EventTriggerType.PointerExit
    };
    pointerExit.callback.AddListener((data) => EndHoldKey());
    trigger.triggers.Add(pointerExit);
}

    public void ShowKeyboard(string layout)
    {
        print("layout"+layout);
     
        if (!generatedKeyboards.ContainsKey(layout)) return;

        if (currentKeyboard != null)
            currentKeyboard.SetActive(false);

        currentKeyboard = generatedKeyboards[layout];
        currentKeyboard.SetActive(true);
    }

    #endregion

    #region Active Text & Preview

    public void ActivateKeyboardForText(Text2Field text2Field)
    {
        activetext2Field = text2Field;
        Keyboards.SetActive(true);
        UpdatePreviewText();
    }

    public void DeactivateKeyboard()
    {
        if (activetext2Field != null)
            activetext2Field.TriggerOnDeselect();

        activetext2Field = null;
        Keyboards.SetActive(false);
        ClearPreviewText();
    }

    private void Update()
    {
        if (activetext2Field != null)
            UpdatePreviewText();
    }

    private void UpdatePreviewText()
    {
        if (activetext2Field == null) return;

        string current = activetext2Field.text.text;

        if (activePreviewText != null)
            activePreviewText.text = current;

        foreach (var txt in previewTexts)
            if (txt != null)
                txt.text = current;
    }

    private void ClearPreviewText()
    {
        if (activePreviewText != null)
            activePreviewText.text = "";

        foreach (var txt in previewTexts)
            if (txt != null)
                txt.text = "";
    }

    #endregion

    #region Key Input (Caret-Aware)

  public void OnKeyPress(string key)
{
    if (activetext2Field == null) return;

    // Handle layout switch FIRST
    if (key.StartsWith("keyboard"))
    {
        string[] parts = key.Split(',');
      
            ShowKeyboard(parts[1]);
        
        return;
    }

    TMP_Text textComponent = activetext2Field.text;
    int caretIndex = activetext2Field.caretIndex;

    switch (key)
    {
        case "backspace":
            if (caretIndex > 0)
            {
                textComponent.text =
                    textComponent.text.Remove(caretIndex - 1, 1);
                activetext2Field.caretIndex--;
            }
            break;

        case "spacebar":
            textComponent.text =
                textComponent.text.Insert(caretIndex, " ");
            activetext2Field.caretIndex++;
            break;

        case "enter":
            textComponent.text =
                textComponent.text.Insert(caretIndex, "\n");
            activetext2Field.caretIndex++;
            break;

      case "copy":
    UniversalClipboard.Copy(textComponent.text);
    break;


      case "paste":
    UniversalClipboard.Paste((clip) =>
    {
        if (string.IsNullOrEmpty(clip)) return;

        textComponent.text =
            textComponent.text.Insert(caretIndex, clip);
        activetext2Field.caretIndex += clip.Length;

        activetext2Field.TriggerOnUpdate();
        UpdatePreviewText();
    });
    break;

        default:
            textComponent.text =
                textComponent.text.Insert(caretIndex, key);
            activetext2Field.caretIndex += key.Length;
            break;
    }

    activetext2Field.TriggerOnUpdate();
    UpdatePreviewText();
}

    #endregion

    #region Hold-To-Repeat

    public void StartHoldKey(string key)
    {
        if (holdCoroutine != null)
            StopCoroutine(holdCoroutine);

        holdCoroutine = StartCoroutine(HoldKeyRoutine(key));
    }

    public void EndHoldKey()
    {
        if (holdCoroutine != null)
        {
            StopCoroutine(holdCoroutine);
            holdCoroutine = null;
        }
    }

    private IEnumerator HoldKeyRoutine(string key)
    {
        // First press immediately
        OnKeyPress(key);

        // Wait before repeating
        yield return new WaitForSeconds(holdDelay);

        while (true)
        {
            OnKeyPress(key);
            yield return new WaitForSeconds(repeatRate);
        }
    }

    #endregion
}
