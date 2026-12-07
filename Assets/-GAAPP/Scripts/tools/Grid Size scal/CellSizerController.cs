using UnityEngine;
using UnityEngine.UI;
using System;

[ExecuteAlways]
public class CellSizerController : MonoBehaviour
{
  public const string SliderValuePrefKey = "Adventure Board Slider Value";

  public float CellSizeMultiplier;
  public float CellSpaceMultiplier;
  public float ImageSizeMultiplier;

  public Slider slider;
  public GridLayoutGroup gridLayoutGroup;
  public static event Action OnSliderChange;

  private Slider subscribedSlider;

  private void OnEnable()
  {
    SubscribeToSlider();
    // Apply without saving, so the scene default never overwrites the saved value.
    if (slider != null)
      ApplyLayout(slider.value);
  }

  private void OnDisable()
  {
    UnsubscribeFromSlider();
  }

  /// <summary>
  /// Attaches to the current slider (after it has been swapped), loads the saved size into it,
  /// and notifies followers.
  /// </summary>
  public void Link()
  {
    if (slider == null)
      return;

    SubscribeToSlider();
    // New slider copies start at their template value, so restore the saved size first.
    slider.SetValueWithoutNotify(PlayerPrefs.GetFloat(SliderValuePrefKey, slider.value));
    OnSliderChange?.Invoke();
    refresh();
  }

  /// <summary>Re-applies the current slider value to the grid and all scale followers.</summary>
  public void refresh()
  {
    if (slider == null)
      return;

    ApplyLayout(slider.value);
    slider.onValueChanged.Invoke(slider.value);
  }

  /// <summary>Sets the slider to a saved value and applies it, even if the value did not change.</summary>
  public void SetSliderValue(float value)
  {
    if (slider == null)
      return;

    slider.SetValueWithoutNotify(value);
    refresh();
  }

  /// <summary>Slider callback: applies the grid layout and saves the value.</summary>
  public void scale(float multiplier)
  {
    PlayerPrefs.SetFloat(SliderValuePrefKey, multiplier);
    ApplyLayout(multiplier);
  }

  private void ApplyLayout(float multiplier)
  {
    if (gridLayoutGroup == null)
      return;

    float cellSize = CellSizeMultiplier * multiplier;
    float cellSpacing = CellSpaceMultiplier * multiplier;
    gridLayoutGroup.cellSize = new Vector2(cellSize, cellSize);
    gridLayoutGroup.spacing = new Vector2(cellSpacing, cellSpacing);
  }

  private void SubscribeToSlider()
  {
    if (subscribedSlider == slider)
      return;

    UnsubscribeFromSlider();
    if (slider == null)
      return;

    slider.onValueChanged.AddListener(scale);
    subscribedSlider = slider;
  }

  private void UnsubscribeFromSlider()
  {
    if (subscribedSlider != null)
      subscribedSlider.onValueChanged.RemoveListener(scale);
    subscribedSlider = null;
  }
}
