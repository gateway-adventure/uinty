
using UnityEngine;
using UnityEngine.EventSystems;
using static UnityEngine.Rendering.DebugUI;

public class  InteractionMenuPad : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    public int XX;
    public int YY;
    Vector2 startingCoord;
    Vector2 EndingCoord;
   public HamburgerMenu hamburgerMenu;

    void IPointerClickHandler.OnPointerClick(PointerEventData eventData)
    {
       

//             Debug.LogError("IPointerClickHandler");
           
    }

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void IPointerDownHandler.OnPointerDown(PointerEventData eventData)
    {
        startingCoord = eventData.position;
//        Debug.LogError(startingCoord);
    }

    void IPointerUpHandler.OnPointerUp(PointerEventData eventData)
    {
        EndingCoord = eventData.position;
       // Debug.LogError(EndingCoord);


        if (startingCoord.y == EndingCoord.y)

        {


            if (hamburgerMenu.HVactive)
            {
                hamburgerMenu.VandHtoggle();
            }

            else
            {
                if (hamburgerMenu.MenuActive)
                {

                    if (PlayerPrefs.HasKey("MenuHorz"))
                    {
                      
                            hamburgerMenu.HtoggleOff();
                        
                      

                    }
                    else
                    {
                       
                            hamburgerMenu.VtoggleOff();
                        
                        

                    }
                    hamburgerMenu.MenuActive = false;
                }
                else
                {


                    if (PlayerPrefs.HasKey("MenuHorz"))
                    {
                       
                           hamburgerMenu.HtoggleOn();
                        
                          

                    }
                    else
                    {
                        
                            hamburgerMenu.VtoggleOn();
                        
                          

                    }
                    hamburgerMenu.MenuActive = true;

                }
            }
        }



     //open both
        // else if (startingCoord.y < -30 + EndingCoord.y & startingCoord.x > 30 + EndingCoord.x)
        // {
        //     hamburgerMenu.VStable.SetActive(true);
        //     hamburgerMenu.HStable.SetActive(true);
        //     hamburgerMenu.vView.SetActive(true);
        //     hamburgerMenu.hView.SetActive(true);
        //     hamburgerMenu.vMenuAnimator.Play("Opening");
        //     hamburgerMenu.hMenuAnimator.Play("Opening");
        //     hamburgerMenu.MenuActive = true;

        // }

        else if (startingCoord.y < -20 + EndingCoord.y! & startingCoord.x < 20 + EndingCoord.x)
        {

            if (hamburgerMenu.HVactive)
            {

                hamburgerMenu.VandHtoggle();



            }
            else
            {



                //up
                if (PlayerPrefs.HasKey("MenuHorz"))
                {
                    // Debug.LogError("<color=#00ff00ff> up </color>");
                    hamburgerMenu.HtoggleOff();
                }
                hamburgerMenu.VtoggleOn();

                PlayerPrefs.DeleteKey("MenuHorz");
                hamburgerMenu.MenuActive = true;

            }



        }

        else if (startingCoord.x > 20 + EndingCoord.x)
        {
            if (hamburgerMenu.HVactive)
            {

                hamburgerMenu.VandHtoggle();



            }
            else
            {

                //left
                if (!PlayerPrefs.HasKey("MenuHorz"))
                {
                    Debug.LogError("<color=#00ff00ff> left </color>");
                    hamburgerMenu.VtoggleOff();
                }
                hamburgerMenu.HtoggleOn();
                PlayerPrefs.SetInt("MenuHorz", 1);
                hamburgerMenu.MenuActive = true;

            }



        }
       



    }
}
