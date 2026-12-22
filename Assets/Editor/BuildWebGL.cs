using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

// Invoked from command line: Unity.exe -batchmode -quit -executeMethod BuildWebGL.Build
// Builds using whatever scenes are already checked in File > Build Settings.
// Output folder name = file names (Ready Dash.loader.js...). Never reuse "Builds/One Way":
// old One Way.* files would get mixed into the Ready Dash upload.
// Optional: -buildOutput <folder>, for trying a branch without overwriting the build that gets published,
// and -defines A;B for test-only code (LagProbe).
public static class BuildWebGL
{
    public static void Build()
    {
        string outputPath = Argument("-buildOutput") ?? "E:/Users/Alejandro/Opal/Builds/Ready Dash";
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();

        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = outputPath,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
            extraScriptingDefines = (Argument("-defines") ?? "").Split(new[] { ';' }, System.StringSplitOptions.RemoveEmptyEntries)
        });

        if (report.summary.result != BuildResult.Succeeded)
        {
            Debug.LogError($"WebGL build failed: {report.summary.result}, errors: {report.summary.totalErrors}");
            EditorApplication.Exit(1);
            return;
        }

        Debug.Log($"WebGL build succeeded: {report.summary.totalSize} bytes at {outputPath}");
        EditorApplication.Exit(0);
    }

    static string Argument(string name)
    {
        string[] args = System.Environment.GetCommandLineArgs();
        int index = System.Array.IndexOf(args, name);
        return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
    }
}
