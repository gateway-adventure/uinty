#if UNITY_IOS
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEditor.iOS.Xcode;

/// <summary>
/// iOS build step for Supabase Auth: links Security.framework (Keychain session storage) and
/// registers the OAuth callback URL scheme (<see cref="SupabaseAuth.MobileRedirectScheme"/>://).
/// </summary>
public static class iOSAuthPostProcess
{
    private const string SecurityFramework = "Security.framework";
    private const string UrlTypesKey = "CFBundleURLTypes";
    private const string UrlSchemesKey = "CFBundleURLSchemes";
    private const string UrlNameKey = "CFBundleURLName";
    private const string UrlName = "com.gatewayadventure.gaapp.auth";

    /// <summary>Runs after the Xcode project is generated.</summary>
    [PostProcessBuild(1001)]
    public static void OnPostprocessBuild(BuildTarget buildTarget, string path)
    {
        if (buildTarget != BuildTarget.iOS)
            return;

        string projectPath = PBXProject.GetPBXProjectPath(path);
        var project = new PBXProject();
        project.ReadFromFile(projectPath);
        project.AddFrameworkToProject(project.GetUnityFrameworkTargetGuid(), SecurityFramework, false);
        project.WriteToFile(projectPath);

        string plistPath = Path.Combine(path, "Info.plist");
        var plist = new PlistDocument();
        plist.ReadFromFile(plistPath);

        PlistElementArray urlTypes = plist.root[UrlTypesKey]?.AsArray() ?? plist.root.CreateArray(UrlTypesKey);
        foreach (PlistElement urlType in urlTypes.values)
        {
            PlistElement schemes = urlType.AsDict()[UrlSchemesKey];
            if (schemes == null)
                continue;
            foreach (PlistElement scheme in schemes.AsArray().values)
                if (scheme.AsString() == SupabaseAuth.MobileRedirectScheme)
                    return;
        }

        PlistElementDict authUrlType = urlTypes.AddDict();
        authUrlType.SetString(UrlNameKey, UrlName);
        authUrlType.CreateArray(UrlSchemesKey).AddString(SupabaseAuth.MobileRedirectScheme);
        plist.WriteToFile(plistPath);
    }
}
#endif
