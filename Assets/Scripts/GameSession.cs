using UnityEngine;

public sealed class GameSession : MonoBehaviour
{
    Transform _player;

    void Awake()
    {
        _player = Object.FindFirstObjectByType<PlayerController2D>()?.transform;
    }

    void Update()
    {
        if (_player != null)
            GameManager.UpdateAltitude(_player.position.y);

        GameManager.DrainHealth(Time.deltaTime);
    }
}
