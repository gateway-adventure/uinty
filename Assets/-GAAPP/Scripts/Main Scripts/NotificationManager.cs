using TMPro;
using UnityEngine;


public class NotificationManager : MonoBehaviour
{
    public GameObject notification;
    public GameObject notificationContaner;
    public GameObject CompleteTask;
    NotificationScript notificationScript;

    public void String(string S)
    {
        GameObject G = Instantiate(notification, notificationContaner.transform);
        notificationScript = G.GetComponent<NotificationScript>();
        G.name = S;
        G.GetComponentInChildren<TMP_Text>().text = S;
        notificationScript.DeleteWithrDelay(3f);
    }

    public void TestDelete(string Text, float DeleteDelay)
    {
        GameObject G = Instantiate(notification, notificationContaner.transform);
        notificationScript = G.GetComponent<NotificationScript>();
        G.name = Text;
        G.GetComponentInChildren<TMP_Text>().text = Text;

        notificationScript.DeleteWithrDelay(DeleteDelay);
    }




    public void CompleteTaskNote()
    {
        GameObject G = Instantiate(CompleteTask, notificationContaner.transform);
        notificationScript = G.GetComponent<NotificationScript>();
        notificationScript.DeleteWithrDelay(2f);
    }


}
