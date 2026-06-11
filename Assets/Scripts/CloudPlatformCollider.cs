using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class CloudPlatformCollider : MonoBehaviour
{
    static readonly List<BoxCollider2D> Colliders = new();

    [SerializeField] float platformWidthScale = 0.96f;
    [SerializeField] float platformHeightRatio = 0.08f;
    [SerializeField] float platformLiftFromBottom = 0.24f;
    [SerializeField] float minPlatformHeight = 0.12f;
    [SerializeField] float maxPlatformHeight = 0.28f;

    BoxCollider2D _box;

    public static IReadOnlyList<BoxCollider2D> AllColliders => Colliders;

    void OnEnable()
    {
        _box = GetComponent<BoxCollider2D>();
        if (_box != null && !Colliders.Contains(_box))
            Colliders.Add(_box);
    }

    void OnDisable()
    {
        if (_box != null)
            Colliders.Remove(_box);
    }

    void Start() => Configure();

    public void Configure()
    {
        var sr = GetComponent<SpriteRenderer>();
        var box = GetComponent<BoxCollider2D>();
        if (sr == null || box == null || sr.sprite == null)
            return;

        sr.color = Color.white;
        sr.sortingOrder = 1;

        box.isTrigger = false;
        box.usedByEffector = true;

        var b = sr.sprite.bounds;
        var platformHeight = Mathf.Clamp(b.size.y * platformHeightRatio, minPlatformHeight, maxPlatformHeight);
        var platformWidth = b.size.x * platformWidthScale;
        var lift = b.size.y * platformLiftFromBottom;
        box.size = new Vector2(platformWidth, platformHeight);
        box.offset = new Vector2(b.center.x, b.min.y + lift + platformHeight * 0.5f);

        var effector = GetComponent<PlatformEffector2D>();
        if (effector == null)
            effector = gameObject.AddComponent<PlatformEffector2D>();

        effector.useOneWay = true;
        effector.useOneWayGrouping = false;
        effector.surfaceArc = 175f;

        _box = box;
        if (isActiveAndEnabled && !Colliders.Contains(_box))
            Colliders.Add(_box);
    }
}
