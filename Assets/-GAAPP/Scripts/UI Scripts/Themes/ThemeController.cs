using UnityEngine;
using System;
using System.Collections.Generic;

public class ThemeController : MonoBehaviour
{
    public static event Action OnThemeChange;

    public List<ThemeController> RedirectList = new List<ThemeController>();

    public Color[] colors;

  public void ChangeTheme()
{
    if (RedirectList != null)
    {
        foreach (ThemeController redirect in RedirectList)
        {
            if (redirect == null)
                continue;

            redirect.colors = colors;
            redirect.ChangeTheme();
        }
    }


    if (OnThemeChange != null)
    {
        foreach (var listener in OnThemeChange.GetInvocationList())
        {
            try
            {
                ((Action)listener)?.Invoke();
            }
            catch (Exception e)
            {
                Debug.LogError("Theme update failed: " + e);
            }
        }
    }
}


    public Color GetColor(int index)
    {
        if (colors == null || colors.Length == 0)
            return Color.white;

        if (index < 0 || index >= colors.Length)
            return colors[0];

        return colors[index];
    }


    private void OnValidate()
    {
        ChangeTheme();
    }
}








