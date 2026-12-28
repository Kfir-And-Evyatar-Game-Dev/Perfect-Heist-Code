using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Editor-only build commands (Tools > Perfect Heist):
/// WebGL for itch.io (built into Builds/WebGL and zipped), with settings that
/// work on itch.io and in phone browsers.
/// </summary>
static class BuildTools
{
    const string WebGLFolder = "Builds/WebGL";
    const string WebGLZip = "Builds/PerfectHeist-WebGL.zip";

    static void UseItchWebGLSettings()
    {
        // itch.io serves files without special headers, so use Gzip with the
        // JavaScript fallback that unpacks the game in the browser.
        PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
        PlayerSettings.WebGL.decompressionFallback = true;
        PlayerSettings.WebGL.dataCaching = true;
        PlayerSettings.productName = "Perfect Heist";
    }

    [MenuItem("Tools/Perfect Heist/Build WebGL for itch.io")]
    static void BuildWebGL()
    {
        UseItchWebGLSettings();

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        if (scenes.Length == 0)
        {
            EditorUtility.DisplayDialog("Build WebGL", "The build scene list is empty.", "OK");
            return;
        }

        if (Directory.Exists(WebGLFolder)) Directory.Delete(WebGLFolder, true);

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = WebGLFolder,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Build WebGL", "The build failed. See the Console for details.", "OK");
            return;
        }

        // itch.io wants a zip with index.html at the top level.
        if (File.Exists(WebGLZip)) File.Delete(WebGLZip);
        ZipFile.CreateFromDirectory(WebGLFolder, WebGLZip, System.IO.Compression.CompressionLevel.Optimal, false);

        string full = Path.GetFullPath(WebGLZip);
        Debug.Log("WebGL build ready: " + full);
        EditorUtility.RevealInFinder(full);
        EditorUtility.DisplayDialog("Build WebGL",
            "Done!\n\nUpload this file to itch.io:\n" + full, "OK");
    }

    // The online co-op builds open on the home screen, and signing in to the cloud is optional.
    const string OnlineDefine = "ONLINE_HEIST_BUILD";
    const string OnlineWindowsFolder = "Builds/Heist-Coop-Windows", OnlineWindowsZip = "Builds/PerfectHeist-Online-Windows.zip";
    const string OnlineWebGLFolder = "Builds/Heist-Coop-WebGL", OnlineWebGLZip = "Builds/PerfectHeist-Online-WebGL.zip";
    const string DebugFolders = "*_DoNotShip";   // Unity's debugging files, not a part of the game

    [MenuItem("Tools/Perfect Heist/Build Online Co-op for Windows")]
    public static void BuildOnlineWindows() =>
        BuildOnline(BuildTarget.StandaloneWindows64, OnlineWindowsFolder, "/Perfect Heist.exe", OnlineWindowsZip);

    [MenuItem("Tools/Perfect Heist/Build Online Co-op for itch.io (WebGL)")]
    public static void BuildOnlineWebGL()
    {
        UseItchWebGLSettings();
        BuildOnline(BuildTarget.WebGL, OnlineWebGLFolder, "", OnlineWebGLZip);
    }

    /// <summary>Builds the game with online co-op and zips it. Without dialogs, so it also runs from the command line.</summary>
    static void BuildOnline(BuildTarget target, string folder, string executable, string zip)
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, true);
        Directory.CreateDirectory(folder);
        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .OrderBy(scene => Path.GetFileNameWithoutExtension(scene.path) == SceneFlow.MainMenuScene ? 0 : 1)
            .Select(scene => scene.path)
            .ToArray();

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = folder + executable,
            target = target,
            extraScriptingDefines = new[] { OnlineDefine }
        });

        if (report.summary.result != BuildResult.Succeeded)
            throw new System.InvalidOperationException("Online Co-op build failed: " + report.summary.result);

        foreach (string debug in Directory.GetDirectories(folder, DebugFolders)) Directory.Delete(debug, true);
        if (File.Exists(zip)) File.Delete(zip);
        ZipFile.CreateFromDirectory(folder, zip, System.IO.Compression.CompressionLevel.Optimal, false);
        Debug.Log("Online Co-op build ready: " + Path.GetFullPath(zip));
    }

    const string AndroidApk = "Builds/PerfectHeist.apk";

    /// <summary>
    /// Builds an installable APK (not an App Bundle), signed with Unity's debug key,
    /// which is enough to install it on a phone and to offer it as a download on itch.io.
    /// </summary>
    [MenuItem("Tools/Perfect Heist/Build Android APK")]
    static void BuildAndroid()
    {
        PlayerSettings.productName = "Perfect Heist";
        EditorUserBuildSettings.buildAppBundle = false;               // .apk, not .aab
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;

        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        Directory.CreateDirectory("Builds");
        if (File.Exists(AndroidApk)) File.Delete(AndroidApk);

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = AndroidApk,
            target = BuildTarget.Android,
            options = BuildOptions.None,
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            EditorUtility.DisplayDialog("Build Android", "The build failed. See the Console for details.", "OK");
            return;
        }

        string full = Path.GetFullPath(AndroidApk);
        Debug.Log("Android build ready: " + full);
        EditorUtility.RevealInFinder(full);
        EditorUtility.DisplayDialog("Build Android",
            "Done!\n\nInstall on the phone and upload to itch.io:\n" + full, "OK");
    }
}
