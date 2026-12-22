using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Review PNGs in Library/ReadyCaptures/ui: every screen in three window shapes and every skin in its poses. Saves no scene.</summary>
public static class OwrReadyUiCapture
{
    const string Dir = "Library/ReadyCaptures/ui";
    static readonly (int w, int h)[] Windows = { (720, 1280), (540, 1200), (768, 1024) };   // usual phone, narrow phone, tablet

    public static void CaptureAll()
    {
        Directory.CreateDirectory(Dir);
        foreach (var path in OwrReadyScenes.Scenes)
        {
            string[] shows = path.Contains("MainMenu") ? new[] { "Select Mode", "Switching Screen", "Leaderboard Panel", "NameInputPanel" }
                                                       : new[] { "", "Death Screen Panel", "Death Screen Panel+Continue Panel", "PauseScreen" };
            foreach (var show in shows)
                foreach (var (w, h) in Windows)
                {
                    EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
                    string name = show == "" ? "race" : show.Replace("+", "_");
                    Shoot(show.Split('+'), shows, w, h, $"{Dir}/{Path.GetFileNameWithoutExtension(path)}_{name}_{w}x{h}.png".Replace(' ', '-'));
                }
        }
        CaptureSkins();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        Debug.Log("[ReadyUi] captures OK");
    }

    static void Shoot(string[] show, string[] all, int w, int h, string file)
    {
        var exclusive = new HashSet<string>(all.SelectMany(a => a.Split('+')).Append("Loading Panel"));
        foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (exclusive.Contains(t.name)) t.gameObject.SetActive(show.Contains(t.name));
        var cam = Camera.main ?? Object.FindFirstObjectByType<Camera>();
        // The canvas takes the pixel size of its camera, so the texture has to be set first.
        var rt = new RenderTexture(w, h, 24); cam.targetTexture = rt;
        foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay))
        { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = cam.nearClipPlane + 0.1f; }
        Canvas.ForceUpdateCanvases(); cam.Render(); Canvas.ForceUpdateCanvases();
        Save(cam, rt, file);
    }

    static void Save(Camera cam, RenderTexture rt, string file)
    {
        cam.Render(); RenderTexture.active = rt;
        var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
        tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
        File.WriteAllBytes(file, tex.EncodeToPNG());
        cam.targetTexture = null; RenderTexture.active = null;
    }

    /// <summary>Every skin (rows) in the poses of the real animation (columns: idle, four of the run, jump, fall).</summary>
    public static void CaptureSkins()
    {
        const int perPage = 7;
        Directory.CreateDirectory(Dir);
        var poses = new[] { (RunnerAnimation.State.Idle, 0f), (RunnerAnimation.State.Run, 0f), (RunnerAnimation.State.Run, 0.25f), (RunnerAnimation.State.Run, 0.5f),
                            (RunnerAnimation.State.Run, 0.75f), (RunnerAnimation.State.Jump, 0f), (RunnerAnimation.State.Fallen, 0f) };
        var prefabs = Resources.LoadAll<GameObject>("PhotonPrefabs").Where(p => p.GetComponentInChildren<RunnerAnimation>(true)).OrderBy(p => p.name).ToList();
        for (int page = 0; page * perPage < prefabs.Count; page++)
        {
            EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat; RenderSettings.ambientLight = new Color(0.45f, 0.42f, 0.6f);
            var rows = prefabs.Skip(page * perPage).Take(perPage).ToList();
            for (int r = 0; r < rows.Count; r++)
                for (int c = 0; c < poses.Length; c++)
                {
                    var go = Object.Instantiate(rows[r], new Vector3(c * 1.7f, -r * 1.9f, 0), Quaternion.Euler(0, 40, 0));
                    go.GetComponentInChildren<RunnerAnimation>().Apply(RunnerAnimation.Evaluate(poses[c].Item1, poses[c].Item2));
                }
            var cam = Camera.main; cam.orthographic = true; cam.orthographicSize = 6.8f; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.12f, 0.1f, 0.3f);
            cam.transform.SetPositionAndRotation(new Vector3(5.1f, -5.2f, -20), Quaternion.identity);
            var rt = new RenderTexture(1200, 1300, 24); cam.targetTexture = rt;
            Save(cam, rt, $"{Dir}/skins_{page}.png");
            Debug.Log("[ReadyUi] skins " + page + ": " + string.Join(", ", rows.Select(p => p.name)));
        }
    }
}
