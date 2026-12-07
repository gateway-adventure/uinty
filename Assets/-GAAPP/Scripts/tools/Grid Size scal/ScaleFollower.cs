using UnityEngine;

[ExecuteAlways]
public class ScaleFollower : MonoBehaviour
{
    private const float DepthScale = 1f;

    [Header("Controller Reference")]
    public CellSizerController cellSizerController;

    private void OnEnable()
    {
        CellSizerController.OnSliderChange += Resubscribe;
        Subscribe();
    }

    private void OnDisable()
    {
        CellSizerController.OnSliderChange -= Resubscribe;
        Unsubscribe();
    }

    /// <summary>Re-attaches to the slider after the controller's slider has been relinked.</summary>
    private void Resubscribe()
    {
        Unsubscribe();
        Subscribe();
    }

    private void Subscribe()
    {
        if (cellSizerController == null || cellSizerController.slider == null)
            return;

        cellSizerController.slider.onValueChanged.AddListener(ApplyScale);
        ApplyScale(cellSizerController.slider.value);
    }

    private void Unsubscribe()
    {
        if (cellSizerController != null && cellSizerController.slider != null)
            cellSizerController.slider.onValueChanged.RemoveListener(ApplyScale);
    }

    /// <summary>Scales this card to match the adventure board slider value.</summary>
    private void ApplyScale(float sliderValue)
    {
        float multiplier = sliderValue * cellSizerController.ImageSizeMultiplier;
        transform.localScale = new Vector3(multiplier, multiplier, DepthScale);
    }
}
