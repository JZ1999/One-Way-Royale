using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ready Games re-theme of One Way Royale (approved by Alejandro, 2026-12-17).
/// Swaps the VISUALS of existing prefabs for the voxel meshes exported by
/// docs/store/graphics/src/ready_game_assets.py, without touching gameplay:
/// old MeshRenderers are only disabled (colliders, scripts, PhotonViews, animators stay),
/// and a child "ReadyVisual" is added, fitted to the old art's bounds.
/// Idempotent: re-running replaces the previous ReadyVisual.
/// Batchmode: Unity -batchmode -quit -projectPath . -executeMethod OwrReadyArt.ApplyAll
/// </summary>
public static class OwrReadyArt
{
    internal const string ArtDir = "Assets/Art/Ready";
    const string ModelsDir = ArtDir + "/Models";
    const string MaterialPath = ArtDir + "/ReadyPalette.mat";
    const string VisualName = "ReadyVisual";

    /// <summary>How the new mesh is sized: against the old art's bounds, or a fixed scale (same size for a whole family).
    /// Decal = footprint size, but sits on the prefab origin (track surface), not on the old art's bounds.</summary>
    internal enum Fit { Height, Footprint, Fixed, Decal }

    struct Job
    {
        public string prefab, mesh; public Fit fit; public float yaw, scale;
        public Job(string p, string m, Fit f, float y = 0f, float s = 1f) { prefab = p; mesh = m; fit = f; yaw = y; scale = s; }
    }

    // Fixed scales (mesh voxel space -> meters). Old MMMM art had very different heights per prop
    // (guitar case vs statue), so fitting each one made the neon decor look random.
    const float CharacterScale = 0.5f;   // Ready Gamer body is 22 vox -> ~1.1 m, same as the old ~1.1 m capsule
    const float DecorScale = 1.1f;       // big trees/palms like the old tree lines

    // Blender builds faces toward -Y; the FBX export maps that to Unity -Z.
    // MMMM characters face -Z too (they look at the menu camera), so no yaw is needed.
    // DON'T change without checking the menu: in-game the camera sees their back on purpose.
    const float CharacterYaw = 0f;

    static IEnumerable<Job> Jobs()
    {
        // 21 selectable characters: prefab names stay (PlayerPrefs + Photon load them by name).
        foreach (var fbx in Directory.GetFiles(ModelsDir, "ready_chr_*.fbx"))
        {
            string chr = Path.GetFileNameWithoutExtension(fbx).Substring("ready_".Length);
            yield return new Job($"Assets/Resources/PhotonPrefabs/{chr}.prefab", Path.GetFileNameWithoutExtension(fbx), Fit.Fixed, CharacterYaw, CharacterScale);
        }
        yield return new Job("Assets/Prefabs/Coins/Coin Variant.prefab", "ready_coin", Fit.Footprint);
        yield return new Job("Assets/Prefabs/Hazards/obj_fountain.prefab", "ready_crate", Fit.Height);
        yield return new Job("Assets/Prefabs/Hazards/obj_stretcher.prefab", "ready_barrier", Fit.Footprint);
        yield return new Job("Assets/Prefabs/Hazards/obj_table1.prefab", "ready_cone", Fit.Height);
        // "mud" debuff = LAG power-up (same gameplay id, new look). Footprint keeps the old trigger size.
        yield return new Job("Assets/Prefabs/Debuffs/Mud.prefab", "ready_lag", Fit.Decal);
        // Decor: 15 street props become neon trees, palms and arcade cabinets (round-robin).
        string[] decor = { "ready_tree_lime", "ready_palm_green", "ready_arcade_cyan", "ready_tree_pink", "ready_palm_lime",
                           "ready_tree_cyan", "ready_arcade_pink", "ready_palm_pink", "ready_tree_yellow", "ready_palm_cyan",
                           "ready_arcade_lime", "ready_tree_green", "ready_palm_yellow", "ready_tree_lime", "ready_palm_green" };
        var decorPrefabs = Directory.GetFiles("Assets/Prefabs/DecorObjects", "*.prefab").OrderBy(p => p).ToArray();
        for (int i = 0; i < decorPrefabs.Length; i++)
            yield return new Job(decorPrefabs[i].Replace('\\', '/'), decor[i % decor.Length], Fit.Fixed, 0f, DecorScale);
    }

    [MenuItem("OWR/Ready Art/Apply All")]
    public static void ApplyAll()
    {
        SetupImports();
        var mat = SetupMaterial();
        var failed = new List<string>();
        foreach (var job in Jobs())
        {
            try { if (IsCharacter(job)) ApplyCharacter(job, mat); else ApplyVisual(job, mat); }
            catch (System.Exception e) { failed.Add(job.prefab); Debug.LogError($"[ReadyArt] FAILED {job.prefab}: {e.Message}"); }
        }
        RecolorSharedMaterials();
        AssetDatabase.SaveAssets();
        if (failed.Count > 0)
        {
            Debug.LogError("[ReadyArt] FAILED: " + string.Join(", ", failed));
            if (Application.isBatchMode) EditorApplication.Exit(1);   // make batch runs fail loudly
            return;
        }
        Debug.Log("[ReadyArt] OK all prefabs");
    }

    static bool IsCharacter(Job job) => job.mesh.StartsWith("ready_chr_");

    /// <summary>Only the 21 characters: used when the skins change and the rest of the art does not.</summary>
    [MenuItem("OWR/Ready Art/Apply Characters")]
    public static void ApplyCharacters()
    {
        SetupImports("ready_chr_*.fbx");
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null) mat = SetupMaterial();
        foreach (var job in Jobs().Where(IsCharacter)) ApplyCharacter(job, mat);   // any error stops the batch
        AssetDatabase.SaveAssets();
        Debug.Log("[ReadyArt] OK characters");
    }

    /// <summary>
    /// Characters come as five parts (body, legs, hands) so RunnerAnimation can move them. The model has its feet
    /// at its origin, under its center: that point goes on the floor of the old art.
    /// </summary>
    static void ApplyCharacter(Job job, Material mat)
    {
        var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsDir}/{job.mesh}.fbx");
        if (model == null) throw new FileNotFoundException(job.mesh);
        var root = PrefabUtility.LoadPrefabContents(job.prefab);
        try
        {
            // First the usual swap, with any part: it hides the old art and sets scale and rotation.
            float s = SwapVisual(root, model.GetComponentInChildren<MeshFilter>().sharedMesh, mat, job.fit, job.yaw, job.scale);
            var visual = root.GetComponentsInChildren<Transform>(true).First(t => t.name == VisualName);
            Object.DestroyImmediate(visual.GetComponent<MeshRenderer>()); Object.DestroyImmediate(visual.GetComponent<MeshFilter>());
            var floor = OldArtBounds(root);
            visual.position = new Vector3(floor.center.x, floor.min.y, floor.center.z);

            var anim = visual.gameObject.AddComponent<RunnerAnimation>();
            anim.body = Part(model, "Body", visual, mat);
            anim.legLeft = Part(model, "LegLeft", visual, mat); anim.legRight = Part(model, "LegRight", visual, mat);
            anim.handLeft = Part(model, "HandLeft", visual, mat); anim.handRight = Part(model, "HandRight", visual, mat);
            PrefabUtility.SaveAsPrefabAsset(root, job.prefab);
            Debug.Log($"[ReadyArt] {job.prefab} <- {job.mesh} (5 parts, scale {s:0.###})");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>Bounds of the hidden old renderers (they are empty while disabled).</summary>
    static Bounds OldArtBounds(GameObject root)
    {
        var old = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject.activeInHierarchy).ToList();
        foreach (var r in old) r.enabled = true;
        var b = old[0].bounds;
        foreach (var r in old) b.Encapsulate(r.bounds);
        foreach (var r in old) r.enabled = false;
        return b;
    }

    static Transform Part(GameObject model, string name, Transform visual, Material mat)
    {
        var source = model.GetComponentsInChildren<MeshFilter>().FirstOrDefault(f => f.name == name)
                     ?? throw new System.Exception($"{model.name}: part {name} missing, run ready_game_assets.py");
        var go = new GameObject(name);
        go.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.transform.SetParent(visual, false);
        go.transform.localPosition = model.transform.InverseTransformPoint(source.transform.position);
        return go.transform;
    }

    /// <summary>Point-filtered palette atlas (no mipmaps: cells are only 4 px) and plain mesh imports.</summary>
    static void SetupImports(string models = "*.fbx")
    {
        AssetDatabase.Refresh();
        foreach (var tex in new[] { "ready_palette.png", "ready_palette_emission.png" })
        {
            var ti = (TextureImporter)AssetImporter.GetAtPath($"{ArtDir}/Textures/{tex}");
            if (ti == null) throw new FileNotFoundException("Missing atlas, run ready_game_assets.py first: " + tex);
            ti.filterMode = FilterMode.Point; ti.mipmapEnabled = false;
            ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp;
            ti.SaveAndReimport();
        }
        foreach (var fbx in Directory.GetFiles(ModelsDir, models))
        {
            var mi = (ModelImporter)AssetImporter.GetAtPath(fbx.Replace('\\', '/'));
            mi.globalScale = 1f; mi.useFileScale = true;
            mi.materialImportMode = ModelImporterMaterialImportMode.None;  // everything uses ReadyPalette.mat
            mi.importAnimation = false; mi.animationType = ModelImporterAnimationType.None;
            mi.isReadable = false; mi.SaveAndReimport();
        }
    }

    internal static Material SetupMaterial()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(MaterialPath);
        if (mat == null) { mat = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(mat, MaterialPath); }
        mat.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtDir}/Textures/ready_palette.png"));
        mat.SetTexture("_EmissionMap", AssetDatabase.LoadAssetAtPath<Texture2D>($"{ArtDir}/Textures/ready_palette_emission.png"));
        mat.EnableKeyword("_EMISSION");
        mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        mat.SetColor("_EmissionColor", Color.white * 0.8f);   // neon accents glow, rest is black in the emission atlas
        mat.SetFloat("_Glossiness", 0.15f); mat.SetFloat("_Metallic", 0f);
        EditorUtility.SetDirty(mat);
        return mat;
    }

    internal static Mesh LoadMesh(string name) =>
        AssetDatabase.LoadAllAssetsAtPath($"{ModelsDir}/{name}.fbx").OfType<Mesh>().FirstOrDefault()
        ?? throw new FileNotFoundException("mesh " + name);

    static void ApplyVisual(Job job, Material mat)
    {
        var mesh = LoadMesh(job.mesh);
        var root = PrefabUtility.LoadPrefabContents(job.prefab);
        try
        {
            float s = SwapVisual(root, mesh, mat, job.fit, job.yaw, job.scale);
            PrefabUtility.SaveAsPrefabAsset(root, job.prefab);
            Debug.Log($"[ReadyArt] {job.prefab} <- {job.mesh} (scale {s:0.###})");
        }
        finally { PrefabUtility.UnloadPrefabContents(root); }
    }

    /// <summary>
    /// Disables the old MeshRenderers under root and adds a fitted "ReadyVisual" child.
    /// Old renderers = every MeshRenderer not part of a previous ReadyVisual (so re-runs work even
    /// though the old ones are already disabled). Returns the scale used.
    /// </summary>
    internal static float SwapVisual(GameObject root, Mesh mesh, Material mat, Fit fit, float yaw, float scale)
    {
        foreach (var t in root.GetComponentsInChildren<Transform>(true).Where(t => t.name == VisualName).ToList())
            if (t) Object.DestroyImmediate(t.gameObject);
        var renderers = root.GetComponentsInChildren<MeshRenderer>(true).Where(r => r.gameObject.activeInHierarchy).ToList();
        if (renderers.Count == 0) throw new System.Exception("no MeshRenderer to replace under " + root.name);
        foreach (var r in renderers) r.enabled = true;          // bounds of disabled renderers are empty
        var b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);
        foreach (var r in renderers) r.enabled = false;         // keep the component: other code may reference it

        // Parent under the biggest old renderer so its animation (e.g. spinning coin) still drives the visual.
        var host = renderers.OrderByDescending(r => r.bounds.size.sqrMagnitude).First().transform;
        var go = new GameObject(VisualName);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial = mat;
        go.transform.SetParent(host, false);

        Vector3 ms = mesh.bounds.size;
        float s = fit == Fit.Fixed ? scale
                : fit == Fit.Height ? b.size.y / ms.y
                : Mathf.Max(b.size.x, b.size.z) / Mathf.Max(ms.x, ms.z);
        // Upright: keep only the root's yaw. Old MMMM meshes carry a -90 X import rotation that would lay voxels on their side.
        go.transform.rotation = Quaternion.Euler(0, root.transform.eulerAngles.y + yaw, 0);
        Vector3 hs = host.lossyScale;
        go.transform.localScale = new Vector3(s / hs.x, s / hs.y, s / hs.z);
        // Bottom-center of the new mesh on bottom-center of the old art.
        var offset = go.transform.rotation * (new Vector3(mesh.bounds.center.x, mesh.bounds.min.y, mesh.bounds.center.z) * s);
        // Decal: sits on the prefab origin = spawn height = track surface (hazards spawn at y 0 on the lane).
        // The old mud mesh hung below that, so its bounds are no reference for the floor.
        float floorY = fit == Fit.Decal ? root.transform.position.y + 0.01f : b.min.y;
        go.transform.position = new Vector3(b.center.x, floorY, b.center.z) - offset;
        return s;
    }

    /// <summary>Track and ground use two plain materials: recolor them to the Ready palette (indigo track, near-void ground).</summary>
    static void RecolorSharedMaterials()
    {
        // Ground darker than the track so the lane reads at a glance (flat lavender ambient lifts both).
        SetColor("Assets/Materials/Path.mat", new Color32(0x31, 0x2A, 0x72, 0xFF));
        SetColor("Assets/Materials/Grass.mat", new Color32(0x0E, 0x08, 0x40, 0xFF));
    }

    static void SetColor(string path, Color c)
    {
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { Debug.LogWarning("[ReadyArt] missing material " + path); return; }
        m.color = c; EditorUtility.SetDirty(m);
    }
}
