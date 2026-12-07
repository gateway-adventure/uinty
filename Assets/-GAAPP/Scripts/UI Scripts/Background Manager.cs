using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI;
public class BackgroundManager : MonoBehaviour
{
    public CanvasScaler canvasScaler;
    public Slider resolutionSlider;
 
   private RectTransform r;


    public void OnResolutionChanged(float value)
    {
           r.sizeDelta = new Vector2(value, value);
    }
    
      private void Start()
    {
     
       Reset();
    }

public void Reset()
    {
         r= this.GetComponent<RectTransform>();
          if (PlayerPrefs.HasKey("referenceResolution"))
        {
              OnResolutionChanged(PlayerPrefs.GetInt("referenceResolution"));
        resolutionSlider.onValueChanged.AddListener(OnResolutionChanged);

        }
    }
    
    
    
         public void set()
    {
      
        canvasScaler.referenceResolution = new Vector2(resolutionSlider.value, resolutionSlider.value);
        PlayerPrefs.SetInt("referenceResolution", ((int)resolutionSlider.value));
    
        
    }
}
