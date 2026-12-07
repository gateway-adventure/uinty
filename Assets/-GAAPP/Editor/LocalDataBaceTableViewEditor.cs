using UnityEngine;
using UnityEditor;
using System.IO;

public class LocalDataBaceTableWindow : EditorWindow
{
    private LocalDataBaceTableViewSO tableAsset;
    private Vector2 scrollPos;

    [MenuItem("Window/Local Database Table Viewer")]
    public static void ShowWindow()
    {
        var window = GetWindow<LocalDataBaceTableWindow>("Local DB Table");
        window.minSize = new Vector2(400, 300);
    }

    // private void OnGUI()
    // {
    //     EditorGUILayout.Space();

    //     tableAsset = (LocalDataBaceTableViewSO)EditorGUILayout.ObjectField(
    //         "Table Asset",
    //         tableAsset,
    //         typeof(LocalDataBaceTableViewSO),
    //         false
    //     );

    //     if (tableAsset == null)
    //     {
    //         EditorGUILayout.HelpBox("Assign a LocalDataBaceTableViewSO asset to view/edit data.", MessageType.Info);
    //         return;
    //     }

    //     EditorGUILayout.Space();

    //     if (GUILayout.Button("🔄 Refresh From Disk"))
    //     {
    //         tableAsset.RefreshFromDisk();
    //         EditorUtility.SetDirty(tableAsset);
    //     }

    //     if (GUILayout.Button("💾 Save To Disk"))
    //     {
    //         tableAsset.SaveToDisk("Adventures");
    //     }

    //     if (GUILayout.Button("📂 Open Adventure File Location"))
    //     {
    //         string path = Path.Combine(Application.persistentDataPath, "adventures.json");
    //         string folderPath = Path.GetDirectoryName(path);

    //     #if UNITY_EDITOR_WIN
    //         System.Diagnostics.Process.Start("explorer.exe", folderPath.Replace("/", "\\"));
    //     #elif UNITY_EDITOR_OSX
    //         System.Diagnostics.Process.Start("open", folderPath);
    //     #else
    //         Debug.LogWarning("🚫 File explorer opening not supported on this platform.");
    //     #endif
    //     }




    //     EditorGUILayout.Space();
    //     EditorGUILayout.LabelField("Adventures", EditorStyles.boldLabel);

    //     scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

    //     if (tableAsset.runtimeView.adventuresList.Count == 0)
    //     {
    //         EditorGUILayout.HelpBox("No adventures found.", MessageType.None);
    //     }
    //     else
    //     {
    //         for (int i = 0; i < tableAsset.runtimeView.adventuresList.Count; i++)
    //         {
    //             var adv = tableAsset.runtimeView.adventuresList[i];
    //             EditorGUILayout.BeginVertical("box");
    //             adv.ID = EditorGUILayout.TextField("ID", adv.ID);
    //             adv.Name = EditorGUILayout.TextField("Name", adv.Name);

    //             if (GUILayout.Button("Remove"))
    //             {
    //                 tableAsset.runtimeView.adventuresList.RemoveAt(i);
    //                 tableAsset.SaveToDisk("Adventures");
    //                 break;
    //             }
    //             EditorGUILayout.EndVertical();
    //         }
    //     }

    //     EditorGUILayout.EndScrollView();

    //     EditorGUILayout.Space();

    //     if (GUILayout.Button("➕ Add Adventure"))
    //     {
    //         tableAsset.runtimeView.adventuresList.Add(new LocalAdventure { ID = "new_id", Name = "New Adventure" });
    //         tableAsset.SaveToDisk("A");
    //     }
    // }
}