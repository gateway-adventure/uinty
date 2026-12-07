using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;


[ExecuteAlways]
public class Themeable : MonoBehaviour
{
    public ThemeController themeController;

    public List<Image> images = new();
    public List<TMP_Text> tmpTexts = new();

    [Range(0,2)]
    public int c = 0;


    private void OnEnable()
    {
        ThemeController.OnThemeChange += SyncThemeColors;

        FindThemeController();
        SyncThemeColors();
    }


    private void OnDisable()
    {
        ThemeController.OnThemeChange -= SyncThemeColors;
    }


    // Finds the nearest ThemeController that this Themeable is a child of,
    // by walking up the hierarchy from this transform.
    private void FindThemeController()
    {
        if(themeController != null)
            return;


        themeController = GetComponentInParent<ThemeController>();
    }


    private void OnValidate()
    {
        FindThemeController();


        // Auto collect components
        Image img = GetComponent<Image>();
        if(img != null && !images.Contains(img))
            images.Add(img);


        TMP_Text txt = GetComponent<TMP_Text>();
        if(txt != null && !tmpTexts.Contains(txt))
            tmpTexts.Add(txt);


        SyncThemeColors();
    }



    public void SetColor(int index)
    {
        c = index;
        SyncThemeColors();
    }



    public void SyncThemeColors()
    {
        if(themeController == null)
            return;


        Color color = themeController.GetColor(c);


        foreach(Image image in images)
        {
            if(image != null)
                image.color = color;
        }


        foreach(TMP_Text text in tmpTexts)
        {
            if(text != null)
                text.color = color;
        }
    }
}