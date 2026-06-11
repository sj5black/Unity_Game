using UnityEngine;

public sealed class JumpLevelBuilder : MonoBehaviour
{
    [SerializeField] GameObject cloudPrefab;
    [SerializeField] GameObject flagPrefab;
    [SerializeField] Transform levelRoot;
    [SerializeField] float bottomSizeMultiplier = 1.02f;
    [SerializeField] float topSizeMultiplier = 0.48f;
    [SerializeField] float globalScale = 0.84f;
    [SerializeField] float cloudWidthScale = 0.82f;
    [SerializeField] float playerScale = 0.72f;
    [SerializeField] float verticalSpacingMultiplier = 1.35f;
    [SerializeField] float flagScale = 0.22f;

    const float BaseCloudY = -4.6f;

    const float LaneLeft = -3.1f;
    const float LaneCenter = 0f;
    const float LaneRight = 3.1f;

    static readonly Vector2[] CloudPositions =
    {
        new(LaneCenter, -4.6f),
        new(LaneLeft, -2.25f),
        new(LaneRight, -0.05f),
        new(LaneCenter, 2.05f),
        new(LaneLeft, 4.15f),
        new(LaneRight, 6.2f),
        new(LaneLeft, 8.35f),
        new(LaneCenter, 10.45f),
        new(LaneRight, 12.55f),
        new(LaneLeft, 14.65f),
        new(LaneCenter, 16.75f),
        new(LaneRight, 18.85f),
        new(LaneLeft, 20.95f),
        new(LaneRight, 23.05f),
        new(LaneCenter, 25.15f),
        new(LaneLeft, 27.25f),
        new(LaneRight, 29.35f),
    };

    Transform _startCloud;

    void Awake()
    {
        if (cloudPrefab == null || flagPrefab == null)
        {
            Debug.LogWarning($"{nameof(JumpLevelBuilder)}: 프리팹이 설정되지 않았습니다.");
            return;
        }

        GameManager.ResetGame();

        var root = levelRoot != null ? levelRoot : transform;
        Transform topCloud = null;

        var count = CloudPositions.Length;
        for (var i = 0; i < count; i++)
        {
            var cloud = Instantiate(cloudPrefab, root);
            cloud.name = $"Cloud_{i + 1:00}";
            cloud.transform.position = GetCloudPosition(i);
            ApplyCloudVariation(cloud.transform, cloudPrefab.transform.localScale, i, count);

            var platform = cloud.GetComponent<CloudPlatformCollider>();
            if (platform != null)
                platform.Configure();

            if (i == 0)
                _startCloud = cloud.transform;

            topCloud = cloud.transform;
        }

        if (topCloud == null)
            return;

        var flag = Instantiate(flagPrefab, root);
        flag.name = "Flag";
        flag.transform.position = topCloud.position + new Vector3(0f, 1.15f, 0f);
        flag.transform.localScale = Vector3.one * flagScale;
    }

    Vector2 GetCloudPosition(int index)
    {
        var p = CloudPositions[index];
        return new Vector2(p.x, BaseCloudY + (p.y - BaseCloudY) * verticalSpacingMultiplier);
    }

    void Start()
    {
        if (_startCloud != null)
            PlacePlayerOnCloud(_startCloud);
    }

    void ApplyCloudVariation(Transform cloud, Vector3 prefabScale, int index, int total)
    {
        var progress = total > 1 ? index / (float)(total - 1) : 0f;
        var difficultyScale = Mathf.Lerp(bottomSizeMultiplier, topSizeMultiplier, progress);

        var aspectX = Mathf.Lerp(0.52f, 0.88f, Hash01(index, 11));
        var aspectY = Mathf.Lerp(0.58f, 0.95f, Hash01(index, 23));
        var flipX = Hash01(index, 37) > 0.5f ? -1f : 1f;

        cloud.localScale = new Vector3(
            Mathf.Abs(prefabScale.x) * globalScale * difficultyScale * aspectX * cloudWidthScale * flipX,
            prefabScale.y * globalScale * difficultyScale * aspectY,
            1f);
    }

    static float Hash01(int index, int salt)
    {
        var n = Mathf.Sin(index * 12.9898f + salt * 78.233f) * 43758.5453f;
        return n - Mathf.Floor(n);
    }

    void PlacePlayerOnCloud(Transform cloud)
    {
        var player = Object.FindFirstObjectByType<PlayerController2D>();
        if (player == null)
            return;

        var playerScaleVec = Vector3.one * playerScale;
        player.ApplyBaseScale(playerScaleVec);

        var cloudBox = cloud.GetComponent<BoxCollider2D>();
        var playerCol = player.GetComponent<BoxCollider2D>();
        var rb = player.GetComponent<Rigidbody2D>();
        if (cloudBox == null || playerCol == null || rb == null)
            return;

        Physics2D.SyncTransforms();
        var cloudTop = cloudBox.bounds.max.y;
        var offsetY = cloudTop + 0.06f - playerCol.bounds.min.y;
        var pos = player.transform.position;
        pos.x = cloud.position.x;
        pos.y += offsetY;
        player.transform.position = pos;
        rb.position = pos;
        rb.linearVelocity = Vector2.zero;
        Physics2D.SyncTransforms();
    }
}
