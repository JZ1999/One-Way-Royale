using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>Small factory of uGUI pieces with the Ready look. Positions are in the 1080x1920 reference of the canvas.</summary>
public class OnlineUiKit
{
    // 9-slice borders (L, B, R, T) of the Ready sprites. Set here and not read from the imported sprites:
    // those are sliced as "Multiple" with empty borders, which stretches the corners.
    static readonly Vector4 ButtonBorder = new Vector4(28, 36, 28, 28);
    static readonly Vector4 PanelBorder = new Vector4(30, 30, 30, 30);

    readonly Font font;
    public readonly Sprite Lime, Cyan, Yellow, Pink, Indigo, Panel, Field;

    public OnlineUiKit(OnlineUiTheme theme)
    {
        font = theme.font != null ? theme.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        Lime = Slice(theme.buttonLime, ButtonBorder);
        Cyan = Slice(theme.buttonCyan, ButtonBorder);
        Yellow = Slice(theme.buttonYellow, ButtonBorder);
        Pink = Slice(theme.buttonPink, ButtonBorder);
        Indigo = Slice(theme.buttonIndigo, ButtonBorder);
        Panel = Slice(theme.panel, PanelBorder);
        Field = Slice(theme.field, PanelBorder);
    }

    static Sprite Slice(Texture2D texture, Vector4 border) => texture == null ? null
        : Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, border);

    // ---------------------------------------------------------------- rects
    public static RectTransform Rect(string name, Transform parent)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    /// <summary>Fills the parent, leaving the given margins.</summary>
    public static T Fill<T>(T item, float left = 0, float right = 0, float top = 0, float bottom = 0) where T : Component
    {
        var rect = (RectTransform)item.transform;
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
        return item;
    }

    /// <summary>Fixed size, attached to one point of the parent (anchor and pivot are the same point).</summary>
    public static T Place<T>(T item, Vector2 anchor, float x, float y, float width, float height) where T : Component
    {
        var rect = (RectTransform)item.transform;
        rect.anchorMin = rect.anchorMax = rect.pivot = anchor;
        rect.anchoredPosition = new Vector2(x, y); rect.sizeDelta = new Vector2(width, height);
        return item;
    }

    // ---------------------------------------------------------------- pieces
    public Image Box(string name, Transform parent, Sprite sprite, Color color)
    {
        var image = Rect(name, parent).gameObject.AddComponent<Image>();
        image.sprite = sprite; image.color = color;
        if (sprite != null) image.type = Image.Type.Sliced;
        return image;
    }

    /// <summary>Text that shrinks to fit its box. Rich text is off: some texts come from other players.</summary>
    public Text Label(string name, Transform parent, string text, int size, Color color, TextAnchor align)
    {
        var label = Rect(name, parent).gameObject.AddComponent<Text>();
        label.font = font; label.text = text;   // the font is already bold: FontStyle.Bold would smear it
        label.color = color; label.alignment = align;
        label.fontSize = size; label.resizeTextForBestFit = true; label.resizeTextMinSize = 18; label.resizeTextMaxSize = size;
        label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Truncate;
        label.supportRichText = false; label.raycastTarget = false;
        return label;
    }

    public Button Button(string name, Transform parent, Sprite sprite, string text, int size, UnityAction onClick)
    {
        Image face = Box(name, parent, sprite, sprite != null ? Color.white : OnlineUiTheme.Lime);
        var button = face.gameObject.AddComponent<Button>();
        button.targetGraphic = face;   // Unity sets it in Awake, which never ran for buttons built inside a hidden dialog
        ColorBlock colors = button.colors;   // same feedback as the rest of the Ready menu
        colors.highlightedColor = colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.8f, 0.8f, 0.85f);
        colors.disabledColor = new Color(1f, 1f, 1f, 0.45f);
        button.colors = colors;
        button.onClick.AddListener(onClick);
        Color ink = sprite == Indigo && sprite != null ? Color.white : OnlineUiTheme.Void;
        Fill(Label("Label", face.transform, text, size, ink, TextAnchor.MiddleCenter), 18, 18, 10, 18);   // bottom: 8 px shadow
        return button;
    }

    public InputField Input(string name, Transform parent, string hint, int size, int maxLength)
    {
        Image box = Box(name, parent, Field, Field != null ? Color.white : OnlineUiTheme.EmptySlot);
        var input = box.gameObject.AddComponent<InputField>();
        Text text = Fill(Label("Text", box.transform, "", size, Color.white, TextAnchor.MiddleCenter), 24, 24, 12, 12);
        text.resizeTextForBestFit = false;   // InputField places the caret wrong with best fit
        Text placeholder = Fill(Label("Hint", box.transform, hint, size / 2, OnlineUiTheme.Lavender, TextAnchor.MiddleCenter), 24, 24, 12, 12);
        input.textComponent = text; input.placeholder = placeholder; input.targetGraphic = box;
        input.characterLimit = maxLength;
        return input;
    }
}
