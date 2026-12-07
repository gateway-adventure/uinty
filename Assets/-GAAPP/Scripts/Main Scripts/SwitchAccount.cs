using UnityEngine;

public class SwitchAccount : MonoBehaviour
{

   public UserManager userManager;

  public void SignIn()
                       {
                        
       userManager.LocalSignIn(this.name);
                     
                      }

}
