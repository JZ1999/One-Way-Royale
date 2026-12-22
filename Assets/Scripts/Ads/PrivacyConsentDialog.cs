#if UNITY_ANDROID
using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The privacy question before the first ad (Android, only when LevelPlay keys are set). Built in code so no scene
/// needs wiring; adapted from Tinted Showdown to the portrait layout and English texts of Ready Dash.
/// </summary>
public class PrivacyConsentDialog : MonoBehaviour
{
    // Above every menu canvas, below nothing: the answer is needed before any ad.
    const int SortingOrder = 32000;
    // TODO(Alejandro): privacy policy page for Ready Dash (Play Console also asks for it). Empty = button hidden.
    const string PrivacyPolicyUrl = "";

    const string Message =
        "Ready Dash is free thanks to ads.\n\n" +
        "If you accept, Unity LevelPlay and its ad networks use data from your device " +
        "(like the advertising ID) to show you personalized ads.\n\n" +
        "If you don't, you will see non-personalized ads and we ask that your data is not sold.\n\n" +
        "You can change this any time with the Privacy button in the menu.";

    static PrivacyConsentDialog open;
    Action<bool> onAnswered;

    /// <summary>Opens the dialog; does nothing if it is already open.</summary>
    public static void Show(Action<bool> onAnswered)
    {
        if (open != null) return;
        var go = new GameObject(nameof(PrivacyConsentDialog));
        DontDestroyOnLoad(go);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920); // portrait, like the game
        scaler.matchWidthOrHeight = 0f;
        go.AddComponent<GraphicRaycaster>();
        open = go.AddComponent<PrivacyConsentDialog>();
        open.onAnswered = onAnswered;
        open.Build();
    }

    /// <summary>Small "Privacy" button in the menu's bottom-right corner, to change the answer later.</summary>
    public static void AddMenuButton(Transform menuCanvas)
    {
        var image = new GameObject("Privacy").AddComponent<Image>();
        image.transform.SetParent(menuCanvas, false);
        image.color = new Color32(255, 255, 255, 200);
        var rect = image.rectTransform;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1, 0);
        rect.sizeDelta = new Vector2(220, 80);
        rect.anchoredPosition = new Vector2(-30, 30);
        MakeText(image.transform, "Privacy", Vector2.zero, rect.sizeDelta, 32);
        image.gameObject.AddComponent<Button>().onClick.AddListener(() =>
            Show(granted => { PrivacyConsent.Save(granted); PrivacyConsent.ApplyToSdk(); }));
    }

    void Build()
    {
        var backdrop = new GameObject("Backdrop").AddComponent<Image>(); // also blocks taps on the menu
        backdrop.color = new Color32(255, 255, 255, 245);
        var rect = backdrop.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one; rect.offsetMin = rect.offsetMax = Vector2.zero;

        MakeText(transform, "Your privacy", new Vector2(0, 640), new Vector2(960, 120), 72).fontStyle = FontStyles.Bold;
        MakeText(transform, Message, new Vector2(0, 160), new Vector2(940, 820), 40);
        // Same size and color on purpose: a highlighted "Accept" would not be a free choice.
        MakeButton("Don't accept", new Vector2(-230, -440), () => Answer(false));
        MakeButton("Accept", new Vector2(230, -440), () => Answer(true));
        if (PrivacyPolicyUrl != "") MakeButton("Privacy policy", new Vector2(0, -620), () => Application.OpenURL(PrivacyPolicyUrl));
    }

    void Answer(bool granted)
    {
        Destroy(gameObject);
        onAnswered?.Invoke(granted);
    }

    void MakeButton(string label, Vector2 position, Action onClick)
    {
        var image = new GameObject(label).AddComponent<Image>();
        image.transform.SetParent(transform, false);
        image.color = new Color32(235, 235, 235, 255);
        image.rectTransform.sizeDelta = new Vector2(420, 130);
        image.rectTransform.anchoredPosition = position;
        MakeText(image.transform, label, Vector2.zero, new Vector2(420, 130), 44);
        image.gameObject.AddComponent<Button>().onClick.AddListener(() => onClick());
    }

    static TextMeshProUGUI MakeText(Transform parent, string content, Vector2 position, Vector2 size, float fontSize)
    {
        var text = new GameObject("Text").AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.text = content;
        text.fontSize = fontSize;
        text.color = new Color32(30, 30, 30, 255);
        text.alignment = TextAlignmentOptions.Center;
        text.raycastTarget = false;
        text.rectTransform.sizeDelta = size;
        text.rectTransform.anchoredPosition = position;
        return text;
    }
}
#endif
