using UnityEngine;

/// <summary>
/// Ready Games look of the online screens (style guide v1). Lives in Resources/OnlineUiTheme.asset because the
/// screens are built by code and have no Inspector references of their own.
/// </summary>
public class OnlineUiTheme : ScriptableObject
{
    const string ResourceName = "OnlineUiTheme";

    public Font font;
    public Texture2D buttonLime;
    public Texture2D buttonCyan;
    public Texture2D buttonYellow;
    public Texture2D buttonPink;
    public Texture2D buttonIndigo;
    public Texture2D panel;
    public Texture2D field;

    public static readonly Color Void = new Color32(0x05, 0x00, 0x33, 0xFF);
    public static readonly Color Lime = new Color32(0xAA, 0xFF, 0x00, 0xFF);
    public static readonly Color Lavender = new Color32(0xC4, 0xBC, 0xEE, 0xFF);
    public static readonly Color EmptySlot = new Color32(0x4A, 0x3F, 0x9E, 0xFF);
    public static readonly Color GridLine = new Color32(0x5A, 0x4C, 0xB8, 0x66);

    /// <summary>Loads the theme. If the asset is missing it logs it and the screens still work, with flat colors.</summary>
    public static OnlineUiTheme Load()
    {
        var theme = Resources.Load<OnlineUiTheme>(ResourceName);
        if (theme != null) return theme;
        Debug.LogError("Resources/" + ResourceName + ".asset not found: online screens will use flat colors.");
        return CreateInstance<OnlineUiTheme>();
    }
}
