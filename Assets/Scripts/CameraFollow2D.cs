using UnityEngine;

[DisallowMultipleComponent]
public sealed class CameraFollow2D : MonoBehaviour
{
    [SerializeField] Transform target;
    [SerializeField] float smoothness = 7f;
    [SerializeField] Vector3 offset = new(0f, 1.25f, -10f);

    void LateUpdate()
    {
        if (target == null)
            return;

        var desired = target.position + offset;
        var t = 1f - Mathf.Exp(-smoothness * Time.unscaledDeltaTime);
        transform.position = Vector3.Lerp(transform.position, desired, t);
    }
}
