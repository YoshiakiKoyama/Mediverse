using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Offline guest card and account previews.</summary>
public sealed class ProfileMenuUI : MonoBehaviour
{
    private static readonly Color Ink = new Color32(18, 30, 48, 255);
    private static readonly Color Surface = new Color32(25, 42, 64, 255);
    private static readonly Color Slate = new Color32(41, 57, 80, 255);
    private static readonly Color Accent = new Color32(101, 219, 237, 255);
    private static readonly Color Muted = new Color32(176, 198, 218, 255);
    private RectTransform overlay, panel, login, register, recovery;
    private CanvasGroup[] blocked;
    private Button card, back, guest;
    private TMP_Text title;

    private static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    private static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    private static TMP_Text Text(Transform parent, string value, int x, int y, int w, int h,
        int size, Color color, bool center = false)
    {
        var label = Box(parent, "Label", x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
        label.fontSize = size;
        label.color = color;
        label.richText = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;
        label.overflowMode = TextOverflowModes.Ellipsis;
        label.alignment = center ? TextAlignmentOptions.Center : TextAlignmentOptions.MidlineLeft;
        label.raycastTarget = false;
        label.text = value;
        return label;
    }

    private static Button ActionButton(Transform parent, string caption, int x, int y, int w, int h,
        Action click, bool accent = false)
    {
        var rect = Box(parent, caption, x, y, w, h);
        var image = Paint(rect, accent ? Accent : Slate);
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = image;
        var colors = button.colors;
        colors.highlightedColor = new Color(1.25f, 1.25f, 1.25f);
        colors.pressedColor = Color.gray;
        button.colors = colors;
        button.onClick.AddListener(() => click());
        if (caption.Length > 0)
            Text(rect, caption, 0, 0, w, h, 24, accent ? Ink : Color.white, true).fontStyle = FontStyles.Bold;
        return button;
    }

    internal void Initialize()
    {
        var groups = new System.Collections.Generic.List<CanvasGroup>();
        foreach (Transform child in transform)
        {
            if (child.GetComponentInChildren<Selectable>())
                groups.Add(child.gameObject.AddComponent<CanvasGroup>());
        }
        blocked = groups.ToArray();

        card = ActionButton(transform, "", -42, 36, 350, 108, Open);
        card.name = "Guest account";
        var anchor = (RectTransform)card.transform;
        anchor.anchorMin = anchor.anchorMax = anchor.pivot = Vector2.one;
        card.targetGraphic.color = new Color32(18, 30, 48, 218);
        Paint(Box(anchor, "Avatar", 16, 16, 76, 76), Accent);
        Text(anchor, "G", 16, 16, 76, 76, 38, Ink, true).fontStyle = FontStyles.Bold;
        Text(anchor, "Guest", 112, 13, 210, 45, 31, Color.white).fontStyle = FontStyles.Bold;
        Text(anchor, "Click to log in", 112, 55, 210, 34, 22, Accent);

        overlay = Box(transform, "Account overlay", 0, 0, 0, 0);
        overlay.anchorMin = Vector2.zero;
        overlay.anchorMax = Vector2.one;
        Paint(overlay, new Color(0.01f, 0.03f, 0.07f, 0.84f));
        overlay.gameObject.AddComponent<Button>().onClick.AddListener(Close);
        panel = Box(overlay, "Account panel", 0, 0, 640, 708);
        panel.anchorMin = panel.anchorMax = panel.pivot = Vector2.one * 0.5f;
        Paint(panel, Ink);
        Paint(Box(panel, "Accent", 0, 0, 640, 5), Accent);
        Text(panel, "SYMPHONIA", 44, 30, 330, 30, 19, Accent).fontStyle = FontStyles.Bold;
        title = Text(panel, "", 44, 64, 550, 58, 40, Color.white);
        title.fontStyle = FontStyles.Bold;
        Text(panel, "Online accounts are not connected yet.", 44, 124, 552, 38, 23, Muted);

        login = Page("Sign in");
        Field(login, "Email", 0);
        Field(login, "Password", 102);
        var check = Box(login, "Remember me", 0, 213, 26, 26);
        Paint(check, Slate);
        Paint(Box(check, "Empty", 3, 3, 20, 20), Ink);
        Text(login, "Remember me", 38, 208, 236, 36, 22, Muted);
        Disabled(login, "Log in", 264);
        ActionButton(login, "Register", 0, 348, 222, 56, () => Show(register));
        ActionButton(login, "Forgot password?", 238, 348, 314, 56, () => Show(recovery));

        register = Page("Create account");
        Field(register, "Email", 0);
        Field(register, "Password", 98);
        Field(register, "Confirm password", 196);
        Disabled(register, "Create account", 302);

        recovery = Page("Reset password");
        Field(recovery, "Email", 0);
        Text(recovery, "Password reset emails are not available yet.", 0, 114, 552, 40, 22, Muted);
        Disabled(recovery, "Send reset email", 182);

        back = ActionButton(panel, "Back to sign in", 354, 28, 242, 50, () => Show(login));
        guest = ActionButton(panel, "Continue as Guest", 44, 606, 552, 62, Close, true);
        overlay.gameObject.SetActive(false);
    }

    private RectTransform Page(string name) => Box(panel, name, 44, 178, 552, 420);

    // These previews intentionally contain no editable controls or credential storage.
    private static void Field(RectTransform page, string name, int y)
    {
        Text(page, name, 0, y, 552, 30, 21, Muted);
        Paint(Box(page, name, 0, y + 36, 552, 52), Surface);
    }

    private static void Disabled(RectTransform page, string name, int y)
    {
        var button = ActionButton(page, name, 0, y, 552, 62, () => { });
        button.interactable = false;
    }

    private void Open()
    {
        foreach (var group in blocked) group.interactable = false;
        card.interactable = false;
        overlay.gameObject.SetActive(true);
        Show(login);
    }

    private void Show(RectTransform page)
    {
        title.text = page.name;
        login.gameObject.SetActive(page == login);
        register.gameObject.SetActive(page == register);
        recovery.gameObject.SetActive(page == recovery);
        back.gameObject.SetActive(page != login);
        guest.Select();
    }

    private void Close()
    {
        overlay.gameObject.SetActive(false);
        foreach (var group in blocked) group.interactable = true;
        card.interactable = true;
        card.Select();
    }

    private void Update()
    {
        if (!overlay || !overlay.gameObject.activeSelf) return;
        var canvas = (RectTransform)transform;
        float scale = Mathf.Min(1, (canvas.rect.height - 40) / 708f, (canvas.rect.width - 40) / 640f);
        panel.localScale = Vector3.one * Mathf.Max(0.1f, scale);
        if (Keyboard.current?.escapeKey.wasPressedThisFrame != true) return;
        if (login.gameObject.activeSelf) Close();
        else Show(login);
    }
}
