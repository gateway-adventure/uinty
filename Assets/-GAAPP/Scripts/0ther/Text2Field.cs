using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;

[RequireComponent(typeof(Button))]
public class Text2Field : MonoBehaviour,
    IPointerDownHandler,
    IDragHandler
{
    
    [Header("Events")]
    [InspectorName("OnDeselect")]
    public UnityEvent OnDeselect;
    [InspectorName("OnUpdate")]
    public UnityEvent OnUpdate;

    [Header("Settings")]
    public bool OpenVirtualKeyboard = true;
    public int LineCount;

    [Header("UI References")]
    public TMP_Text text;
    public GameObject placeholder;
    public Button button;

    [Header("Caret Settings")]
    public RectTransform caret;
    public float caretBlinkSpeed = 0.5f;

    [Header("Keyboard Manager")]
    public VirtualKeyboardsManager virtualKeyboardsManager;

    [HideInInspector]
    public bool isFocused;
    [HideInInspector]
    public int caretIndex; // Track caret position

    private Coroutine caretCoroutine;

    private void Start()
    {
         
        if (!button)
            button = GetComponent<Button>();

        button.onClick.AddListener(TriggerClick);
        UpdatePlaceholder();
        HideCaret();
    }

    #region Focus Management
    public void TriggerClick()
    {
        if (OpenVirtualKeyboard && virtualKeyboardsManager)
            virtualKeyboardsManager.ActivateKeyboardForText(this);

        button.enabled = false;
        SetFocus(true);
    }

    public void TriggerOnDeselect()
    {
        SetFocus(false);
        OnDeselect?.Invoke();
        button.enabled = true;
    }

    private void SetFocus(bool focus)
    {
        if (isFocused == focus) return;

        isFocused = focus;

        if (isFocused)
        {
            ShowCaret();

            if (caretCoroutine != null)
                StopCoroutine(caretCoroutine);

            caretCoroutine = StartCoroutine(CaretBlink());

            caretIndex = text.text.Length;
            UpdateCaretPositionByIndex();
        }
        else
        {
            if (caretCoroutine != null)
            {
                StopCoroutine(caretCoroutine);
                caretCoroutine = null;
            }

            HideCaret();
        }
    }
    #endregion

    #region Caret Management
    private IEnumerator CaretBlink()
    {
        while (isFocused)
        {
            caret.gameObject.SetActive(true);
            yield return new WaitForSeconds(caretBlinkSpeed);
            caret.gameObject.SetActive(false);
            yield return new WaitForSeconds(caretBlinkSpeed);
        }
    }

    private void ShowCaret() => caret?.gameObject.SetActive(true);
    private void HideCaret() => caret?.gameObject.SetActive(false);

    private void UpdateCaretPositionByIndex()
    {
        if (!caret || !text) return;

        text.ForceMeshUpdate();
        int charCount = text.textInfo.characterCount;
        caretIndex = Mathf.Clamp(caretIndex, 0, charCount);

        if (charCount == 0)
        {
            caret.anchoredPosition = Vector2.zero;
            return;
        }

        // Place caret at start
        if (caretIndex == 0)
        {
            var firstChar = text.textInfo.characterInfo[0];
            caret.anchoredPosition = new Vector2(firstChar.bottomLeft.x, 0f);
            return;
        }

        // Place caret at end
        if (caretIndex >= charCount)
        {
            var lastChar = text.textInfo.characterInfo[charCount - 1];
            caret.anchoredPosition = new Vector2(lastChar.topRight.x, 0f);
            return;
        }

        var charInfo = text.textInfo.characterInfo[caretIndex];
        caret.anchoredPosition = new Vector2(charInfo.bottomLeft.x, 0f);
    }
    #endregion

    #region Input Handling
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isFocused) return;
        MoveCaretToPointer(eventData);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isFocused) return;
        MoveCaretToPointer(eventData);
    }

    private void MoveCaretToPointer(PointerEventData eventData)
    {
        Camera cam = eventData.pressEventCamera;
        text.ForceMeshUpdate();

        if (text.textInfo.characterCount == 0)
        {
            caretIndex = 0;
            UpdateCaretPositionByIndex();
            return;
        }

        int index = TMP_TextUtilities.FindNearestCharacter(text, eventData.position, cam, true);
        if (index == -1) return;

        caretIndex = index + 1;
        UpdateCaretPositionByIndex();
    }
    #endregion

    #region Text Management
    public void TriggerOnUpdate()
    {
      
        UpdatePlaceholder();
        UpdateCaretPositionByIndex();
        UpdateLineCount();
          OnUpdate?.Invoke();
    }

    public void SetText(string newText)
    {
        text.text = newText;
        caretIndex = Mathf.Clamp(caretIndex, 0, text.text.Length);
        TriggerOnUpdate();
    }

    private void UpdatePlaceholder()
    {
        if (!placeholder) return;
        placeholder.SetActive(string.IsNullOrEmpty(text.text));
    }

    private void UpdateLineCount()
    {
        if (!text) return;
        text.ForceMeshUpdate();
        LineCount = text.textInfo.lineCount;
    }

















    private void OnTextUpdated(string newValue)
    {
        Debug.Log("TMP_Text changed: " + newValue);
    }


    #endregion
}
