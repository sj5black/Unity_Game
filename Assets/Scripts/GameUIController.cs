using System.Text;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed class GameUIController : MonoBehaviour
{
    [SerializeField] Font uiFont;

    Text _timerText;
    Text _endTitleText;
    Text _endTimeText;
    Text _rankHeaderText;
    Text _rankListText;
    GameObject _endPanel;
    GameObject _rankSection;

    void Awake()
    {
        EnsureEventSystem();
        BuildHud();
        GameManager.GameCleared += OnGameCleared;
        GameManager.GameFailed += OnGameFailed;
    }

    static void EnsureEventSystem()
    {
        if (Object.FindFirstObjectByType<EventSystem>() != null)
            return;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();
    }

    void OnDestroy()
    {
        GameManager.GameCleared -= OnGameCleared;
        GameManager.GameFailed -= OnGameFailed;
    }

    void Update()
    {
        if (_timerText == null || GameManager.IsGameOver)
            return;

        _timerText.text = $"Time {GameManager.ElapsedTime:F2}s";
    }

    void OnGameCleared(float clearTime) => ShowEndPanel("Game Clear!", clearTime, showRank: true);

    void OnGameFailed(float elapsed) => ShowEndPanel("Failed", elapsed, showRank: false);

    void ShowEndPanel(string title, float elapsed, bool showRank)
    {
        if (_timerText != null)
            _timerText.gameObject.SetActive(false);

        if (_endPanel != null)
            _endPanel.SetActive(true);

        if (_endTitleText != null)
            _endTitleText.text = title;

        if (_endTimeText != null)
            _endTimeText.text = $"Your Time  {elapsed:F2}s";

        if (_rankSection != null)
            _rankSection.SetActive(showRank);

        if (showRank && _rankListText != null)
            _rankListText.text = BuildRankListText();
    }

    void BuildHud()
    {
        var font = uiFont != null ? uiFont : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var canvasGo = new GameObject("GameUI");
        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 200;
        var scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.matchWidthOrHeight = 0.5f;
        canvasGo.AddComponent<GraphicRaycaster>();

        _timerText = CreateText(canvasGo.transform, "TimerText", font, 42, TextAnchor.UpperCenter,
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
            new Vector2(0f, -80f), new Vector2(700f, 72f), "Time 0.00s", Color.white);

        _endPanel = new GameObject("EndPanel");
        _endPanel.transform.SetParent(canvasGo.transform, false);
        var overlay = _endPanel.AddComponent<Image>();
        overlay.color = new Color(0.04f, 0.1f, 0.2f, 0.78f);
        StretchFull(overlay.rectTransform);
        _endPanel.SetActive(false);

        var card = CreatePanel(_endPanel.transform, "Card", new Color(1f, 1f, 1f, 0.96f));
        var cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(820f, 920f);
        cardRect.anchoredPosition = Vector2.zero;

        var layout = card.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(56, 56, 64, 56);
        layout.spacing = 28f;
        layout.childAlignment = TextAnchor.UpperCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        _endTitleText = CreateLayoutText(card.transform, "EndTitle", font, 68,
            "Game Clear!", new Color(0.12f, 0.22f, 0.42f), 100f, FontStyle.Bold);

        _endTimeText = CreateLayoutText(card.transform, "EndTime", font, 40,
            "Your Time  0.00s", new Color(0.25f, 0.35f, 0.5f), 64f);

        _rankSection = new GameObject("RankSection");
        _rankSection.transform.SetParent(card.transform, false);
        var rankLayout = _rankSection.AddComponent<VerticalLayoutGroup>();
        rankLayout.spacing = 16f;
        rankLayout.childAlignment = TextAnchor.UpperCenter;
        rankLayout.childControlWidth = true;
        rankLayout.childControlHeight = true;
        rankLayout.childForceExpandWidth = true;
        rankLayout.childForceExpandHeight = false;
        var rankSectionLayout = _rankSection.AddComponent<LayoutElement>();
        rankSectionLayout.flexibleHeight = 1f;

        _rankHeaderText = CreateLayoutText(_rankSection.transform, "RankHeader", font, 34,
            "— Rank —", new Color(0.35f, 0.45f, 0.58f), 52f, FontStyle.Bold);

        _rankListText = CreateLayoutText(_rankSection.transform, "RankList", font, 36,
            BuildRankListText(), new Color(0.18f, 0.28f, 0.42f), 200f);
        _rankListText.lineSpacing = 1.15f;

        var buttonSpacer = new GameObject("ButtonSpacer");
        buttonSpacer.transform.SetParent(card.transform, false);
        buttonSpacer.AddComponent<LayoutElement>().minHeight = 12f;

        CreateLayoutButton(card.transform, font, "Restart", RestartGame);
    }

    static string BuildRankListText()
    {
        var sb = new StringBuilder();
        var ranks = GameManager.GetTopTimes(3);
        for (var i = 0; i < 3; i++)
        {
            if (i < ranks.Count)
                sb.AppendLine($"#{i + 1}   {ranks[i]:F2}s");
            else
                sb.AppendLine($"#{i + 1}   ---");
        }

        return sb.ToString().TrimEnd();
    }

    static void StretchFull(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var image = go.AddComponent<Image>();
        image.color = color;
        return go;
    }

    static Text CreateLayoutText(Transform parent, string name, Font font, int fontSize,
        string content, Color color, float height, FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var layout = go.AddComponent<LayoutElement>();
        layout.minHeight = height;
        layout.preferredHeight = height;

        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.fontStyle = style;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = color;
        text.text = content;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        return text;
    }

    static Text CreateText(Transform parent, string name, Font font, int fontSize,
        TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot,
        Vector2 anchoredPos, Vector2 size, string content, Color color)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var text = go.AddComponent<Text>();
        text.font = font;
        text.fontSize = fontSize;
        text.alignment = anchor;
        text.color = color;
        text.text = content;
        var rect = text.rectTransform;
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = pivot;
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = size;
        return text;
    }

    static void CreateLayoutButton(Transform parent, Font font, string label,
        UnityEngine.Events.UnityAction onClick)
    {
        var go = new GameObject("RestartButton");
        go.transform.SetParent(parent, false);
        var layout = go.AddComponent<LayoutElement>();
        layout.minHeight = 96f;
        layout.preferredHeight = 96f;

        var image = go.AddComponent<Image>();
        image.color = new Color(0.22f, 0.55f, 0.95f, 1f);
        var button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        var labelGo = new GameObject("Label");
        labelGo.transform.SetParent(go.transform, false);
        var labelText = labelGo.AddComponent<Text>();
        labelText.font = font;
        labelText.fontSize = 42;
        labelText.fontStyle = FontStyle.Bold;
        labelText.alignment = TextAnchor.MiddleCenter;
        labelText.color = Color.white;
        labelText.text = label;
        StretchFull(labelText.rectTransform);
    }

    static void RestartGame()
    {
        GameManager.ResetGame();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
