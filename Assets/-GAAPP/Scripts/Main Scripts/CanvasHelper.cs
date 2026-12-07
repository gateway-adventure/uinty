using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class CanvasSafeArea : MonoBehaviour
{
    private RectTransform rectTransform;
    private Rect lastSafeArea = new Rect(0, 0, 0, 0);
    private ScreenOrientation lastOrientation = ScreenOrientation.Unknown;
    private Vector2Int lastResolution = Vector2Int.zero;

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        ApplySafeArea();
        StartCoroutine(CheckForChanges());
    }

    private System.Collections.IEnumerator CheckForChanges()
    {
        while (true)
        {
            if (Screen.safeArea != lastSafeArea ||
                Screen.orientation != lastOrientation ||
                Screen.width != lastResolution.x ||
                Screen.height != lastResolution.y)
            {
                ApplySafeArea();
            }

            yield return new WaitForSeconds(0.5f); // Adjust frequency as needed
        }
    }

    private void ApplySafeArea()
    {
        lastSafeArea = Screen.safeArea;
        lastOrientation = Screen.orientation;
        lastResolution = new Vector2Int(Screen.width, Screen.height);

        Vector2 anchorMin = lastSafeArea.position;
        Vector2 anchorMax = lastSafeArea.position + lastSafeArea.size;

        anchorMin.x /= Screen.width;
        anchorMin.y /= Screen.height;
        anchorMax.x /= Screen.width;
        anchorMax.y /= Screen.height;

        rectTransform.anchorMin = anchorMin;
        rectTransform.anchorMax = anchorMax;
    }
}