
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class IconController : MonoBehaviour
{
 public RectTransform icon;
 
 public GameObject text;


    void Start()
    {
        if (PlayerPrefs.HasKey("IconLable"))
        {
            
        }
        else
        {
           LabelOff();
        }

       
    }


    public void LabelOff()
    {
      
     
       icon.sizeDelta = new Vector2(100, 100);
        text.SetActive(false);
          LayoutRebuilder.ForceRebuildLayoutImmediate(icon);
    }

  public void LabelOn()
    {
        icon.sizeDelta = new Vector2(80, 80);
        text.SetActive(true);
          LayoutRebuilder.ForceRebuildLayoutImmediate(icon);
    }

}
