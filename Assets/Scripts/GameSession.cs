using UnityEngine;

public sealed class GameSession : MonoBehaviour
{
    void Update()
    {
        GameManager.AddTime(Time.deltaTime);
    }
}
