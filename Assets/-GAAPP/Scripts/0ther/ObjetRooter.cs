using UnityEngine;
using UnityEngine.UI; // For Unity UI components
using TMPro;
using System.Collections.Generic; // For TextMeshPro components (optional)

[ExecuteAlways]
public class ObjetRooter : MonoBehaviour
{
    public Image image0;        // Optional: Reference to an image (if needed)
    public TMP_Text text0;      // Optional: Reference to a TextMeshPro text element
    public int textSize0;
    public float mul;
    public List<string> theme;
    public GameObject slider;   // Reference to the slider GameObject

    private int inputScrollerint;
    public int InputScrollerint
    {
        get => inputScrollerint;
        set
        {
            inputScrollerint = value;
            UpdateScale(); // Update the scale whenever the value changes
        }
    }

    public void  Start()
    {
          print("adventure button starat");

        // Set up the slider listener on start
        if (slider != null)
        {
            Slider sliderComponent = slider.GetComponent<Slider>();
            if (sliderComponent != null)
            {
                sliderComponent.onValueChanged.AddListener(OnSliderValueChanged);
                InputScrollerint = Mathf.RoundToInt(sliderComponent.value); // Sync with initial slider value
            }
        }
    }

    private void UpdateScale()
    {
     
        // Update the scale of the object
        float scaleValue = inputScrollerint / 1000f; // Convert to a normalized scale value
        transform.localScale = new Vector3( scaleValue*mul , scaleValue*mul, scaleValue);
    }

    private void OnSliderValueChanged(float value)
    {
        // Update the inputScrollerint based on slider value
        InputScrollerint = Mathf.RoundToInt(value);
    }

    private void OnValidate()
    {
        // Ensure changes made in the Inspector are applied immediately
        UpdateScale();
    }

    private void OnDestroy()
    {
        // Clean up the listener when the object is destroyed
        if (slider != null)
        {
            Slider sliderComponent = slider.GetComponent<Slider>();
            if (sliderComponent != null)
            {
                sliderComponent.onValueChanged.RemoveListener(OnSliderValueChanged);
            }
        }
    }
}

