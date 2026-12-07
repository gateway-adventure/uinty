using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hands this slider to a CellSizerController. Only put this on the adventure board size slider.
/// The icon menu creates several copies of the slider, so whichever copy is moved takes over.
/// </summary>
public class SliderLinker : MonoBehaviour
{
    public CellSizerController cellSizerController;

    private Slider linkedSlider;

    void Start()
    {
        linkedSlider = GetComponent<Slider>();
        if (cellSizerController == null || linkedSlider == null)
            return;

        // Show the saved size on every copy, not just the linked one.
        linkedSlider.SetValueWithoutNotify(PlayerPrefs.GetFloat(CellSizerController.SliderValuePrefKey, linkedSlider.value));
        linkedSlider.onValueChanged.AddListener(OnSliderMoved);

        if (cellSizerController.slider != linkedSlider)
        {
            cellSizerController.slider = linkedSlider;
            cellSizerController.Link();
        }
    }

    void OnDestroy()
    {
        if (linkedSlider != null)
            linkedSlider.onValueChanged.RemoveListener(OnSliderMoved);
    }

    /// <summary>Takes over the controller when this copy is moved but isn't the linked one.</summary>
    private void OnSliderMoved(float value)
    {
        if (cellSizerController == null || cellSizerController.slider == linkedSlider)
            return;

        // Save the dragged value first so Link() restores it instead of the previous size.
        PlayerPrefs.SetFloat(CellSizerController.SliderValuePrefKey, value);
        cellSizerController.slider = linkedSlider;
        cellSizerController.Link();
    }
}
