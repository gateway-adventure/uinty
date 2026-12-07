using UnityEngine;
using System.IO;
using System.Collections.Generic;
using System;

[CreateAssetMenu(fileName = "LocalDataBaceTableView", menuName = "Data/Local Table View")]
public class LocalDataBaceTableViewSO : ScriptableObject
{ }
//     public AdventureList runtimeView = new AdventureList();
//     [Header("Persistent Adventure Storage")]
//     public List<LocalAdventure> Adventures = new List<LocalAdventure>();

//     public void RefreshFromDisk()
//     {
//         string path = Path.Combine(Application.persistentDataPath, "adventures.json");
//         if (File.Exists(path))
//         {
//             string json = File.ReadAllText(path);
//             runtimeView = JsonUtility.FromJson<AdventureList>(json);
//             Debug.Log($"✅ Loaded {runtimeView.adventuresList.Count} adventures from {path}");
//         }
//         else
//         {
//             Debug.LogWarning($"⚠ adventures.json not found at {path}");
//             runtimeView.adventuresList.Clear();
//         }
//     }

//     public void SaveToDisk(String TableName)
//     {
//         string json = JsonUtility.ToJson(runtimeView, true);
//         string path = Path.Combine(Application.persistentDataPath, TableName+".json");
//         File.WriteAllText(path, json);
//         Debug.Log($"💾 Saved {runtimeView.adventuresList.Count} adventures to {path}");
//     }

    

//     public void AddAdventure(LocalAdventure adventure)
//     {
//         if (!runtimeView.adventuresList.Exists(a => a.ID == adventure.ID))
//         {
//             runtimeView.adventuresList.Add(adventure);
//             SaveToDisk("Adventures");
//             Debug.Log($"➕ Adventure '{adventure.Name}' added locally.");
//         }
//         else
//         {
//             Debug.Log($"ℹ Adventure '{adventure.Name}' already exists locally.");
//         }
//     }
// }

// [System.Serializable]
// public class AdventureList
// {
//     public List<LocalAdventure> adventuresList = new List<LocalAdventure>();
   

// }

// [System.Serializable]
// public class LocalAdventure
// {
//     public string ID;
//     public string Name;
//     public List<string> TaskIDs = new List<string>();

// }