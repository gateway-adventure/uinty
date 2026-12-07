using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class ColorPicker : MonoBehaviour
{
    [Header("UI Settings")]
    [Tooltip("Optional UI panel or canvas to act as a full-screen blocker. Will auto-generate if left empty.")]
    [SerializeField] private GameObject raycastBlocker;

    [Header("Events")]
    [Tooltip("Fires in real-time as the color changes during eyedropper mode. Passes the Hex string (e.g., #FF0000).")]
    public UnityEvent<string> onColorChangedHex;

    [Tooltip("Fires when the eyedropper successfully picks a final color.")]
    public UnityEvent<Color> onColorPicked;

    private bool isEyedropperActive = false;
    private Texture2D screenTexture;
    private Canvas blockerCanvas;
      public int colorint =0;

public ThemeController themeController;
    public bool IsEyedropperActive => isEyedropperActive;

    private void Awake()
    {
        // Setup or create a dynamic full-screen raycast blocker if not assigned
        if (raycastBlocker == null)
        {
            CreateDefaultBlocker();
        }
        else
        {
            blockerCanvas = raycastBlocker.GetComponent<Canvas>();
            raycastBlocker.SetActive(false);
        }
    }

    private void Update()
    {

        if (!isEyedropperActive) return;

        Mouse mouse = Mouse.current;
        Keyboard keyboard = Keyboard.current;

        if (mouse == null) return;

        // Get current mouse position from New Input System
        Vector2 mousePosition = mouse.position.ReadValue();

        // Sample color at current mouse position
        Color sampledColor = SampleScreenColor(mousePosition);
      
        string hexColor = ColorUtility.ToHtmlStringRGBA(sampledColor);
        string formattedHex = "#" + hexColor;

        // Broadcast real-time color update
        onColorChangedHex?.Invoke(formattedHex);

  themeController.colors[colorint]=sampledColor ;
                themeController.ChangeTheme();
        // Confirm selection on Left Click
        if (mouse.leftButton.wasPressedThisFrame)
        {
            FinishEyedropper(sampledColor);

        }
        // Cancel on Right Click or Escape
        else if (mouse.rightButton.wasPressedThisFrame || (keyboard != null && keyboard.escapeKey.wasPressedThisFrame))
        {
            CancelEyedropper();
        }
    }

    /// <summary>
    /// Starts the eyedropper tool, blocks all background UI raycasts, and begins sampling.
    /// </summary>
    public void StartEyedropper()
    {
        if (isEyedropperActive) return;

        isEyedropperActive = true;

        // Turn on UI blocker to stop all other UI interactions
        if (raycastBlocker != null)
        {
            raycastBlocker.SetActive(true);
        }

        // Capture screen for sampling
        StartCoroutine(CaptureScreenRoutine());
    }

    private IEnumerator CaptureScreenRoutine()
    {
        // Wait till end of frame to ensure accurate render capture
        yield return new WaitForEndOfFrame();

        int width = Screen.width;
        int height = Screen.height;

        if (screenTexture == null || screenTexture.width != width || screenTexture.height != height)
        {
            screenTexture = new Texture2D(width, height, TextureFormat.RGB24, false);
        }

        screenTexture.ReadPixels(new Rect(0, 0, width, height), 0, 0);
        screenTexture.Apply();
    }

    private Color SampleScreenColor(Vector2 screenPosition)
    {
        if (screenTexture == null) return Color.white;

        int x = Mathf.Clamp((int)screenPosition.x, 0, Screen.width - 1);
        int y = Mathf.Clamp((int)screenPosition.y, 0, Screen.height - 1);

        return screenTexture.GetPixel(x, y);
    }

    private void FinishEyedropper(Color finalColor)
    {
        isEyedropperActive = false;

        if (raycastBlocker != null)
        {
            raycastBlocker.SetActive(false);
        }
  
        onColorPicked?.Invoke(finalColor);
    }

    private void CancelEyedropper()
    {
        isEyedropperActive = false;

        if (raycastBlocker != null)
        {
            raycastBlocker.SetActive(false);
        }

       
    }

    private void CreateDefaultBlocker()
    {
        // Programmatically generate a full-screen transparent panel with high sorting order
        GameObject canvasObj = new GameObject("Eyedropper_BlockerCanvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        blockerCanvas = canvasObj.GetComponent<Canvas>();
        blockerCanvas.renderMode = RenderMode.ScreenSpaceOverlay;
        blockerCanvas.sortingOrder = 9999; // Ensures overlay sits above all existing UI

        GameObject panelObj = new GameObject("Panel", typeof(Image));
        panelObj.transform.SetParent(canvasObj.transform, false);

        Image panelImage = panelObj.GetComponent<Image>();
        panelImage.color = new Color(0, 0, 0, 0); // Fully transparent, but blocks raycasts

        RectTransform rect = panelObj.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        raycastBlocker = canvasObj;
        raycastBlocker.SetActive(false);
    }

    private void OnDestroy()
    {
        if (screenTexture != null)
        {
            Destroy(screenTexture);
        }
    }

    public void SetColorInt(int i)
    {
        colorint= i;
    }
}