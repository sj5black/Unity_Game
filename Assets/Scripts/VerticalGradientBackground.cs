using UnityEngine;

[DisallowMultipleComponent]
public sealed class VerticalGradientBackground : MonoBehaviour
{
    // Sampled from Cloud.png dominant sky-fill: RGB(232, 240, 248)
    public static readonly Color SkyColor = new Color32(232, 240, 248, 255);

    [SerializeField] Color skyColor = SkyColor;

    Transform _quad;
    Camera _camera;

    void Awake()
    {
        _camera = GetComponent<Camera>();
        if (_camera == null)
            _camera = Camera.main;

        if (_camera != null)
            _camera.backgroundColor = skyColor;

        CreateBackground();
    }

    void LateUpdate()
    {
        if (_quad == null || _camera == null)
            return;

        var camY = _camera.transform.position.y;
        _quad.position = new Vector3(_camera.transform.position.x, camY, 0f);

        var halfH = _camera.orthographicSize;
        var halfW = halfH * _camera.aspect;
        _quad.localScale = new Vector3(halfW * 2.2f, halfH * 2.2f, 1f);
    }

    void CreateBackground()
    {
        var tex = new Texture2D(1, 2, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        tex.SetPixel(0, 0, skyColor);
        tex.SetPixel(0, 1, skyColor);
        tex.Apply();

        var sprite = Sprite.Create(tex, new Rect(0, 0, 1, 2), new Vector2(0.5f, 0.5f), 1f);
        var go = new GameObject("SkyBackground");
        go.transform.SetParent(transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = Color.white;
        sr.sortingOrder = -100;
        _quad = go.transform;
    }
}
