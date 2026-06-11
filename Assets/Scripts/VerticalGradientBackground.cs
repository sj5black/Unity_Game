using UnityEngine;

[DisallowMultipleComponent]
public sealed class VerticalGradientBackground : MonoBehaviour
{
    public static readonly Color SkyColor = new Color32(232, 240, 248, 255);

    [SerializeField] Color skyColor = SkyColor;
    [SerializeField] Color highAltitudeSkyColor = new Color32(18, 28, 58, 255);
    [SerializeField] float darkeningAltitudeRange = 140f;
    [SerializeField] float nightSkyAltitudeThreshold = 300f;
    [SerializeField] float starAltitudeThreshold = 35f;
    [SerializeField] int starCount = 56;
    [SerializeField] Color starColor = new Color32(255, 232, 120, 255);

    readonly Transform[] _segments = new Transform[2];
    readonly SpriteRenderer[] _segmentRenderers = new SpriteRenderer[2];
    readonly Transform[] _stars = new Transform[64];
    readonly SpriteRenderer[] _starRenderers = new SpriteRenderer[64];
    readonly Vector2[] _starOffsets = new Vector2[64];
    readonly float[] _starScales = new float[64];
    readonly float[] _starTwinklePhases = new float[64];

    Camera _camera;
    float _segmentHeight;
    Sprite _skySprite;
    Sprite _starSprite;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
            _camera = Camera.main;

        if (_camera != null)
            _camera.backgroundColor = skyColor;

        CreateSkySprite();
        CreateSegments();
        CreateStars();
        GameManager.AltitudeChanged += OnAltitudeChanged;
        OnAltitudeChanged(GameManager.CurrentAltitude);
    }

    void OnDestroy()
    {
        GameManager.AltitudeChanged -= OnAltitudeChanged;
    }

    void OnAltitudeChanged(float altitude)
    {
        Color currentSky;
        if (altitude >= nightSkyAltitudeThreshold)
        {
            currentSky = Color.black;
        }
        else
        {
            var t = Mathf.Clamp01(Mathf.Max(0f, altitude) / darkeningAltitudeRange);
            currentSky = Color.Lerp(skyColor, highAltitudeSkyColor, t);
        }

        if (_camera != null)
            _camera.backgroundColor = currentSky;

        for (var i = 0; i < _segmentRenderers.Length; i++)
        {
            if (_segmentRenderers[i] != null)
                _segmentRenderers[i].color = currentSky;
        }

        var showStars = altitude >= starAltitudeThreshold;
        for (var i = 0; i < _stars.Length; i++)
        {
            if (_stars[i] == null)
                continue;

            _stars[i].gameObject.SetActive(showStars);
        }
    }

    void LateUpdate()
    {
        if (_camera == null)
            return;

        _segmentHeight = _camera.orthographicSize * 2f;
        var halfW = _camera.orthographicSize * _camera.aspect;
        var segmentScale = new Vector3(halfW * 2.2f, _segmentHeight * 1.02f, 1f);
        var camPos = _camera.transform.position;
        var anchor = Mathf.Floor(camPos.y / _segmentHeight) * _segmentHeight;

        for (var i = 0; i < _segments.Length; i++)
        {
            if (_segments[i] == null)
                continue;

            _segments[i].localScale = segmentScale;
        }

        _segments[0].position = new Vector3(camPos.x, anchor, 0f);
        _segments[1].position = new Vector3(camPos.x, anchor + _segmentHeight, 0f);

        UpdateStars(camPos, halfW);
    }

    void UpdateStars(Vector3 camPos, float halfW)
    {
        var halfH = _camera.orthographicSize;
        var showStars = GameManager.CurrentAltitude >= starAltitudeThreshold;
        if (!showStars)
            return;

        for (var i = 0; i < _stars.Length; i++)
        {
            if (_stars[i] == null)
                continue;

            var offset = _starOffsets[i];
            _stars[i].position = new Vector3(
                camPos.x + offset.x * halfW * 1.08f,
                camPos.y + offset.y * halfH * 1.08f,
                0f);

            var twinkle = 0.72f + Mathf.Sin(Time.time * (1.1f + _starTwinklePhases[i]) + _starTwinklePhases[i] * 5f) * 0.28f;
            if (_starRenderers[i] != null)
                _starRenderers[i].color = starColor * new Color(1f, 1f, 1f, twinkle);

            _stars[i].localScale = Vector3.one * _starScales[i];
        }
    }

    void CreateSkySprite()
    {
        var tex = new Texture2D(1, 2, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixel(0, 0, Color.white);
        tex.SetPixel(0, 1, Color.white);
        tex.Apply();
        _skySprite = Sprite.Create(tex, new Rect(0, 0, 1, 2), new Vector2(0.5f, 0.5f), 1f);
    }

    void CreateSegments()
    {
        for (var i = 0; i < _segments.Length; i++)
        {
            var go = new GameObject($"SkySegment_{i}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _skySprite;
            sr.color = skyColor;
            sr.sortingOrder = -100;
            _segments[i] = go.transform;
            _segmentRenderers[i] = sr;
        }
    }

    void CreateStars()
    {
        _starSprite = CreateStarSprite();
        var count = Mathf.Min(starCount, _stars.Length);

        for (var i = 0; i < count; i++)
        {
            var go = new GameObject($"Star_{i:00}");
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = _starSprite;
            sr.color = starColor;
            sr.sortingOrder = -90;
            _stars[i] = go.transform;
            _starRenderers[i] = sr;

            var hx = Hash01(i, 13) * 2f - 1f;
            var hy = Hash01(i, 47) * 2f - 1f;
            var hx2 = (Hash01(i, 91) - 0.5f) * 0.18f;
            var hy2 = (Hash01(i, 63) - 0.5f) * 0.18f;
            _starOffsets[i] = new Vector2(hx + hx2, hy + hy2);
            _starScales[i] = Mathf.Lerp(0.035f, 0.1f, Hash01(i, 29));
            _starTwinklePhases[i] = Hash01(i, 71) * Mathf.PI * 2f;
            go.SetActive(false);
        }
    }

    static Sprite CreateStarSprite()
    {
        const int size = 16;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var center = (size - 1) * 0.5f;
        var radius = size * 0.22f;

        for (var y = 0; y < size; y++)
        {
            for (var x = 0; x < size; x++)
            {
                var dist = Vector2.Distance(new Vector2(x, y), new Vector2(center, center));
                var alpha = dist <= radius ? 1f : Mathf.Clamp01(radius - dist + 0.8f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
            }
        }

        tex.Apply();
        tex.filterMode = FilterMode.Bilinear;
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    static float Hash01(int index, int salt)
    {
        var n = Mathf.Sin(index * 12.9898f + salt * 78.233f) * 43758.5453f;
        return n - Mathf.Floor(n);
    }
}
