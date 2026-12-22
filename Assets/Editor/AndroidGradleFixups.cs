#if UNITY_ANDROID
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor.Android;
using UnityEngine;

/// <summary>
/// Patches the generated unityLibrary/build.gradle after Unity writes it.
/// Why: the Android Resolver (EDM) rewrites the repos/exclusions blocks of
/// mainTemplate.gradle whenever ad dependencies change, re-adding jcenter() (removed in
/// Gradle 9, Unity 6.3 fails with "Could not find method jcenter()") and dropping the
/// namespace line AGP 8+ requires. Fixing the generated file makes the build immune to that.
/// </summary>
public class AndroidGradleFixups : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 1000; // after other generators

    public void OnPostGenerateGradleAndroidProject(string unityLibraryPath)
    {
        string file = Path.Combine(unityLibraryPath, "build.gradle");
        if (!File.Exists(file))
        {
            Debug.LogWarning("[GradleFixups] build.gradle not found at " + file);
            return;
        }

        string text = File.ReadAllText(file);
        string fixedText = Regex.Replace(text, @"^\s*jcenter\(\)\s*$\r?\n?", "", RegexOptions.Multiline);
        if (!Regex.IsMatch(fixedText, @"^\s*namespace\s", RegexOptions.Multiline))
            fixedText = new Regex(@"^android\s*\{", RegexOptions.Multiline)
                .Replace(fixedText, "android {\n    namespace \"com.unity3d.player\"", 1); // first block only

        if (fixedText != text)
        {
            File.WriteAllText(file, fixedText);
            Debug.Log("[GradleFixups] Patched unityLibrary/build.gradle (jcenter/namespace)");
        }
    }
}
#endif
