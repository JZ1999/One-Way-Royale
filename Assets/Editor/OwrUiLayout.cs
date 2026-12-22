using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Small layout helpers for OwrReadyUi: finds UI objects by path under any canvas of a scene, places them and gives
/// groups of texts one common size. A path the scene does not have is skipped and logged (the scenes differ a little).
/// </summary>
class OwrUiLayout
{
    readonly List<Transform> canvases;
    readonly string scene;
    readonly Font font;
    readonly int minSize;

    public OwrUiLayout(Scene s, string fontPath, int minTextSize)
    {
        scene = s.name; minSize = minTextSize; font = AssetDatabase.LoadAssetAtPath<Font>(fontPath);
        canvases = s.GetRootGameObjects().SelectMany(r => r.GetComponentsInChildren<Canvas>(true)).Where(c => c.isRootCanvas).Select(c => c.transform).ToList();
    }

    List<RectTransform> Find(string path)
    {
        var found = canvases.SelectMany(c => Walk(c, path.Split('/'), 0)).ToList();
        if (found.Count == 0) Debug.Log($"[ReadyUi] {scene}: no {path}");
        return found;
    }

    // By hand: some names end in a space, and Transform.Find returns only the first match.
    static IEnumerable<RectTransform> Walk(Transform parent, string[] names, int depth)
    {
        foreach (var child in parent.Cast<Transform>().Where(c => c.name.Trim() == names[depth].Trim()))
        {
            if (depth == names.Length - 1) yield return (RectTransform)child;
            else foreach (var r in Walk(child, names, depth + 1)) yield return r;
        }
    }

    /// <summary>Center position and size; from the top edge instead of the center when top is set.</summary>
    public void Place(string path, float x, float y, float w, float h, bool top = false)
    {
        foreach (var rt in Find(path))
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, top ? 1f : 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = new Vector2(x, y); rt.sizeDelta = new Vector2(w, h);
            EditorUtility.SetDirty(rt);
        }
    }

    /// <summary>Moves it to the flat canvas of the screen: in a 3D canvas the race camera shows it tilted.</summary>
    public void ToScreen(string path)
    {
        Transform screen = canvases.First(c => c.gameObject.activeSelf && c.GetComponent<Canvas>().renderMode == RenderMode.ScreenSpaceOverlay);
        foreach (var rt in Find(path).Where(r => r.GetComponentInParent<Canvas>(true).rootCanvas.renderMode == RenderMode.WorldSpace).ToList())
        { rt.SetParent(screen, false); rt.localRotation = Quaternion.identity; rt.localScale = Vector3.one; EditorUtility.SetDirty(rt); }
    }

    public void Stretch(string path)
    {
        foreach (var rt in Find(path))
        { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; EditorUtility.SetDirty(rt); }
    }

    /// <summary>White keeps the framed panel sprite, opaque; any other color becomes a flat fill.</summary>
    public void Solid(string path, Color color)
    {
        foreach (var rt in Find(path))
        {
            var img = rt.GetComponent<Image>(); img.color = color;
            if (color != Color.white) img.sprite = null;
            EditorUtility.SetDirty(img);
        }
    }

    /// <summary>
    /// Opaque plate under the content: the panel art is translucent and the texts behind showed through.
    /// inside = child of the panel, set in from its frame; otherwise a sibling right under the first object.
    /// </summary>
    public void Plate(string path, Color color, bool inside, Vector2 center = default, Vector2 size = default)
    {
        foreach (var rt in Find(path))
        {
            var parent = inside ? rt : (RectTransform)rt.parent;
            var old = parent.Find("ReadyPlate");
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var plate = new GameObject("ReadyPlate", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            plate.color = color; plate.raycastTarget = false; plate.gameObject.layer = rt.gameObject.layer;
            var box = plate.rectTransform; box.SetParent(parent, false);
            if (inside)
            {
                box.anchorMin = Vector2.zero; box.anchorMax = Vector2.one; box.offsetMin = Vector2.one * 12; box.offsetMax = Vector2.one * -12;
                box.SetAsFirstSibling();
            }
            else
            {
                box.anchorMin = box.anchorMax = new Vector2(0.5f, 1); box.anchoredPosition = center; box.sizeDelta = size;
                box.SetSiblingIndex(rt.GetSiblingIndex());
            }
        }
    }

    /// <summary>Text color for a group of texts.</summary>
    public void Paint(Color color, params string[] paths)
    {
        foreach (var rt in paths.SelectMany(Find)) { rt.GetComponent<Graphic>().color = color; EditorUtility.SetDirty(rt.gameObject); }
    }

    public void Write(string path, string text)
    {
        foreach (var rt in Find(path)) { rt.GetComponent<Text>().text = text; EditorUtility.SetDirty(rt.gameObject); }
    }

    /// <summary>Last child: drawn over everything else in its canvas.</summary>
    public void Front(string path) { foreach (var rt in Find(path)) rt.SetAsLastSibling(); }

    /// <summary>Fixed size without measuring: for texts whose box is set by a layout group at run time.</summary>
    public void FixedSize(int size, params string[] paths)
    {
        foreach (var rt in paths.SelectMany(Find))
            if (rt.TryGetComponent(out TMP_Text m)) { m.enableAutoSizing = false; m.fontSize = size; m.fontStyle = FontStyles.Normal; EditorUtility.SetDirty(m); }
    }

    /// <summary>Draws the first one over the second one.</summary>
    public void OnTop(string path, string over)
    {
        foreach (var rt in Find(path))
            foreach (var o in Find(over).Where(o => o.parent == rt.parent && o.GetSiblingIndex() > rt.GetSiblingIndex()))
                rt.SetSiblingIndex(o.GetSiblingIndex());
    }

    /// <summary>Centered line of text without a box of its own.</summary>
    public void Caption(string path, float x, float y, int size, Color color)
    {
        Place(path, x, y, 1000, size * 1.5f); SameSize(size, path); Align(path, TextAnchor.MiddleCenter);
        foreach (var rt in Find(path)) rt.GetComponent<Graphic>().color = color;
    }

    public void Align(string path, TextAnchor anchor)
    {
        foreach (var rt in Find(path))
        {
            if (rt.TryGetComponent(out Text t)) t.alignment = anchor;
            if (rt.TryGetComponent(out TMP_Text m)) m.alignment = anchor == TextAnchor.MiddleLeft ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
        }
    }

    /// <summary>One clean drop shadow, only for texts drawn directly over the race.</summary>
    public void Shade(string path, Color color)
    {
        foreach (var rt in Find(path))
        {
            var shadow = rt.GetComponent<Shadow>();
            if (shadow == null) shadow = rt.gameObject.AddComponent<Shadow>();
            shadow.effectColor = color; shadow.effectDistance = new Vector2(3, -4);
        }
    }

    /// <summary>Like SameSize, but no text may wrap.</summary>
    public void SameSizeOneLine(int max, params string[] paths) { oneLine = true; SameSize(max, paths); oneLine = false; }

    bool oneLine;

    /// <summary>All these texts get the same size: the largest one (up to max) at which every one of them fits its box.</summary>
    public void SameSize(int max, params string[] paths)
    {
        var texts = paths.SelectMany(Find).ToList();
        int size = max;
        while (size > minSize && !texts.All(t => Fits(t, size))) size -= 2;
        foreach (var rt in texts)
        {
            if (rt.TryGetComponent(out Text t))
            {
                // Best fit stays as a net for texts that change (coins, distance), but never above the common size.
                t.fontSize = size; t.resizeTextForBestFit = true; t.resizeTextMaxSize = size; t.resizeTextMinSize = minSize;
                t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; t.lineSpacing = 0.9f;
                EditorUtility.SetDirty(t);
            }
            if (rt.TryGetComponent(out TMP_Text m))
            { m.fontSize = m.fontSizeMax = size; m.fontSizeMin = minSize; m.enableAutoSizing = true; EditorUtility.SetDirty(m); }
        }
        Debug.Log($"[ReadyUi] {scene}: {size} px <- {string.Join(", ", paths)}");
    }

    bool Fits(RectTransform rt, int size)
    {
        Vector2 box = rt.rect.size;
        string text = rt.TryGetComponent(out Text t) ? t.text : rt.GetComponent<TMP_Text>().text;
        if (string.IsNullOrEmpty(text)) return true;   // filled by code: the box was sized for it
        var settings = new TextGenerationSettings
        {
            font = font, fontSize = size, lineSpacing = 0.9f, scaleFactor = 1, generationExtents = box, color = Color.white,
            horizontalOverflow = HorizontalWrapMode.Wrap, verticalOverflow = VerticalWrapMode.Overflow, textAnchor = TextAnchor.MiddleCenter,
        };
        var generator = new TextGenerator();
        if (generator.GetPreferredHeight(text, settings) > box.y + 1) return false;
        settings.horizontalOverflow = HorizontalWrapMode.Overflow;   // no word may be split
        if (oneLine) return generator.GetPreferredWidth(text, settings) <= box.x;
        return text.Split(' ', '\n').All(word => generator.GetPreferredWidth(word, settings) <= box.x);
    }
}
