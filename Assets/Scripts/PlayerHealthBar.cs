using UnityEngine;
using UnityEngine.UI;

[DisallowMultipleComponent]
public sealed class PlayerHealthBar : MonoBehaviour
{
    [SerializeField] float gapAboveHead = 0.06f;
    [SerializeField] Vector2 barPixelSize = new(88f, 12f);
    [SerializeField] float worldScale = 0.012f;

    static readonly Color FillColor = new(0.28f, 0.9f, 0.42f, 1f);
    static readonly Color EmptyColor = new(0.18f, 0.2f, 0.24f, 0.95f);

    RectTransform _fillRect;
    Transform _barRoot;

    void Awake()
    {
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

        var topY = GetHeadTopY();
        _barRoot.position = new Vector3(transform.position.x, topY + gapAboveHead, transform.position.z);
    }

    float GetHeadTopY()
    {
        var col = GetComponent<BoxCollider2D>();
        if (col != null)
            return col.bounds.max.y;

        var sr = GetComponent<SpriteRenderer>();
        if (sr != null)
            return sr.bounds.max.y;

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
        _barRoot = new GameObject("HealthBarRoot").transform;
        _barRoot.SetParent(transform, false);

        var canvasGo = new GameObject("HealthBarCanvas");
        canvasGo.transform.SetParent(_barRoot, false);

        var canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        canvas.sortingOrder = 200;

        var canvasRect = canvasGo.GetComponent<RectTransform>();
        canvasRect.sizeDelta = barPixelSize;
        canvasRect.localScale = Vector3.one * worldScale;

        var bgGo = new GameObject("Background");
        bgGo.transform.SetParent(canvasGo.transform, false);
        var bgRect = bgGo.AddComponent<RectTransform>();
        Stretch(bgRect);
        var bg = bgGo.AddComponent<Image>();
        bg.color = EmptyColor;

        var borderGo = new GameObject("Border");
        borderGo.transform.SetParent(canvasGo.transform, false);
        var borderRect = borderGo.AddComponent<RectTransform>();
        Stretch(borderRect, -1f);
        var border = borderGo.AddComponent<Image>();
        border.color = new Color(1f, 1f, 1f, 0.45f);

        var fillGo = new GameObject("Fill");
        fillGo.transform.SetParent(bgGo.transform, false);
        _fillRect = fillGo.AddComponent<RectTransform>();
        _fillRect.anchorMin = Vector2.zero;
        _fillRect.anchorMax = Vector2.one;
        _fillRect.offsetMin = new Vector2(1f, 1f);
        _fillRect.offsetMax = new Vector2(-1f, -1f);

        var fill = fillGo.AddComponent<Image>();
        fill.color = FillColor;
    }

    static void Stretch(RectTransform rect, float inset = 0f)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(inset, inset);
        rect.offsetMax = new Vector2(-inset, -inset);
    }
}
