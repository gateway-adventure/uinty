using UnityEngine;

public class IconComp : MonoBehaviour
{
    public bool rotate;

    public void Rotate()
    {
        Transform T = this.transform;
        T.rotation = Quaternion.Euler(T.rotation.eulerAngles.x,
                                      T.rotation.eulerAngles.y,
                                      T.rotation.eulerAngles.z + 90f);

        RectTransform rectTransform = T.GetComponent<RectTransform>();
        if (rectTransform != null)
        {
            float originalWidth = rectTransform.sizeDelta.x;
            rectTransform.sizeDelta = new Vector2(rectTransform.sizeDelta.y, originalWidth);
        }
        else
        {
            Debug.LogWarning("RectTransform component not found on the GameObject.");
        }
    }
}
