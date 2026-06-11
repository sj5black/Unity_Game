using UnityEngine;
using UnityEngine.UI;

[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public sealed class PlayerHealthBar : MonoBehaviour
{
    [SerializeField] float gapAboveHead = 0.08f;
    [SerializeField] Vector2 barPixelSize = new(88f, 12f);
    [SerializeField] float worldScale = 0.012f;

    static readonly Color FillColor = new Color32(24, 220, 52, 255);
    static readonly Color EmptyColor = new Color32(24, 28, 34, 245);
    static readonly Color BorderColor = new Color32(255, 255, 255, 200);

    static Sprite _whiteSprite;

    RectTransform _canvasRect;
    RectTransform _fillRect;
    Transform _barRoot;
    PlayerController2D _player;

    void Awake()
    {
        _player = GetComponent<PlayerController2D>();
        BuildBar();
        GameManager.HealthChanged += OnHealthChanged;
        OnHealthChanged(GameManager.CurrentHealth, GameManager.MaxHealth);
    }

    void OnDestroy()
    {
        GameManager.HealthChanged -= OnHealthChanged;
    }

    void LateUpdate()
    {
        if (_barRoot == null)
            return;

        var anchor = _player != null ? _player.HeadAnchor : null;
        if (anchor != null)
        {
            _barRoot.position = anchor.position + Vector3.up * gapAboveHead;
            return;
        }

        var headTopY = GetFallbackHeadTopY();
        _barRoot.position = new Vector3(transform.position.x, headTopY + gapAboveHead, transform.position.z);
    }

    float GetFallbackHeadTopY()
    {
        var sr = GetComponent<SpriteRenderer>();
        if (sr != null && sr.sprite != null)
            return transform.position.y + sr.sprite.bounds.max.y * Mathf.Abs(transform.lossyScale.y);

        var col = GetComponent<BoxCollider2D>();
        if (col != null)
            return col.bounds.max.y;

        return transform.position.y + 0.5f;
    }

    void OnHealthChanged(float current, float max)
    {
        if (_fillRect == null || max <= 0f)
            return;

        var ratio = Mathf.Clamp01(current / max);
        _fillRect.anchorMax = new Vector2(ratio, 1f);
    }

    void BuildBar()
    {
        var whiteSprite = GetWhiteSprite();

        _barRoot = new GameObject("HealthBarRoot").transform;

        var canvasGo = new GameObject("HealthBarCanvas");
        canvasGo.transform.SetParent(_barRoot, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingOrder = 200;

        _canvasRect = canvasGo.GetComponent<RectTransform>();
        _canvasRect.sizeDelta = barPixelSize;
        _canvasRect.localScale = Vector3.one * worldScale;
        _canvasRect.anchorMin = new Vector2(0.5f, 0f);
        _canvasRect.anchorMax = new Vector2(0.5f, 0f);
        _canvasRect.pivot = new Vector2(0.5f, 0f);
        _canvasRect.anchoredPosition = Vector2.zero;

        var borderGo = new GameObject("Border");
        borderGo.transform.SetParent(canvasGo.transform, false);
        var borderRect = borderGo.AddComponent<RectTransform>();
        Stretch(borderRect);
        var border = borderGo.AddComponent<Image>();
        border.sprite = whiteSprite;
        border.color = BorderColor;

        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRect = bgGo.AddComponent<RectTransform>();
        Stretch(bgRect, 1f);
        var bg = bgGo.AddComponent<Image>();
        bg.sprite = whiteSprite;
        bg.color = EmptyColor;

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(bgGo.transform, false);
        _fillRect = fillGo.AddComponent<RectTransform>();
        _fillRect.anchorMin = Vector2.zero;
        _fillRect.anchorMax = Vector2.one;
        _fillRect.offsetMin = new Vector2(1f, 1f);
        _fillRect.offsetMax = new Vector2(-1f, -1f);

        var fill = fillGo.AddComponent<Image>();
        fill.sprite = whiteSprite;
        fill.color = FillColor;
    }

    static Sprite GetWhiteSprite()
    {
        if (_whiteSprite != null)
            return _whiteSprite;

        var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        _whiteSprite = Sprite.Create(tex, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        return _whiteSprite;
    }

    static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
