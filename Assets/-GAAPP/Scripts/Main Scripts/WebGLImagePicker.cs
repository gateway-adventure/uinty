using UnityEngine;
using System.Runtime.InteropServices;
using System;

public class WebGLImagePicker : MonoBehaviour
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void OpenFileDialog(string gameObjectName, string functionName);
#endif

    private static WebGLImagePicker instance;
    private Action<Texture2D> currentCallback;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Initialize()
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (instance == null)
        {
            GameObject go = new GameObject("WebGLImagePicker");
            instance = go.AddComponent<WebGLImagePicker>();
            DontDestroyOnLoad(go);
            Debug.Log("WebGLImagePicker created on startup");
        }
#endif
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Debug.Log("Destroying duplicate WebGLImagePicker");
            Destroy(gameObject);
            return;
        }
        
        if (instance == null)
        {
            instance = this;
            
            if (transform.parent != null)
            {
                transform.SetParent(null);
            }
            
            DontDestroyOnLoad(gameObject);
            Debug.Log("WebGLImagePicker initialized");
        }
    }

    public static void PickImage(Action<Texture2D> callback)
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        if (instance == null)
        {
            Initialize();
        }
        
        instance.currentCallback = callback;
        Debug.Log("Opening file dialog...");
        OpenFileDialog("WebGLImagePicker", "OnImageSelected");
#else
        Debug.LogWarning("WebGLImagePicker only works in WebGL builds");
        callback?.Invoke(null);
#endif
    }

    public void OnImageSelected(string base64Data)
    {
        Debug.Log($"OnImageSelected called. Data length: {(string.IsNullOrEmpty(base64Data) ? 0 : base64Data.Length)}");
        
        if (string.IsNullOrEmpty(base64Data))
        {
            Debug.Log("Image selection canceled");
            currentCallback?.Invoke(null);
            return;
        }

        try
        {
            byte[] imageBytes = Convert.FromBase64String(base64Data);
            Debug.Log($"Decoded {imageBytes.Length} bytes");
            
           Texture2D texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            if (texture.LoadImage(imageBytes))
            {
                Debug.Log($"Image loaded successfully: {texture.width}x{texture.height}");
                currentCallback?.Invoke(texture);
            }
            else
            {
                Debug.LogError("Failed to load image from bytes");
                currentCallback?.Invoke(null);
            }
        }
        catch (Exception e)
        {
            Debug.LogError($"Failed to process image: {e.Message}\n{e.StackTrace}");
            currentCallback?.Invoke(null);
        }
    }
}
