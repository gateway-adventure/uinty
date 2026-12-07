
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using static UnityEngine.Rendering.DebugUI;

public class  HamburgerMenu : MonoBehaviour//, IPointerClickHandler 
{
    public GameObject openmenu;
    public GameObject closemenu;
     [Header("H")]    public GameObject HStable;
    public RectTransform horizPanel; // The horizontal panel's RectTransform.
    public GameObject hView;
    public Animator hMenuAnimator;
    public GameObject containerH;      
   [Header("V")]
    public GameObject VStable;
    public RectTransform vertPanel; // The vertical panel's RectTransform
    public GameObject vView;
     public Animator vMenuAnimator;
     public GameObject containerV;


   
    public bool HVactive;
    public bool MenuActive;
   
    private bool isExpanded = false;
    public bool isVerticalActive = false;
    private bool isHorizontalActive = false;
    [SerializeField] public UnityEvent onHtoggleOn;
[SerializeField] public UnityEvent onHtoggleOff;

    public void HtoggleOn()
    {
        onHtoggleOn.Invoke();
        if (!HVactive)
        {
            VStable.SetActive(false);
            HStable.SetActive(true);
            hMenuAnimator.Play("Opening");

            MenuIconToggleOn();
            hView.SetActive(true);
        }

    }
    public void HtoggleOff()
    {
         onHtoggleOff.Invoke();
        if (!HVactive)
        {

            hMenuAnimator.Play("Closing");
            hView.SetActive(false);

            MenuIconToggleOff();

        }

    }

    public void VtoggleOn()
    {

        if (!HVactive)
        {
            VStable.SetActive(true);
            HStable.SetActive(false);

            vMenuAnimator.Play("Opening");
            MenuIconToggleOn();
            vView.SetActive(true);
        }

    }
    public void VtoggleOff()
    {
        if (!HVactive)
        {
            MenuIconToggleOff();
        vView.SetActive(false);
        vMenuAnimator.Play("Closing");
            }


    }
    public void VMOn()
    {
        if (HVactive)
        {

            if (MenuActive)
            {
                if (PlayerPrefs.HasKey("MenuHorz"))
                {

                    vView.SetActive(true);
                    VStable.SetActive(true);
                    vMenuAnimator.Play("Opening");
                }
                else
                {
                    hView.SetActive(true);
                    HStable.SetActive(true);
                    hMenuAnimator.Play("Opening");
                }



            }
            else
            {
                if (PlayerPrefs.HasKey("MenuHorz"))
                {
                    VStable.SetActive(true);

                }
                else
                {
                    HStable.SetActive(true);

                }

            }
        }
       else
        {



            HVactive = true;

            if (MenuActive)
            {
                if (PlayerPrefs.HasKey("MenuHorz"))
                {

                    vView.SetActive(true);
                    VStable.SetActive(true);
                    vMenuAnimator.Play("Opening");
                }
                else
                {
                    hView.SetActive(true);
                    HStable.SetActive(true);
                    hMenuAnimator.Play("Opening");
                }



            }
            else
            {
                if (PlayerPrefs.HasKey("MenuHorz"))
                {
                    VStable.SetActive(true);

                }
                else
                {
                    HStable.SetActive(true);

                }

            }
        }
    }
    public void VMOff()
    {
        HVactive = false;
        if (PlayerPrefs.HasKey("MenuHorz"))
        {  
            

            VStable.SetActive(false);

        }
        else
        {
            HStable.SetActive(false);
        }
      

    }


    public void VandHtoggle()
    {



        if (!MenuActive)
        {
          
            MenuIconToggleOn();
           
            VStable.SetActive(true);
            HStable.SetActive(true);
            vView.SetActive(true);
            hView.SetActive(true);
            vMenuAnimator.Play("Opening");
            hMenuAnimator.Play("Opening");
            MenuActive = true;
        }
        else
        {
            MenuIconToggleOff();
            vView.SetActive(false);
            hView.SetActive(false);
            vMenuAnimator.Play("Closing");
            hMenuAnimator.Play("Closing");
           
            MenuActive = false;

        }
    }

    public void MenuIconToggleOn()
    {
        
      

        openmenu.SetActive(false);
        closemenu.SetActive(true);
       
    }
    public void MenuIconToggleOff()
    {
        if (HVactive)
        {

        }

        openmenu.SetActive(true);
        closemenu.SetActive(false);
    }


}
