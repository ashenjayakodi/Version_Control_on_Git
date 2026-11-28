using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

// Responsive overlay built once. Screen.safeArea keeps controls clear of notches.
public sealed partial class GitARInterface : MonoBehaviour
{
    ARGitVisualizer app;
    Canvas canvas;
    RectTransform safe, header, footer;
    TextMeshProUGUI branch, status, command, mode, hint;
    Button commit, switchBranch, merge, conflict, reset, move, place;
    TextMeshProUGUI eyebrow, title, legend;
    Sprite rounded;
    Texture2D roundedTexture;
    GameObject overlay;
    Rect lastSafe;
    Vector2 lastSize;
    string lastStatus, lastCommand;
    static readonly Color Ink = new Color(0.88f, 0.94f, 1f);
    static readonly Color Muted = new Color(0.55f, 0.67f, 0.78f);
    static readonly Color Cyan = new Color(0.15f, 0.88f, 0.94f);
    static readonly Color Purple = new Color(0.67f, 0.47f, 1f);
    static readonly Color Panel = new Color(0.035f, 0.065f, 0.105f, 0.96f);

    public void Initialize(ARGitVisualizer visualizer)
    {
        app = visualizer;
        foreach (var old in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) old.gameObject.SetActive(false);
        CreateRoundedSprite();
        overlay = new GameObject("Git AR - interface", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas = overlay.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 10;
        var scaler = overlay.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = 0;
        safe = Rect("Safe area", overlay.transform);
        header = Card("Header", safe, Panel);
        footer = Card("Commands and controls", safe, Panel);
        eyebrow = Text("GIT / SPATIAL LAB", header, 15, Cyan, new Vector2(24, -19), new Vector2(600, 25));
        title = Text("See your history take shape.", header, 32, Ink, new Vector2(24, -48), new Vector2(850, 45));
        mode = Text("", header, 16, Muted, new Vector2(24, -99), new Vector2(950, 30));
        branch = Text("", header, 19, Ink, new Vector2(24, -139), new Vector2(950, 30));
        legend = Text("<color=#26E0F0>main</color>     <color=#AB78FF>feature/auth</color>     <color=#FFCA40>HEAD</color>", header, 17, Muted,
            new Vector2(24, -175), new Vector2(950, 30));
        status = Text("", footer, 21, Ink, new Vector2(24, -18), new Vector2(900, 62));
        command = Text("", footer, 18, Cyan, new Vector2(24, -92), new Vector2(900, 156));
        command.richText = false; // Display conflict markers literally.
        commit = Action("Commit", footer, Cyan, app.GitCommit);
        switchBranch = Action("Create branch", footer, Purple, app.GitBranchOrSwitch);
        merge = Action("Merge to main", footer, Cyan, app.GitMerge);
        conflict = Action("Conflict lesson", footer, new Color(1f, 0.55f, 0.49f), app.ToggleConflictDemo);
        reset = Action("Reset lesson", footer, Muted, app.ResetRepository);
        move = Action(app.IsMobileAR ? "Move graph" : "Recenter", footer, Muted, app.Reposition);
        hint = Text("", safe, 19, Ink, Vector2.zero, new Vector2(850, 70)); hint.alignment = TextAlignmentOptions.Center;
        place = Action("Place graph", safe, Cyan, app.PlaceOnSurface);
        BuildQuiz();
        BuildNarrationControls();
        BuildLessonControls();
        Layout(); Refresh();
    }
    void Update()
    {
        if (!app || !canvas) return;
        if (lastSafe != Screen.safeArea || lastSize != new Vector2(Screen.width, Screen.height)) Layout();
        Refresh();
    }
    void Layout()
    {
        lastSafe = Screen.safeArea; lastSize = new Vector2(Screen.width, Screen.height);
        bool portrait = Screen.height >= Screen.width;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.referenceResolution = portrait ? new Vector2(1080, 1920) : new Vector2(1400, 900);
        safe.anchorMin = new Vector2(lastSafe.xMin / Screen.width, lastSafe.yMin / Screen.height);
        safe.anchorMax = new Vector2(lastSafe.xMax / Screen.width, lastSafe.yMax / Screen.height);
        safe.offsetMin = Vector2.zero; safe.offsetMax = Vector2.zero;
        float width = (portrait ? 1080f : 1400f) * lastSafe.width / Screen.width;
        float panelWidth = Mathf.Min(width - 40, portrait ? 1040 : 1200);
        header.anchorMin = header.anchorMax = new Vector2(0.5f, 1);
        header.pivot = new Vector2(0.5f, 1); header.anchoredPosition = new Vector2(0, -16); header.sizeDelta = new Vector2(panelWidth, portrait ? 330 : 216);
        footer.anchorMin = footer.anchorMax = new Vector2(0.5f, 0);
        footer.pivot = new Vector2(0.5f, 0); footer.anchoredPosition = new Vector2(0, 16); footer.sizeDelta = new Vector2(panelWidth, portrait ? 640 : 408);
        SetTextLayout(eyebrow, portrait ? 26 : 15, 24, portrait ? 26 : 19, panelWidth - 48, 40);
        SetTextLayout(title, portrait ? 48 : 32, 24, portrait ? 72 : 48, panelWidth - 48, portrait ? 70 : 45);
        SetTextLayout(mode, portrait ? 27 : 16, 24, portrait ? 157 : 99, panelWidth - 48, portrait ? 66 : 30);
        SetTextLayout(branch, portrait ? 30 : 19, 24, portrait ? 232 : 139, panelWidth - 48, 40);
        SetTextLayout(legend, portrait ? 28 : 17, 24, portrait ? 280 : 175, panelWidth - 48, 40);
        SetTextLayout(status, portrait ? 32 : 21, 24, 18, panelWidth - 48, portrait ? 100 : 62);
        SetTextLayout(command, portrait ? 28 : 18, 24, portrait ? 135 : 92, panelWidth - 48, portrait ? 235 : 156);
        float buttonWidth = (panelWidth - 72) / 3;
        Button[] buttons = { commit, switchBranch, merge, conflict, reset, move };
        for (int i = 0; i < buttons.Length; i++)
        {
            var rt = (RectTransform)buttons[i].transform;
            rt.anchoredPosition = new Vector2(24 + (i % 3) * (buttonWidth + 12), -(portrait ? 388 : 262) - (i / 3) * (portrait ? 120 : 66));
            rt.sizeDelta = new Vector2(buttonWidth, portrait ? 108 : 54);
            buttons[i].GetComponentInChildren<TextMeshProUGUI>().fontSize = portrait ? 32 : 19;
        }
        var hr = hint.rectTransform; hr.anchorMin = hr.anchorMax = new Vector2(0.5f, 0.5f); hr.pivot = new Vector2(0.5f, 0.5f);
        hr.anchoredPosition = new Vector2(0, 80); hr.sizeDelta = new Vector2(panelWidth - 50, portrait ? 150 : 80);
        hint.fontSize = portrait ? 32 : 19;
        var pr = (RectTransform)place.transform; pr.anchorMin = pr.anchorMax = new Vector2(0.5f, 0.5f); pr.pivot = new Vector2(0.5f, 0.5f);
        pr.anchoredPosition = new Vector2(0, -50); pr.sizeDelta = new Vector2(portrait ? 420 : 300, portrait ? 120 : 62);
        place.GetComponentInChildren<TextMeshProUGUI>().fontSize = portrait ? 36 : 19;
        LayoutQuiz(portrait, panelWidth);
        LayoutLesson(portrait, panelWidth);
    }
    static void SetTextLayout(TextMeshProUGUI text, float font, float x, float y, float width, float height)
    {
        text.fontSize = font; text.rectTransform.anchoredPosition = new Vector2(x, -y); text.rectTransform.sizeDelta = new Vector2(width, height);
    }
    void Refresh()
    {
        var repo = app.Repository;
        mode.text = app.PlacementStatus;
        branch.text = "<color=#FFCA40>HEAD</color>  /  " + repo.Branch + "     " + repo.Head.Label + "     " + repo.Commits.Count + " commits";
        string message = app.AtLimit ? "Lesson limit reached (24 commits). Reset to explore a new history." : repo.Status;
        if (lastStatus != message) { status.text = message; lastStatus = message; }
        if (lastCommand != repo.Command) { command.text = repo.Command; lastCommand = repo.Command; }
        bool enabled = app.IsPlaced && !repo.Conflict;
        commit.interactable = enabled && !app.AtLimit; merge.interactable = enabled && !app.AtLimit;
        switchBranch.interactable = enabled;
        conflict.interactable = app.IsPlaced && app.CanStartConflict;
        reset.interactable = app.IsPlaced;
        move.interactable = app.IsPlaced;
        finishLesson.interactable = app.IsPlaced;
        RefreshNarrationControls();
        switchBranch.GetComponentInChildren<TextMeshProUGUI>().text = repo.Feature == null ? "Create branch" : repo.OnFeature ? "Switch to main" : "Switch to feature";
        conflict.GetComponentInChildren<TextMeshProUGUI>().text = repo.Conflict ? "Resolve conflict" : "Conflict lesson";
        place.gameObject.SetActive(app.IsMobileAR && !app.IsPlaced); place.interactable = app.CanPlace;
        hint.gameObject.SetActive(app.IsMobileAR && !app.IsPlaced);
        hint.text = "SCAN A SURFACE\nAim at a table or floor, then place your graph.";
        RefreshLesson();
    }
    RectTransform Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false); return (RectTransform)obj.transform;
    }
    RectTransform Card(string name, Transform parent, Color color)
    {
        var rt = Rect(name, parent); var image = rt.gameObject.AddComponent<Image>(); image.sprite = rounded; image.type = Image.Type.Sliced; image.color = color;
        // Panels block placement taps while the user is reading the interface.
        image.raycastTarget = true; return rt;
    }
    TextMeshProUGUI Text(string content, Transform parent, float size, Color color, Vector2 position, Vector2 dimensions)
    {
        var rt = Rect(content.Length > 0 ? content : "Text", parent); rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        rt.anchoredPosition = position; rt.sizeDelta = dimensions;
        var text = rt.gameObject.AddComponent<TextMeshProUGUI>(); text.text = content; text.fontSize = size; text.color = color;
        text.raycastTarget = false; text.overflowMode = TextOverflowModes.Ellipsis; return text;
    }
    Button Action(string title, Transform parent, Color accent, UnityAction action)
    {
        var rt = Card(title, parent, new Color(accent.r * 0.15f, accent.g * 0.15f, accent.b * 0.15f, 1));
        rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
        var image = rt.GetComponent<Image>(); image.raycastTarget = true;
        var button = rt.gameObject.AddComponent<Button>(); button.targetGraphic = image;
        var colors = button.colors; colors.highlightedColor = new Color(1.4f, 1.4f, 1.4f); colors.pressedColor = new Color(0.65f, 0.85f, 0.9f);
        colors.disabledColor = new Color(0.4f, 0.4f, 0.4f, 0.5f); button.colors = colors; button.onClick.AddListener(action);
        var text = Text(title, rt, 19, accent, Vector2.zero, Vector2.zero);
        text.alignment = TextAlignmentOptions.Center; text.rectTransform.anchorMin = Vector2.zero; text.rectTransform.anchorMax = Vector2.one;
        text.rectTransform.offsetMin = new Vector2(6, 4); text.rectTransform.offsetMax = new Vector2(-6, -4);
        return button;
    }
    void CreateRoundedSprite()
    {
        roundedTexture = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++)
        {
            float dx = Mathf.Max(12 - x, x - 51, 0), dy = Mathf.Max(12 - y, y - 51, 0);
            roundedTexture.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(12 - Mathf.Sqrt(dx * dx + dy * dy))));
        }
        roundedTexture.Apply(); rounded = Sprite.Create(roundedTexture, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(16, 16, 16, 16));
    }
    void OnDestroy() { if (overlay) Destroy(overlay); if (rounded) Destroy(rounded); if (roundedTexture) Destroy(roundedTexture); }
}
