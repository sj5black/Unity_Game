using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CircleCollider2D))]
public sealed class HealthPickup : MonoBehaviour
{
    [SerializeField] float healAmount = 28f;
    [SerializeField] float bobAmplitude = 0.1f;
    [SerializeField] float bobSpeed = 2.2f;
    [SerializeField] float pulseSpeed = 2.5f;

    Transform _visualRoot;
    Transform _glow;
    Transform _core;
    Transform _highlight;
    Vector3 _basePosition;
    float _phase;

    void Awake()
    {
        BuildVisuals();

        var col = GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.32f;

        _basePosition = transform.position;
        _phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (GameManager.IsGameOver)
            return;

        var bob = Mathf.Sin(Time.time * bobSpeed + _phase) * bobAmplitude;
        transform.position = _basePosition + new Vector3(0f, bob, 0f);

        var pulse = 1f + Mathf.Sin(Time.time * pulseSpeed + _phase) * 0.06f;
        if (_visualRoot != null)
            _visualRoot.localScale = Vector3.one * 0.62f * pulse;

        if (_glow != null)
            _glow.localScale = Vector3.one * (1.55f + Mathf.Sin(Time.time * pulseSpeed + _phase) * 0.08f);
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController2D>() == null)
            return;

        if (GameManager.RestoreHealth(healAmount))
            Destroy(gameObject);
    }

    void BuildVisuals()
    {
        _visualRoot = new GameObject("VisualRoot").transform;
        _visualRoot.SetParent(transform, false);

        _glow = CreateSpriteChild("Glow", CreateSoftCircleSprite(64, 0.42f, 1.8f),
            new Color(1f, 1f, 1f, 0.28f), 4, Vector3.one * 1.55f);

        _core = CreateSpriteChild("Core", CreateSoftCircleSprite(48, 0.92f, 2.2f),
            Color.white, 6, Vector3.one);

        _highlight = CreateSpriteChild("Highlight", CreateSoftCircleSprite(24, 0.75f, 1.5f),
            new Color(1f, 1f, 1f, 0.85f), 7, new Vector3(0.14f, 0.16f, 0f) * 0.55f);

        var ring = CreateSpriteChild("Ring", CreateRingSprite(56, 0.88f, 0.96f, 2f),
            new Color(1f, 1f, 1f, 0.5f), 5, Vector3.one * 1.12f);
        ring.localRotation = Quaternion.identity;
    }

    Transform CreateSpriteChild(string name, Sprite sprite, Color color, int sortingOrder, Vector3 localScale)
    {
        var go = new GameObject(name);
        go.transform.SetParent(_visualRoot, false);
        go.transform.localScale = localScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = sortingOrder;
        return go.transform;
    }

    static Sprite CreateSoftCircleSprite(int size, float radiusNorm, float edgeSoftness)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = (size - 1) * 0.5f;
        var radius = size * radiusNorm * 0.5f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                var alpha = 1f - Mathf.Clamp01((dist - radius) / edgeSoftness);
                alpha = alpha * alpha;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static Sprite CreateRingSprite(int size, float innerNorm, float outerNorm, float softness)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = (size - 1) * 0.5f;
        var inner = size * innerNorm * 0.5f;
        var outer = size * outerNorm * 0.5f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                var ring = 0f;
                if (dist >= inner && dist <= outer)
                {
                    var edgeIn = Mathf.Clamp01((dist - inner) / softness);
                    var edgeOut = 1f - Mathf.Clamp01((dist - (outer - softness)) / softness);
                    ring = Mathf.Min(edgeIn, edgeOut);
                }

                tex.SetPixel(x, y, new Color(1f, 1f, 1f, ring));
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
