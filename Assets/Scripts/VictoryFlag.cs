using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public sealed class VictoryFlag : MonoBehaviour
{
    void Awake()
    {
        var sr = GetComponent<SpriteRenderer>();
        var box = GetComponent<BoxCollider2D>();
        if (sr.sprite == null)
            return;

        var b = sr.sprite.bounds;
        box.isTrigger = true;
        box.size = b.size * 0.55f;
        box.offset = b.center;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerController2D>() == null)
            return;

        GameManager.EndGame();
    }
}
