using UnityEngine;
using UnityEngine.Networking;
using System.Threading.Tasks;
using System.IO;

using UnityEngine.UI;


public class Cloudinary : MonoBehaviour
{

   public UserManager userManager;
   public NotificationManager notificationManager;
    private const string CLOUD_NAME = "dcqr9956p";
    private const string UPLOAD_PRESET = "unity_unsigned";
    private const string BASE_URL = "https://res.cloudinary.com/dcqr9956p/image/upload/v1765822637/";
    private const string UPLOAD_URL = "https://api.cloudinary.com/v1_1/dcqr9956p/image/upload";

    public async Task Pull_Image(string ID)
    {
        notificationManager.String($"Downloading image '{ID}'...");

        using (UnityWebRequest www = UnityWebRequestTexture.GetTexture($"{BASE_URL}{ID}.png"))
        {
            var operation = www.SendWebRequest();
            
            while (!operation.isDone)
            {
                await Task.Yield();
            }

            if (www.result == UnityWebRequest.Result.Success)
            {
                Texture2D texture = DownloadHandlerTexture.GetContent(www);
                
                byte[] imageBytes = texture.EncodeToPNG();
                
                string savePath = Path.Combine(Application.persistentDataPath, "Images", ID + ".png");
                
                string directoryPath = Path.GetDirectoryName(savePath);
                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                }
                
                File.WriteAllBytes(savePath, imageBytes);
                
                Debug.Log($"Image saved successfully to: {savePath}");
                notificationManager.String($"Image '{ID}' downloaded");
            }
            else
            {
                Debug.LogError($"Failed to download image: {www.error}");
                notificationManager.String($"Image download failed: '{ID}'");
            }
        }
    }








public async Task Pull_Profile(string ID)
{   print("first");
   await Pull_Image(ID + "-profile");
        {
             userManager.Users_Pull_Image();
                print("seconted");
        }
   
 
    

}













public async void Image_Push(Image uiImage, string fileName)
{
    if (uiImage == null || uiImage.sprite == null)
    {
        Debug.LogError("UI Image or Sprite is null");
        return;
    }

    notificationManager.String($"Uploading image '{fileName}'...");

    // Convert Sprite → Texture2D
    Texture2D texture = uiImage.sprite.texture;

    byte[] imageBytes = texture.EncodeToPNG();

    WWWForm form = new WWWForm();
    form.AddField("upload_preset", UPLOAD_PRESET);
    form.AddBinaryData("file", imageBytes, fileName + ".png", "image/png");
    form.AddField("public_id", fileName);

    using (UnityWebRequest www = UnityWebRequest.Post(UPLOAD_URL, form))
    {
        var operation = www.SendWebRequest();

        while (!operation.isDone)
        {
            await Task.Yield();
        }

        if (www.result == UnityWebRequest.Result.Success)
        {
            Debug.Log("Image uploaded successfully!");
            Debug.Log(www.downloadHandler.text);
            notificationManager.String($"Image '{fileName}' uploaded");
        }
        else
        {
            Debug.LogError($"Upload failed: {www.error}");
            Debug.LogError(www.downloadHandler.text);
            notificationManager.String($"Image upload failed: '{fileName}'");
        }
    }
}

}
