using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(CircleCollider2D))]
public sealed class HealthPickup : MonoBehaviour
{
    const string SpriteResourcePath = "Sprites/rainbow";

    [SerializeField] float healAmount = 28f;
    [SerializeField] float bobAmplitude = 0.1f;
    [SerializeField] float bobSpeed = 2.2f;
    [SerializeField] float pulseSpeed = 2.5f;
    [SerializeField] float worldSize = 1.15f;
    [SerializeField] int sortingOrder = 8;

    static Sprite _cachedSprite;

    Transform _visualRoot;
    Vector3 _basePosition;
    Vector3 _baseScale;
    float _phase;

    void Awake()
    {
        BuildVisual();

        var col = GetComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = 0.42f;

        _basePosition = transform.position;
        _phase = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        if (GameManager.IsGameOver)
            return;

        var bob = Mathf.Sin(Time.time * bobSpeed + _phase) * bobAmplitude;
        transform.position = _basePosition + new Vector3(0f, bob, 0f);

        if (_visualRoot != null)
        {
            var pulse = 1f + Mathf.Sin(Time.time * pulseSpeed + _phase) * 0.06f;
            _visualRoot.localScale = _baseScale * pulse;
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController2D>() == null)
            return;

        if (GameManager.RestoreHealth(healAmount))
        {
            GameAudioController.Instance?.PlayHealthPickup();
            Destroy(gameObject);
        }
    }

    void BuildVisual()
    {
        var sprite = GetSprite();
        _visualRoot = new GameObject("Visual").transform;
        _visualRoot.SetParent(transform, false);

        var sr = _visualRoot.gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;

        if (sprite != null)
        {
            var spriteWorldSize = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            var scale = worldSize / Mathf.Max(spriteWorldSize, 0.01f);
            _baseScale = Vector3.one * scale;
            _visualRoot.localScale = _baseScale;
        }
        else
        {
            _baseScale = Vector3.one * 0.62f;
            _visualRoot.localScale = _baseScale;
        }
    }

    static Sprite GetSprite()
    {
        if (_cachedSprite == null)
            _cachedSprite = Resources.Load<Sprite>(SpriteResourcePath);

        return _cachedSprite;
    }
}
