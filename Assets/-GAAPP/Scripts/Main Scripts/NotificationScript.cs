using UnityEngine;

public class NotificationScript : MonoBehaviour
{

  public GameObject self;


  // Start is called once before the first execution of Update after the MonoBehaviour is created
  void Start()
  {
   

  }
  public System.Collections.IEnumerator DeleteWithrDelayCo(float delay)
  {
    yield return new WaitForSeconds(delay);
    Destroy(this.gameObject);

  }



  public void DestroyGameObject(GameObject G)
  {
    Destroy(self);
  }
  

   public void DeleteWithrDelay(float F)
  {
   StartCoroutine(DeleteWithrDelayCo(F));
  }


}
