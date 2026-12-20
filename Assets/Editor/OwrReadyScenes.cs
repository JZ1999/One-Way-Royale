using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ready Games re-theme of the scenes and UI of One Way Royale (style guide v1, approved 2026-12-17).
/// Only visuals change: camera background, ambient light, roadside tree lines, uGUI sprites/colors,
/// glowing lime curbs on the track. Gameplay objects, scripts and references are untouched.
/// Run after OwrReadyArt.ApplyAll (needs its material and meshes).
/// Batchmode: -executeMethod OwrReadyScenes.ThemeAll, then OwrReadyScenes.Capture for review PNGs.
/// </summary>
public static class OwrReadyScenes
{
    static readonly string[] Scenes = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Offline Game.unity", "Assets/Scenes/MultiPlayerMode.unity" };
    static readonly string[] UiPrefabs = { "Assets/Prefabs/UI/BackButtom.prefab", "Assets/Prefabs/UI/Leaderboard Row.prefab",
                                           "Assets/Prefabs/UI/Name Player.prefab", "Assets/Prefabs/Mute Button.prefab",
                                           "Assets/Prefabs/Online/Lobby.prefab" };
    const string UiDir = OwrReadyArt.ArtDir + "/UI";
    // UI font: Alejandro asked for a more legible font than the pixel one (2026-12-17).
    // LiberationSans ships with TextMesh Pro (no download). To switch to Montserrat later, only change these two paths.
    const string UiFontTtf = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
    const string UiFontTmp = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    const string CaptureDir = "Library/ReadyCaptures";   // outside Assets: review images, not game content

    static readonly Color Void = new Color32(0x05, 0x00, 0x33, 0xFF);
    static readonly Color Lime = new Color32(0xAA, 0xFF, 0x00, 0xFF);
    static readonly string[] TreeMeshes = { "ready_palm_lime", "ready_tree_pink", "ready_palm_cyan", "ready_tree_yellow", "ready_palm_pink", "ready_tree_green", "ready_tree_lime", "ready_palm_green" };

    /// <summary>Full pipeline for batchmode: prefabs, scenes/UI, then review captures.</summary>
    public static void RunAll() { OwrReadyArt.ApplyAll(); ThemeAll(); Capture(); }

    [MenuItem("OWR/Ready Art/Theme Scenes + UI")]
    public static void ThemeAll()
    {
        SetupSprites();
        var mat = OwrReadyArt.SetupMaterial();
        AddTrackCurbs();
        SetDebuffIcons();
        foreach (var path in UiPrefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { ThemeUi(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        foreach (var path in Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            ThemeCameraAndLight();
            ThemeTreeLines(mat);
            foreach (var root in scene.GetRootGameObjects()) ThemeUi(root);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ReadyScenes] themed " + path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[ReadyScenes] OK");
    }

    // ------------------------------------------------------------------ sprites
    static void SetupSprites()
    {
        AssetDatabase.Refresh();
        foreach (var file in Directory.GetFiles(UiDir, "*.png"))
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath(file.Replace('\\', '/'));
            ti.textureType = TextureImporterType.Sprite; ti.mipmapEnabled = false; ti.alphaIsTransparency = true;
            string n = Path.GetFileNameWithoutExtension(file);
            ti.filterMode = n.StartsWith("icon_") ? FilterMode.Point : FilterMode.Bilinear;   // pixel icon stays crisp
            // 9-slice borders (L, B, R, T): buttons have an 8 px shadow at the bottom.
            ti.spriteBorder = n.StartsWith("btn_") ? new Vector4(28, 36, 28, 28) : n.StartsWith("icon_") ? Vector4.zero : new Vector4(30, 30, 30, 30);
            ti.SaveAndReimport();
        }
    }

    static Sprite Sprite(string name) => AssetDatabase.LoadAssetAtPath<Sprite>($"{UiDir}/{name}.png")
                                         ?? throw new FileNotFoundException("sprite " + name);

    /// <summary>HUD icon of each power-up (Debuff.logo). nameDebuff stays "mud": it is the network message id.</summary>
    static void SetDebuffIcons()
    {
        var mud = AssetDatabase.LoadAssetAtPath<Debuff>("Assets/Scripts/Debuff/ScriptableObjects/MudDebuff 1.asset")
                  ?? throw new FileNotFoundException("MudDebuff 1.asset");
        mud.logo = Sprite("icon_lag"); mud.description = "LAG: frena al rival que pasa por la zona";
        EditorUtility.SetDirty(mud);
    }

    // ------------------------------------------------------------------ camera, light, trees, track
    static void ThemeCameraAndLight()
    {
        foreach (var cam in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Void;
            EditorUtility.SetDirty(cam);
        }
        // Flat lavender ambient keeps voxel shadows readable on the dark navy floor.
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color32(0x44, 0x3C, 0x80, 0xFF);
        RenderSettings.fog = false;
        foreach (var l in Object.FindObjectsByType<Light>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (l.type == LightType.Directional) { l.color = new Color32(0xFF, 0xF4, 0xF8, 0xFF); EditorUtility.SetDirty(l); }
    }

    /// <summary>Roadside "Tree Line"/"Tree Collection" objects: each old tree renderer becomes a neon tree or palm.</summary>
    static void ThemeTreeLines(Material mat)
    {
        var containers = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID)
            .Where(t => t.name.StartsWith("Tree Line") || t.name.StartsWith("Tree Collection")).ToList();
        // Only top-level containers: nested ones are covered by their parent.
        containers = containers.Where(c => !containers.Any(o => o != c && c.IsChildOf(o))).ToList();
        int k = 0;
        foreach (var c in containers)
            foreach (var r in c.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.name != "ReadyVisual").ToList())
            {
                var mesh = OwrReadyArt.LoadMesh(TreeMeshes[k++ % TreeMeshes.Length]);
                OwrReadyArt.SwapVisual(r.gameObject, mesh, mat, OwrReadyArt.Fit.Height, (k * 37) % 360, 1f);
                EditorUtility.SetDirty(r.gameObject);
            }
        Debug.Log($"[ReadyScenes] trees swapped: {k}");
    }

    /// <summary>Glowing lime curbs on both edges of the track piece (visual only: no colliders).</summary>
    static void AddTrackCurbs()
    {
        const string prefab = "Assets/Prefabs/Path Object.prefab";
        var curbMat = AssetDatabase.LoadAssetAtPath<Material>(OwrReadyArt.ArtDir + "/ReadyCurb.mat");
        if (curbMat == null) { curbMat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(curbMat, OwrReadyArt.ArtDir + "/ReadyCurb.mat"); }
        curbMat.color = Lime; curbMat.EnableKeyword("_EMISSION"); curbMat.SetColor("_EmissionColor", Lime * 0.9f);
        EditorUtility.SetDirty(curbMat);

        var root = PrefabUtility.LoadPrefabContents(prefab);
        try
        {
            var path = root.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == "Path")
                       ?? throw new System.Exception("Path child not found in " + prefab);
            foreach (var old in path.Cast<Transform>().Where(t => t.name.StartsWith("ReadyCurb")).ToList()) Object.DestroyImmediate(old.gameObject);
            foreach (float side in new[] { -1f, 1f })
            {
                var curb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                curb.name = "ReadyCurb"; Object.DestroyImmediate(curb.GetComponent<Collider>());  // never affect gameplay physics
                curb.GetComponent<MeshRenderer>().sharedMaterial = curbMat;
                curb.transform.SetParent(path, false);
                curb.transform.localPosition = new Vector3(side * 0.49f, 0.02f, 0);   // Path is a unit cube scaled (2, 0.5, 2)
                curb.transform.localScale = new Vector3(0.04f, 1.02f, 1f);
            }
            PrefabUtility.SaveAsPrefabAsset(root, prefab);
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    // ------------------------------------------------------------------ uGUI
    /// <summary>Button color by role, read from the GameObject name (keeps the meaning of each button consistent).</summary>
    static string ButtonFace(string name)
    {
        string n = name.ToLowerInvariant();
        if (new[] { "close", "cancel", "back", "return", "menu", "pause", "exit" }.Any(n.Contains)) return "btn_pink";
        if (new[] { "online", "room", "search", "random", "create", "battle", "lobby", "select" }.Any(n.Contains)) return "btn_cyan";
        if (new[] { "coin", "leader", "unlock", "reward", "get", "switch", "char" }.Any(n.Contains)) return "btn_yellow";
        if (new[] { "play", "ready", "continue", "resume", "restart", "jump", "tap", "start" }.Any(n.Contains)) return "btn_lime";
        return "btn_indigo";
    }

    static void ThemeUi(GameObject root)
    {
        foreach (var img in root.GetComponentsInChildren<Image>(true))
        {
            if (img.sprite == null) continue;                       // plain color quads (fades) keep working as-is
            string sp = img.sprite.name;
            var button = img.GetComponent<Button>();
            if (sp.Contains("bitcoin")) { img.sprite = Sprite("icon_coin"); img.preserveAspect = true; }
            // Default Unity sprites, or our own from a previous run (re-runs must re-evaluate the role).
            else if (button != null && (sp == "UISprite" || sp == "Background" || sp.StartsWith("btn_"))) Set(img, Sprite(ButtonFace(img.name)), Color.white);
            else if (sp == "InputFieldBackground" || sp == "field") Set(img, Sprite("field"), Color.white);
            else if (sp == "Background" || sp == "UISprite" || sp == "panel") Set(img, Sprite("panel"), new Color(1, 1, 1, img.color.a));
            else continue;
            EditorUtility.SetDirty(img);
        }
        foreach (var b in root.GetComponentsInChildren<Button>(true))
        {
            // Arcade feel: slightly darker when pressed, no default grey tint.
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = Color.white;
            cb.pressedColor = new Color(0.8f, 0.8f, 0.85f); cb.selectedColor = Color.white;
            cb.disabledColor = new Color(1f, 1f, 1f, 0.55f);   // e.g. Online before Photon connects: faded, not muddy grey
            b.colors = cb;
            EditorUtility.SetDirty(b);
        }
        var font = AssetDatabase.LoadAssetAtPath<Font>(UiFontTtf) ?? throw new FileNotFoundException(UiFontTtf);
        var tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UiFontTmp) ?? throw new FileNotFoundException(UiFontTmp);
        foreach (var t in root.GetComponentsInChildren<Text>(true))
        {
            // Pixel font metrics were narrower: best fit (capped at the designed size) keeps labels inside their boxes.
            if (!t.resizeTextForBestFit) { t.resizeTextMaxSize = t.fontSize; t.resizeTextMinSize = Mathf.Min(12, t.fontSize); t.resizeTextForBestFit = true; }
            // Best fit only shrinks text when it wraps and truncates (Overflow modes ignore it).
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            if (FitLabelToButton(t.rectTransform))
            {   // Some labels already had best fit with max 199: cap it so two lines fit the button height.
                t.resizeTextForBestFit = true; t.resizeTextMinSize = 12;
                t.resizeTextMaxSize = Mathf.Max(14, Mathf.RoundToInt(t.rectTransform.rect.height * (t.text.Length <= 3 ? 0.9f : 0.42f)));  // short glyphs ("II") fill the button
            }
            t.font = font; t.fontStyle = FontStyle.Bold;
            t.color = TextColor(t.transform, t.color); EditorUtility.SetDirty(t);
        }
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            if (!t.enableAutoSizing) { t.fontSizeMax = t.fontSize; t.fontSizeMin = Mathf.Min(12, t.fontSize); t.enableAutoSizing = true; }
            if (FitLabelToButton(t.rectTransform)) { t.enableAutoSizing = true; t.fontSizeMin = 12; t.fontSizeMax = Mathf.Max(14, t.rectTransform.rect.height * (t.text.Length <= 3 ? 0.9f : 0.42f)); }
            t.font = tmpFont; t.fontStyle |= FontStyles.Bold;
            t.color = TextColor(t.transform, t.color); EditorUtility.SetDirty(t);
        }
    }

    /// <summary>Label boxes were bigger than their buttons (fine for the old pixel font); fit them inside with padding
    /// so auto-size can shrink long labels like "Switch Characters". Skips labels nested deeper (custom layouts).</summary>
    static bool FitLabelToButton(RectTransform rt)
    {
        var parent = rt.parent ? rt.parent.GetComponent<Button>() : null;
        if (parent == null) return false;
        // Small icon-like buttons (pause "II"): thin padding, or the glyph gets squeezed out.
        var pr = ((RectTransform)parent.transform).rect;
        bool small = pr.width < 200 || pr.height < 90;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = small ? new Vector2(4, 8) : new Vector2(18, 16);            // bottom pad covers the 8 px shadow
        rt.offsetMax = small ? new Vector2(-4, -4) : new Vector2(-18, -10);
        EditorUtility.SetDirty(rt);
        return true;
    }

    static void Set(Image img, Sprite s, Color c) { img.sprite = s; img.type = Image.Type.Sliced; img.color = c; }

    /// <summary>Dark text on bright buttons; old dark text elsewhere becomes white (backgrounds are now dark).</summary>
    static Color TextColor(Transform t, Color current)
    {
        var button = t.GetComponentInParent<Button>(true);
        if (button != null && button.image != null && button.image.sprite != null && button.image.sprite.name.StartsWith("btn_")
            && button.image.sprite.name != "btn_indigo")
            return new Color(Void.r, Void.g, Void.b, current.a);
        float lum = 0.299f * current.r + 0.587f * current.g + 0.114f * current.b;
        return lum < 0.35f ? new Color(1, 1, 1, current.a) : current;
    }

    // ------------------------------------------------------------------ review captures
    /// <summary>Renders each scene (UI included) to Library/ReadyCaptures/*.png without saving the scene.</summary>
    [MenuItem("OWR/Ready Art/Capture Review PNGs")]
    public static void Capture()
    {
        Directory.CreateDirectory(CaptureDir);
        foreach (var path in Scenes)
        {
            EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            // Overlays that cover the view at edit time (fades, death/pause screens) are hidden for the capture only.
            foreach (var t in Object.FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (new[] { "Loading Panel", "Death Screen Panel", "Continue Panel", "PauseScreen", "Switching Screen" }.Contains(t.name))
                    t.gameObject.SetActive(false);
            var holder = GameObject.Find("ModelHolder");
            if (holder != null)
            {
                Object.Instantiate(Resources.Load<GameObject>("PhotonPrefabs/chr_costume1"), holder.transform);
                // Show the LAG power-up a few meters ahead of the runner to review its in-game scale.
                var lag = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Debuffs/Mud.prefab");
                var hg = GameObject.Find("HazardGenerator");   // hazards spawn there and travel to the runner: put LAG on that line
                var dir = hg ? Vector3.ProjectOnPlane(hg.transform.position - holder.transform.position, Vector3.up).normalized : Vector3.forward;
                var lagGo = Object.Instantiate(lag, holder.transform.position + dir * 6f, lag.transform.rotation);
                var vis = lagGo.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r => r.enabled);
                Debug.Log($"[ReadyScenes] capture LAG at {lagGo.transform.position}, visual bounds {(vis ? vis.bounds.ToString() : "none")}, runner {holder.transform.position}, cam {Camera.main?.transform.position}");
            }
            var cam = Camera.main ?? Object.FindFirstObjectByType<Camera>();
            foreach (var cv in Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None).Where(c => c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay))
            { cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = cam.nearClipPlane + 0.1f; }
            var rt = new RenderTexture(720, 1280, 24);
            cam.targetTexture = rt; Canvas.ForceUpdateCanvases(); cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(720, 1280, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 720, 1280), 0, 0); tex.Apply();
            File.WriteAllBytes($"{CaptureDir}/{Path.GetFileNameWithoutExtension(path)}.png", tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null;
            Debug.Log("[ReadyScenes] captured " + path);
        }
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);   // drop capture-only changes, never saved
    }
}
