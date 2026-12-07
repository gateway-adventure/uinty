using UnityEngine;
using UnityEngine.UI;

public class LinkedSliders : MonoBehaviour
{
    [Header("Primary Slider")]
    public Slider sliderA;

    [Header("Linked Slider")]
    public Slider sliderB;

    private void Start()
    {
        if (sliderA != null && sliderB != null)
        {
            sliderA.onValueChanged.AddListener(OnSliderAChanged);
        }
    }

    private void OnSliderAChanged(float value)
    {
        sliderB.value = value;
    }

    private void OnDestroy()
    {
        if (sliderA != null)
        {
            sliderA.onValueChanged.RemoveListener(OnSliderAChanged);
        }
    }
}