// using System;
// using System.Text;
// using System.Threading.Tasks;
// using UnityEngine;
// using UnityEngine.Networking;
// using Newtonsoft.Json.Linq;
// using static Google;

// public class DriveBackendClient : MonoBehaviour
// {
//     private async Task<string> PostJson(string endpoint, string json)
//     {
//         string url = BackendConfig.BASE_URL + endpoint;

//         using (UnityWebRequest req = new UnityWebRequest(url, "POST"))
//         {
//             byte[] body = Encoding.UTF8.GetBytes(json);

//             req.uploadHandler = new UploadHandlerRaw(body);
//             req.downloadHandler = new DownloadHandlerBuffer();
//             req.SetRequestHeader("Content-Type", "application/json");

//             var operation = req.SendWebRequest();
//             while (!operation.isDone)
//                 await Task.Yield();

//             if (req.result != UnityWebRequest.Result.Success)
//             {
//                 Debug.LogError($"❌ Backend error ({endpoint}): {req.error}");
//                 return null;
//             }

//             Debug.Log($"✅ Backend response ({endpoint}): {req.downloadHandler.text}");
//             return req.downloadHandler.text;
//         }
//     }

//     public async Task<string> Push(string accessToken, string folderId, string fileName, string content)
//     {
//         var requestBody = new JObject
//         {
//             ["accessToken"] = accessToken,
//             ["folderId"] = folderId,
//             ["fileName"] = fileName,
//             ["content"] = content
//         };
        
//         return await PostJson("/api/push", requestBody.ToString());
//     }

//     public async Task<string> Pull(string accessToken, string folderId, string fileName)
//     {
//         var requestBody = new JObject
//         {
//             ["accessToken"] = accessToken,
//             ["folderId"] = folderId,
//             ["fileName"] = fileName
//         };
        
//         return await PostJson("/api/pull", requestBody.ToString());
//     }

//     public async Task<string> Delete(string accessToken, string folderId, string fileName)
//     {
//         var requestBody = new JObject
//         {
//             ["accessToken"] = accessToken,
//             ["folderId"] = folderId,
//             ["fileName"] = fileName
//         };
        
//         return await PostJson("/api/delete", requestBody.ToString());
//     }

//     public async Task<string> FindFolder(string accessToken, string parentFolderId, string folderName)
//     {
//         var requestBody = new JObject
//         {
//             ["accessToken"] = accessToken,
//             ["folderName"] = folderName
//         };
        
//         if (!string.IsNullOrEmpty(parentFolderId))
//         {
//             requestBody["parentFolderId"] = parentFolderId;
//         }
        
//         return await PostJson("/api/folders/find", requestBody.ToString());
//     }

//     public async Task<string> CreateFolder(string accessToken, string parentFolderId, string folderName)
//     {
//         var requestBody = new JObject
//         {
//             ["accessToken"] = accessToken,
//             ["folderName"] = folderName
//         };
        
//         if (!string.IsNullOrEmpty(parentFolderId))
//         {
//             requestBody["parentFolderId"] = parentFolderId;
//         }
        
//         return await PostJson("/api/folders/create", requestBody.ToString());
//     }

//     public async Task<string> DownloadPublicFile(string fileId)
//     {
//         var requestBody = new JObject
//         {
//             ["fileId"] = fileId
//         };
        
//         return await PostJson("/api/download", requestBody.ToString());
//     }


//     public async Task<string> RefreshToken(string clientId, string clientSecret, string refreshToken)
// {
//     var requestBody = new JObject
//     {
//         ["clientId"] = clientId,
//         ["clientSecret"] = clientSecret,
//         ["refreshToken"] = refreshToken
//     };
    
//     return await PostJson("/api/refresh-token", requestBody.ToString());
// }

// }
