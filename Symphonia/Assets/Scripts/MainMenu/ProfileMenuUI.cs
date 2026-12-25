using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Guest access, sign-in, registration and on-demand account details.</summary>
public sealed class ProfileMenuUI : MonoBehaviour
{
    internal static readonly Color Ink = new Color32(18, 30, 48, 255);
    internal static readonly Color Surface = new Color32(25, 42, 64, 255);
    internal static readonly Color Slate = new Color32(41, 57, 80, 255);
    internal static readonly Color Accent = new Color32(101, 219, 237, 255);
    internal static readonly Color Muted = new Color32(176, 198, 218, 255);
    private RectTransform overlay, panel, login, register, recovery, details;
    private CanvasGroup[] blocked;
    private Button card, back, guest, closeDetails, retry;
    private TMP_Text plays, songs, average, combo, ranks;
    private TMP_Text accountName, accountEmail, memberSince;
    private TMP_Text title, status, cardName, initial;
    private TMP_InputField loginName, loginPassword, email, username, password, confirm;
    private AuthApi auth;
    private UserApi users;
    private int detailsRequest;
    private bool busy;

    internal static RectTransform Box(Transform parent, string name, float x, float y, float w, float h)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.gameObject.layer = parent.gameObject.layer;
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
        return rect;
    }

    internal static Image Paint(RectTransform rect, Color color)
    {
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        return image;
    }

    internal static TMP_Text Text(Transform parent, string value, int x, int y, int w, int h,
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

    internal static Button ActionButton(Transform parent, string caption, int x, int y, int w, int h,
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

    internal void Initialize(AuthApi auth, UserApi users, RectTransform header)
    {
        this.auth = auth;
        this.users = users;
        var groups = new System.Collections.Generic.List<CanvasGroup>();
        foreach (Transform child in transform)
        {
            if (child.GetComponentInChildren<Selectable>())
                groups.Add(child.TryGetComponent<CanvasGroup>(out var group)
                    ? group : child.gameObject.AddComponent<CanvasGroup>());
        }
        blocked = groups.ToArray();

        card = ActionButton(header, "", -16, 8, 218, 48, Open);
        card.name = "Profile";
        var anchor = (RectTransform)card.transform;
        anchor.anchorMin = anchor.anchorMax = anchor.pivot = Vector2.one;
        card.targetGraphic.color = Surface;
        Paint(Box(anchor, "Avatar", 5, 5, 38, 38), Accent).raycastTarget = false;
        initial = Text(anchor, "G", 5, 5, 38, 38, 22, Ink, true);
        cardName = Text(anchor, "Guest", 55, 0, 156, 48, 21, Color.white);
        initial.fontStyle = cardName.fontStyle = FontStyles.Bold;
        RefreshCard();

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
        status = Text(panel, "", 44, 122, 552, 52, 19, Accent);
        status.textWrappingMode = TextWrappingModes.Normal;

        login = Page("Sign in");
        loginName = Field(login, "Username", 0);
        loginPassword = Field(login, "Password", 96, true);
        ActionButton(login, "Log in", 0, 202, 552, 62, () => Submit(false), true);
        ActionButton(login, "Register", 0, 286, 222, 56, () => Show(register));
        ActionButton(login, "Forgot password?", 238, 286, 314, 56, () => Show(recovery));

        register = Page("Create account");
        email = Field(register, "Email", 0);
        username = Field(register, "Username", 85);
        password = Field(register, "Password", 170, true);
        confirm = Field(register, "Confirm password", 255, true);
        ActionButton(register, "Create account", 0, 348, 552, 60, () => Submit(true), true);

        recovery = Page("Reset password");
        Text(recovery, "Password reset emails are not available yet.", 0, 36, 552, 40, 22, Muted);

        details = Page("Account details");
        accountName = Detail("Username", 0);
        accountEmail = Detail("Email", 38);
        memberSince = Detail("Member since", 76);
        Paint(Box(details, "Divider", 0, 124, 552, 2), Slate);
        plays = Detail("Total plays", 136);
        songs = Detail("Songs played", 174);
        average = Detail("Average accuracy", 212);
        combo = Detail("Highest combo", 250);
        ranks = Detail("S ranks", 288);
        retry = ActionButton(details, "Try again", 0, 348, 260, 60, LoadDetails);
        ActionButton(details, "Log out", 292, 348, 260, 60, LogOut);
        closeDetails = ActionButton(panel, "Close", 44, 606, 552, 62, Close, true);

        back = ActionButton(panel, "Back to sign in", 354, 28, 242, 50, () => Show(login));
        guest = ActionButton(panel, "Continue as Guest", 44, 606, 552, 62, Close);
        overlay.gameObject.SetActive(false);
    }

    private RectTransform Page(string name) => Box(panel, name, 44, 178, 552, 420);

    private TMP_Text Detail(string label, int y)
    {
        Text(details, label, 0, y, 204, 36, 20, Muted);
        var value = Text(details, "", 208, y, 344, 36, 22, Color.white);
        value.alignment = TextAlignmentOptions.MidlineRight;
        return value;
    }

    private static TMP_InputField Field(RectTransform page, string name, int y, bool secret = false)
    {
        Text(page, name, 0, y, 552, 26, 20, Muted);
        var box = Box(page, name, 0, y + 28, 552, 48);
        var background = Paint(box, Surface);
        var viewport = Box(box, "Viewport", 12, 0, 528, 48);
        viewport.gameObject.AddComponent<RectMask2D>();
        var label = Text(viewport, "", 0, 0, 528, 48, 22, Color.white);
        label.overflowMode = TextOverflowModes.Overflow;
        box.gameObject.SetActive(false);
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.targetGraphic = background;
        input.textViewport = viewport;
        input.textComponent = label;
        input.richText = false;
        if (secret) input.contentType = TMP_InputField.ContentType.Password;
        box.gameObject.SetActive(true);
        return input;
    }

    private void RefreshCard()
    {
        bool signedIn = ProfileManager.IsSignedIn;
        cardName.text = signedIn ? ProfileManager.Active.Username : "Guest";
        initial.text = System.Globalization.StringInfo.GetNextTextElement(cardName.text);
        card.name = signedIn ? "Account details" : "Sign in";
    }

    private void Submit(bool creating)
    {
        if (busy) return;
        var name = creating ? username.text : loginName.text;
        var pass = creating ? password.text : loginPassword.text;
        if (name.Length < 3 || name.Length > 32 || name.Contains("@") || System.Text.RegularExpressions.Regex.IsMatch(name, @"\s"))
            status.text = "Username needs 3–32 characters without spaces or @.";
        else if (string.IsNullOrWhiteSpace(pass) || pass.Length > 128 || (creating && pass.Length < 8))
            status.text = creating ? "Enter a password of 8–128 characters." : "Enter your password.";
        else if (creating && (email.text.Length > 255 || !System.Text.RegularExpressions.Regex.IsMatch(email.text, @"^[^@\s]+@[^@\s]+\z")))
            status.text = "Enter a valid email address.";
        else if (creating && pass != confirm.text)
            status.text = "Passwords do not match.";
        else
        {
            busy = true;
            status.text = creating ? "Creating account…" : "Signing in…";
            if (creating)
                StartCoroutine(auth.Register(name, email.text, pass, result => OnRegistered(result, name)));
            else
                StartCoroutine(auth.Login(name, pass, OnLoggedIn));
        }
    }

    private void OnRegistered(AuthApi.Result result, string name)
    {
        if (!FinishSubmit(result)) return;
        Show(login);
        loginName.text = name;
        status.text = "Account created. Sign in with your username.";
    }

    private void OnLoggedIn(AuthApi.Result result)
    {
        if (!FinishSubmit(result)) return;
        RefreshCard();
        Close();
    }

    private bool FinishSubmit(AuthApi.Result result)
    {
        busy = false;
        if (result == AuthApi.Result.Success) return true;

        status.text = result switch
        {
            AuthApi.Result.InvalidInput => "Check the required fields and try again.",
            AuthApi.Result.InvalidCredentials => "Invalid username or password.",
            AuthApi.Result.Duplicate => "Username or email already in use.",
            AuthApi.Result.ProfileError => "Could not open your profile. Please try again.",
            _ => "Cannot reach the account service. Try again later."
        };
        return false;
    }

    private void Open()
    {
        foreach (var group in blocked) group.interactable = false;
        card.interactable = false;
        overlay.gameObject.SetActive(true);
        Show(ProfileManager.IsSignedIn ? details : login);
        if (ProfileManager.IsSignedIn) LoadDetails();
    }

    private void LoadDetails()
    {
        // The player can close the panel or log out while waiting for the server.
        int request = ++detailsRequest;
        retry.gameObject.SetActive(false);
        closeDetails.Select();
        status.text = "Loading account details…";
        accountName.text = ProfileManager.Active.Username;
        accountEmail.text = memberSince.text = "—";
        plays.text = songs.text = average.text = combo.text = ranks.text = "—";
        StartCoroutine(users.GetMe((result, account) =>
        {
            if (request != detailsRequest) return;
            if (result == UserApi.Result.SignInRequired)
            {
                var name = ProfileManager.Active.Username;
                ProfileManager.SignOut();
                RefreshCard();
                Show(login);
                loginName.text = name;
                status.text = "Your session ended. Please sign in again.";
            }
            else if (result == UserApi.Result.Unavailable)
            {
                status.text = "Could not load account details. You can keep playing.";
                retry.gameObject.SetActive(true);
            }
            else
            {
                status.text = "";
                var stats = account.statistics ?? new UserApi.Statistics();
                plays.text = stats.plays.ToString("N0");
                songs.text = stats.songs.ToString("N0");
                average.text = stats.plays > 0 ? $"{stats.averageAccuracy:F2}%" : "—";
                combo.text = stats.highestCombo.ToString("N0");
                ranks.text = stats.sRanks.ToString("N0");
                accountName.text = account.username;
                accountEmail.text = account.email;
                memberSince.text = account.CreatedAt.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
            }
        }));
    }

    private void LogOut()
    {
        ProfileManager.SignOut();
        RefreshCard();
        Close();
    }

    private void ClearDetails()
    {
        ++detailsRequest;
        accountName.text = accountEmail.text = memberSince.text = "";
    }

    private void Show(RectTransform page)
    {
        if (busy) return;
        loginPassword.text = password.text = confirm.text = "";
        status.text = "";
        title.text = page.name;
        login.gameObject.SetActive(page == login);
        register.gameObject.SetActive(page == register);
        recovery.gameObject.SetActive(page == recovery);
        bool viewingAccount = page == details;
        if (!viewingAccount) ClearDetails();
        details.gameObject.SetActive(viewingAccount);
        back.gameObject.SetActive(page != login && !viewingAccount);
        guest.gameObject.SetActive(!viewingAccount);
        closeDetails.gameObject.SetActive(viewingAccount);
        if (!viewingAccount) guest.Select();
    }

    private void Close()
    {
        if (busy) return;
        ClearDetails();
        loginName.text = username.text = email.text = "";
        loginPassword.text = password.text = confirm.text = "";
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
        if (login.gameObject.activeSelf || details.gameObject.activeSelf) Close();
        else Show(login);
    }
}
