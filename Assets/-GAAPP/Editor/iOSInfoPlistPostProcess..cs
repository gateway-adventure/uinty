
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

public class iOSInfoPlistPostProcess
{
    [PostProcessBuild(1000)]
    public static void OnPostprocessBuild(
        BuildTarget buildTarget,
        string path)
    {
        if (buildTarget != BuildTarget.iOS)
            return;

        string plistPath = Path.Combine(path, "Info.plist");

        PlistDocument plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        plist.root.SetString(
            "NSPhotoLibraryUsageDescription",
            "GAAPP uses access to your photo library so you can select images to use when creating and customizing your adventures. For example, you can choose a photo from your library to use as an adventure image or as part of a task or puzzle."
        );

        plist.WriteToFile(plistPath);
    }
}
