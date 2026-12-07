using System.Collections.Generic;
using UnityEngine;

public class TogglePrefs : MonoBehaviour
{
  /// <summary>Raised after any TogglePrefs changes its pref. Args: pref key, new state.</summary>
  public static event System.Action<string, bool> PrefChanged;

  public List<GameObject> Toggles;
public string pref;
  void Start()
    {
      
    
        if(PlayerPrefs.HasKey(pref))
        {
      
         Toggles[0].active = false;
        
      
        }
        else
        {
             Toggles[1].active = false;
        }
      
      
      
      
      
      
      
    }

    public void SetPref(bool b)
    {
          
        


        if (b)
        {
        PlayerPrefs.SetInt(pref,1);
      
        }
        else
        {
             PlayerPrefs.DeleteKey(pref);
          
        }

        PrefChanged?.Invoke(pref, b);
    }




}
