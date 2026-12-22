using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// One-shot cleanup after deleting Assets/Photon (2026-12-22): the online runs on Unity's services now, but 81 prefabs
/// and scenes still carried PhotonView components, which turn into "missing script" entries once Photon is gone.
/// Strips every missing script from all prefabs and scenes. Safe to run again (it only removes what is already broken).
/// Batchmode: -executeMethod RemovePhotonLeftovers.RunThenBuildWebGL (cleans, then the normal web build).
/// </summary>
public static class RemovePhotonLeftovers
{
    [MenuItem("Tools/Ready Dash/Remove missing scripts (Photon leftovers)")]
    public static void Run()
    {
        int prefabs = 0, removed = 0;
        foreach (string path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            GameObject root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                int n = StripTree(root);
                if (n > 0) { PrefabUtility.SaveAsPrefabAsset(root, path); prefabs++; removed += n; }
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }

        int scenes = 0;
        foreach (string path in AssetDatabase.FindAssets("t:Scene", new[] { "Assets" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int n = scene.GetRootGameObjects().Sum(StripTree);
            if (n > 0) { EditorSceneManager.SaveScene(scene); scenes++; removed += n; }
        }
        AssetDatabase.SaveAssets();
        Debug.Log($"[RemovePhotonLeftovers] removed {removed} missing scripts in {prefabs} prefabs and {scenes} scenes");
    }

    /// <summary>Cleans the build too, so a batchmode run never ships a scene with missing scripts.</summary>
    public static void RunThenBuildWebGL()
    {
        Run();
        BuildWebGL.Build();
    }

    static int StripTree(GameObject root)
    {
        int n = 0;
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            // Nested prefab instances can't lose components here; their own prefab asset is cleaned in its own pass.
            if (PrefabUtility.IsPartOfPrefabInstance(t.gameObject) && !PrefabUtility.IsOutermostPrefabInstanceRoot(t.gameObject)
                && PrefabUtility.GetNearestPrefabInstanceRoot(t.gameObject) != root) continue;
            try { n += GameObjectUtility.RemoveMonoBehavioursWithMissingScript(t.gameObject); }
            catch (System.Exception e) { Debug.LogWarning($"[RemovePhotonLeftovers] skipped {t.name}: {e.Message}"); }
        }
        return n;
    }
}
