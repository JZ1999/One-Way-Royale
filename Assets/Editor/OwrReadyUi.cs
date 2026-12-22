using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Makes every text of the menus and the match sharp, with one font and few sizes (Alejandro, 2026-12-20).
/// The old UI was drawn with stretched objects (buttons scaled up to 6x16) and outlines made for a pixel font:
/// letters were drawn tiny and then blown up. Here the scale moves into the size of each box, the outlines go,
/// and the sizes come from <see cref="LayoutScene"/>. Re-runnable.
/// Batchmode: -executeMethod OwrReadyUi.Run; review PNGs with OwrReadyUiCapture.CaptureAll.
/// </summary>
public static class OwrReadyUi
{
    // Outfit Bold, SIL Open Font License 1.1 (free for commercial use): license next to the file.
    const string FontPath = "Assets/GameAssets/Font/Outfit-Bold.ttf";
    const string TmpFontPath = "Assets/GameAssets/Font/Outfit-Bold SDF.asset";
    // Names of other players can use alphabets that Outfit does not have.
    const string FallbackFont = "Assets/TextMesh Pro/Fonts/LiberationSans.ttf";
    const string FallbackTmp = "Assets/TextMesh Pro/Resources/Fonts & Materials/LiberationSans SDF.asset";
    const string OnlineTheme = "Assets/Resources/OnlineUiTheme.asset";

    // The whole game uses these sizes (canvas units, 1080 wide).
    const int Title = 120, Number = 130, Heading = 64, ButtonText = 80, SmallButtonText = 60, Hud = 68;
    const int MinSize = 30;   // below this nobody reads it on a phone

    static readonly Color Void = new Color32(0x05, 0x00, 0x33, 0xFF);
    static readonly Color Yellow = new Color32(0xFF, 0xDE, 0x4D, 0xFF);
    static readonly Color Navy = new Color32(0x1B, 0x13, 0x63, 0xFF);
    static readonly Color Lime = new Color32(0xAA, 0xFF, 0x00, 0xFF);

    // ------------------------------------------------------------------ entry points
    [MenuItem("OWR/Ready Art/Fix UI Texts")]
    public static void Run()
    {
        SetupFonts();
        foreach (var path in OwrReadyScenes.UiPrefabs)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try { Polish(root); PrefabUtility.SaveAsPrefabAsset(root, path); }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        foreach (var path in OwrReadyScenes.Scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (var root in scene.GetRootGameObjects()) Polish(root);
            LayoutScene(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[ReadyUi] " + path);
        }
        AssetDatabase.SaveAssets();
        Debug.Log("[ReadyUi] OK");
    }

    /// <summary>Characters + texts: what changed on 2026-12-20, without touching trees, props or lights.</summary>
    public static void RunWithCharacters() { OwrReadyArt.ApplyCharacters(); Run(); }

    // ------------------------------------------------------------------ fonts
    internal static void SetupFonts()
    {
        AssetDatabase.Refresh();
        var importer = AssetImporter.GetAtPath(FontPath) as TrueTypeFontImporter ?? throw new FileNotFoundException(FontPath);
        importer.fontReferences = new[] { AssetDatabase.LoadAssetAtPath<Font>(FallbackFont) };
        importer.SaveAndReimport();
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath);
        if (AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath) == null) CreateTmpFont(font);

        var theme = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(OnlineTheme));
        theme.FindProperty("font").objectReferenceValue = font;
        theme.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>Static atlas with all Latin letters baked in; anything else comes from the fallback.</summary>
    static void CreateTmpFont(Font font)
    {
        var asset = TMP_FontAsset.CreateFontAsset(font, 72, 7, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024);
        asset.name = "Outfit-Bold SDF";
        AssetDatabase.CreateAsset(asset, TmpFontPath);
        asset.material.name = asset.name + " Material"; asset.atlasTexture.name = asset.name + " Atlas";
        AssetDatabase.AddObjectToAsset(asset.material, asset); AssetDatabase.AddObjectToAsset(asset.atlasTexture, asset);
        string latin = new string(Enumerable.Range(0x20, 0x5F).Concat(Enumerable.Range(0xA0, 0x60)).Select(c => (char)c).ToArray()) + "\u2026\u20AC";
        if (!asset.TryAddCharacters(latin, out string missing)) Debug.LogWarning("[ReadyUi] not in Outfit: " + missing);
        asset.atlasPopulationMode = AtlasPopulationMode.Static;
        asset.fallbackFontAssetTable = new List<TMP_FontAsset> { AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(FallbackTmp) };
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
    }

    // ------------------------------------------------------------------ every text
    /// <summary>Scale into size, one font, no outlines. The final sizes come from LayoutScene.</summary>
    internal static void Polish(GameObject root)
    {
        foreach (var canvas in root.GetComponentsInChildren<Canvas>(true).Where(c => c.isRootCanvas))
        {
            foreach (var child in canvas.transform.Cast<Transform>().OfType<RectTransform>()) BakeScale(child);
            // Expand: the 1080x1920 design always fits. Matching the width cut the bottom buttons on short windows.
            var scaler = canvas.GetComponent<CanvasScaler>();
            if (scaler != null && canvas.renderMode == RenderMode.ScreenSpaceOverlay)
            { scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand; EditorUtility.SetDirty(scaler); }
        }
        var font = AssetDatabase.LoadAssetAtPath<Font>(FontPath) ?? throw new FileNotFoundException(FontPath);
        var tmpFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(TmpFontPath) ?? throw new FileNotFoundException(TmpFontPath);
        foreach (var t in root.GetComponentsInChildren<Text>(true))
        {
            foreach (var effect in t.GetComponents<Shadow>()) Object.DestroyImmediate(effect);   // Outline is a Shadow too
            t.font = font; t.fontStyle = FontStyle.Normal;   // the face is bold: fake bold smears it
            if (FitLabel(t.rectTransform)) t.alignment = TextAnchor.MiddleCenter;
            EditorUtility.SetDirty(t);
        }
        foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            t.font = tmpFont; t.fontStyle &= ~FontStyles.Bold;
            if (t.transform is RectTransform rt && FitLabel(rt)) t.alignment = TextAlignmentOptions.Center;
            EditorUtility.SetDirty(t);
        }
    }

    /// <summary>
    /// Moves the scale of a stretched object into its size and its children's, so nothing changes place but texts are
    /// drawn at their real size. Goes down the tree; rotated objects keep their scale (it would skew them).
    /// </summary>
    static void BakeScale(RectTransform rt)
    {
        Vector3 s = rt.localScale;
        bool stretched = Mathf.Abs(s.x - 1) > 0.001f || Mathf.Abs(s.y - 1) > 0.001f;
        if (stretched && s.x > 0 && s.y > 0 && rt.localRotation == Quaternion.identity)
        {
            var by = new Vector2(s.x, s.y);
            rt.sizeDelta += Vector2.Scale(rt.rect.size, by) - rt.rect.size;
            rt.localScale = Vector3.one;
            foreach (var child in rt.Cast<Transform>().OfType<RectTransform>())
            {
                child.anchoredPosition = Vector2.Scale(child.anchoredPosition, by);
                child.sizeDelta = Vector2.Scale(child.sizeDelta, by);
                EditorUtility.SetDirty(child);
            }
            EditorUtility.SetDirty(rt);
        }
        foreach (var child in rt.Cast<Transform>().OfType<RectTransform>()) BakeScale(child);
    }

    /// <summary>A label directly inside a button fills it, with padding.</summary>
    static bool FitLabel(RectTransform rt)
    {
        if (rt.parent == null || rt.parent.GetComponent<Button>() == null) return false;
        bool small = ((RectTransform)rt.parent).rect.width < 220;
        rt.localScale = Vector3.one; rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = small ? new Vector2(6, 14) : new Vector2(34, 22);   // the bottom has the 8 px shadow of the button
        rt.offsetMax = small ? new Vector2(-6, -6) : new Vector2(-34, -14);
        return true;
    }

    // ------------------------------------------------------------------ screens
    /// <summary>Places and sizes the texts of each screen. Positions from the center of a 1080x1920 canvas.</summary>
    internal static void LayoutScene(Scene scene)
    {
        var ui = new OwrUiLayout(scene, FontPath, MinSize);
        if (scene.name == "MainMenu") LayoutMenu(ui); else LayoutMatch(ui, offline: scene.name.StartsWith("Offline"));
    }

    static void LayoutMenu(OwrUiLayout ui)
    {
        const string online = "Select Mode/Battle Royale Buttons";
        ui.Place("Select Mode/Play Button", 0, -340, 800, 200);
        ui.Place(online, 0, -570, 800, 200);
        ui.Place(online + "/Play Online", 0, 0, 800, 200); ui.Place(online + "/Cancel Search", 0, 0, 800, 200);
        ui.Place("Select Mode/Switch Characters", 0, -800, 800, 200);
        ui.Write("Select Mode/Switch Characters/Text", "Switch Characters");   // had a line break inside, for the old narrow button
        ui.Paint(Void, online + "/Play Online/Text (TMP)");                     // the button looks dark only while it connects
        ui.SameSizeOneLine(ButtonText, "Select Mode/Play Button/Text", online + "/Play Online/Text (TMP)", online + "/Cancel Search/Text (TMP)", "Select Mode/Switch Characters/Text");

        ui.Place("Coins/Coins Counter", 250, 0, 460, 110); ui.SameSize(84, "Coins/Coins Counter");
        ui.Align("Coins/Coins Counter", TextAnchor.MiddleLeft);

        const string pick = "Switching Screen";
        ui.Place(pick + "/Coins", 0, -470, 900, 110); ui.SameSize(ButtonText, pick + "/Coins"); ui.Align(pick + "/Coins", TextAnchor.MiddleCenter);
        foreach (var name in new[] { "Unlock Character", "Play", "Get Coins" }) ui.Place($"{pick}/{name}", 0, -720, 900, 230);
        ui.SameSize(ButtonText, pick + "/Unlock Character/Text", pick + "/Play/Text");
        ui.SameSize(ButtonText, pick + "/Get Coins/Text");
        ui.Place(pick + "/Left", -430, 16, 150, 220); ui.Place(pick + "/Right", 430, 16, 150, 220);
        ui.SameSize(110, pick + "/Left/Text", pick + "/Right/Text"); ui.Paint(Color.white, pick + "/Left/Text", pick + "/Right/Text");
        ui.Place(pick + "/Ad Reward Panel/Rewards Text", 0, 90, 900, 260); ui.Place(pick + "/Ad Reward Panel/Close Button", 0, -160, 800, 160);
        ui.SameSize(Heading, pick + "/Ad Reward Panel/Rewards Text"); ui.SameSize(ButtonText, pick + "/Ad Reward Panel/Close Button/Close Text");

        ui.Solid("NameInputPanel", Void); ui.Front("NameInputPanel");   // it was translucent: the Play button showed behind the field
        const string input = "NameInputPanel/InputField (TMP)";
        ui.SameSize(56, input + "/Text (TMP)", input + "/Text Area/Placeholder", input + "/Text Area/Text");
        ui.FixedSize(56, input + "/Text (TMP)", input + "/Text Area/Placeholder", input + "/Text Area/Text");

        // The whole panel is a button (a tap closes it), so it had been painted as one.
        const string scores = "Leaderboard Panel", columns = scores + "/Panel/Column Names";
        ui.Solid(scores, Void); ui.Front(scores);
        ui.Paint(Yellow, columns + "/Name", columns + "/Distance"); ui.FixedSize(Heading, columns + "/Name", columns + "/Distance");
    }

    static void LayoutMatch(OwrUiLayout ui, bool offline)
    {
        ui.Stretch("JumpButton");
        ui.Place("Coins", -280, -74, 400, 90, top: true); ui.Place("Distance", -280, -162, 400, 90, top: true);
        ui.SameSize(Hud, "Coins", "Distance");
        // Plate: the counters pass over trees of every color, no text color works for all of them.
        ui.Align("Coins", TextAnchor.MiddleLeft); ui.Align("Distance", TextAnchor.MiddleLeft); ui.Paint(Color.white, "Coins", "Distance");
        if (offline) ui.Plate("Coins", new Color(Void.r, Void.g, Void.b, 0.72f), inside: false, new Vector2(-290, -118), new Vector2(460, 200));
        ui.Place("PauseButton", 440, -90, 140, 130, top: true); ui.SameSize(72, "PauseButton/Text");
        ui.Place("Tap to begin", 0, 60, 900, 320); ui.SameSize(Title, "Tap to begin"); ui.Shade("Tap to begin", Void);

        // The whole screen, solid: the counters and the pause button of the race showed through it.
        const string dead = "Death Screen Panel";
        ui.Stretch(dead); ui.Solid(dead, Void); ui.OnTop(dead, "PauseButton");
        ui.Caption(dead + "/You died", 0, 640, Title, Color.white);
        ui.Caption(dead + "/distance reached", 0, 420, Heading, Yellow); ui.Caption(dead + "/distance", 0, 300, Number, Color.white);
        ui.Caption(dead + "/and you have", 0, 110, Heading, Yellow); ui.Caption(dead + "/coins obtained", 0, -10, Number, Lime);
        ui.Place(dead + "/Continue Button", 0, -300, 920, 180);
        ui.Place(dead + "/Restart", -235, -510, 450, 180); ui.Place(dead + "/Get Coins Button", 235, -510, 450, 180);
        ui.Place(dead + "/Return Button", 0, -720, 920, 180);
        ui.SameSize(SmallButtonText, dead + "/Continue Button/and you have (1)", dead + "/Restart/and you have (1)",
                    dead + "/Get Coins Button/and you have (1)", dead + "/Return Button/and you have (1)");

        LayoutPopup(ui, "Continue Panel", "You died", "Get Coins Button/and you have (1)", "Close/close text");
        LayoutPopup(ui, "PauseScreen", "Game Paused Text", "Resume/close text", "Main Menu/close text");
        ui.OnTop("Continue Panel", dead); ui.OnTop("PauseScreen", "PauseButton");

        if (!offline) { ui.ToScreen("Initial Timer"); ui.Place("Initial Timer", 0, 60, 500, 260); ui.Align("Initial Timer", TextAnchor.MiddleCenter); }
        ui.SameSize(170, "Initial Timer");
        ui.Place("WinText", 0, 60, 900, 200); ui.Place("LoseText", 0, 60, 900, 200); ui.SameSize(Title, "WinText", "LoseText");
    }

    /// <summary>Small window: a title and two buttons ("button/label" paths).</summary>
    static void LayoutPopup(OwrUiLayout ui, string panel, string title, string first, string second)
    {
        ui.Place(panel, 0, 0, 960, 820); ui.Solid(panel, Color.white); ui.Plate(panel, Navy, inside: true);
        ui.Place($"{panel}/{title}", 0, 230, 860, 240); ui.SameSize(92, $"{panel}/{title}");
        ui.Place($"{panel}/{first.Split('/')[0]}", 0, -40, 820, 180); ui.Place($"{panel}/{second.Split('/')[0]}", 0, -250, 820, 180);
        ui.SameSize(ButtonText, $"{panel}/{first}", $"{panel}/{second}");
    }
}
