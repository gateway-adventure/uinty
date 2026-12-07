using UnityEngine;

public class PlatformManager : MonoBehaviour
{
    public NotificationManager notificationManager;
   public  void SaveWhatAmIRunningOn()
    {

        // Get system info
        string platform = Application.platform.ToString();
        string deviceModel = SystemInfo.deviceModel;
        string OS = SystemInfo.operatingSystem;
        string deviceName = SystemInfo.deviceName;
        string deviceType = SystemInfo.deviceType.ToString();
        string operatingSystemFamily = SystemInfo.operatingSystemFamily.ToString();
        string processorManufacturer = SystemInfo.processorManufacturer;

        // Save to PlayerPrefs
        PlayerPrefs.SetString("Platform", platform);
        PlayerPrefs.SetString("DeviceModel", deviceModel);
        PlayerPrefs.SetString("OS", OS);
        PlayerPrefs.SetString("DeviceName", deviceName);
        PlayerPrefs.SetString("DeviceType", deviceType);
        PlayerPrefs.SetString("OSFamily", operatingSystemFamily);
        PlayerPrefs.SetString("ProcessorManufacturer", processorManufacturer);





        switch (deviceType)
        {

             case "Desktop":

                if (Application.isMobilePlatform)
                {
                     // PlayerPrefs.SetInt("referenceResolution",2000);  
                     PlayerPrefs.SetFloat("Adventure Board Slider Value", 150f); 
                }
                else
                {
                       PlayerPrefs.SetInt("referenceResolution",2000);  
                     PlayerPrefs.SetFloat("Adventure Board Slider Value", 300f); 
                }
                   
                break;

            case "Handheld":
                       PlayerPrefs.SetFloat(("Adventure Board Slider Value"), 200f); 
                break;
          
            case "Console":
                       PlayerPrefs.SetFloat(("Adventure Board Slider Value"), 200f); 

                break;


                
            default:
                Debug.Log($"Unknown: {operatingSystemFamily}");
                break;
        }
    




    
    }






  


    public void noteWhatAmIRunningOn()
    {
      
     // Optional: print to verify (using notificationManager)
notificationManager.String("Platform : " + PlayerPrefs.GetString("Platform"));
notificationManager.String("Device Model : " + PlayerPrefs.GetString("DeviceModel"));
notificationManager.String("OS : " + PlayerPrefs.GetString("OS"));
notificationManager.String("Device Name : " + PlayerPrefs.GetString("DeviceName"));
notificationManager.String("Device Type : " + PlayerPrefs.GetString("DeviceType"));
notificationManager.String("OS Family : " + PlayerPrefs.GetString("OSFamily"));
notificationManager.String("Processor Manufacturer : " + PlayerPrefs.GetString("ProcessorManufacturer"));

    }
}
