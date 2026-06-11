using System.Collections.Generic;
using UnityEngine;

public sealed class JumpLevelBuilder : MonoBehaviour
{
    [SerializeField] GameObject cloudPrefab;
    [SerializeField] Transform levelRoot;
    [SerializeField] Vector2 maxCloudWorldSize = new(2.4f, 1.35f);
    [SerializeField] Vector2 minCloudWorldSize = new(1.8f, 1.05f);
    [SerializeField] float cloudOverlapPadding = 0.2f;
    [SerializeField] float playerScale = 0.72f;
    [SerializeField] float rowStep = 3.8f;
    [SerializeField] float maxHorizontalStep = 3.4f;
    [SerializeField] float chunkHeight = 22f;
    [SerializeField] int initialChunkCount = 2;
    [SerializeField] float spawnAheadDistance = 40f;
    [SerializeField] float despawnBehindDistance = 32f;
    [SerializeField] float healthPickupChance = 0.75f;

    const float SpawnMinX = -5.5f;
    const float SpawnMaxX = 5.5f;
    const float BaseCloudY = -4.6f;
    const int MaxSpawnAttempts = 16;

    readonly List<LevelChunk> _chunks = new();
    readonly List<Bounds> _activeCloudBounds = new();

    Transform _levelContainer;
    Transform _player;
    Sprite _cloudSprite;
    Vector2 _spriteUnitSize;
    float _nextChunkY;
    int _chunkSeed;
    int _globalCloudIndex;
    bool _placedPlayer;
    bool _hasLastSpawn;
    float _lastSpawnX;
    float _lastSpawnTopY;
    float _previousSpawnX;
    float _previousSpawnTopY;
    bool _hasPreviousSpawn;

    sealed class LevelChunk
    {
        public float TopY;
        public readonly List<GameObject> Objects = new();
        public readonly List<Bounds> CloudBounds = new();
    }

    void Awake()
    {
        if (cloudPrefab == null)
        {
            Debug.LogWarning($"{nameof(JumpLevelBuilder)}: 구름 프리팹이 설정되지 않았습니다.");
            return;
        }

        var prefabRenderer = cloudPrefab.GetComponent<SpriteRenderer>();
        if (prefabRenderer == null || prefabRenderer.sprite == null)
        {
            Debug.LogWarning($"{nameof(JumpLevelBuilder)}: Cloud 프리팹에 SpriteRenderer/스프라이트가 없습니다.");
            return;
        }

        _cloudSprite = prefabRenderer.sprite;
        _spriteUnitSize = _cloudSprite.bounds.size;

        GameManager.ResetGame();

        var root = levelRoot != null ? levelRoot : transform;
        _levelContainer = new GameObject("LevelChunks").transform;
        _levelContainer.SetParent(root, false);

        _player = Object.FindFirstObjectByType<PlayerController2D>()?.transform;
        _nextChunkY = BaseCloudY;

        for (var i = 0; i < initialChunkCount; i++)
            SpawnChunk();
    }

    void Update()
    {
        if (_player == null || cloudPrefab == null)
            return;

        var playerY = _player.position.y;
        var topNeeded = playerY + spawnAheadDistance;
        while (_chunks.Count == 0 || _chunks[^1].TopY < topNeeded)
            SpawnChunk();

        for (var i = _chunks.Count - 1; i >= 0; i--)
        {
            if (_chunks[i].TopY >= playerY - despawnBehindDistance)
                continue;

            DestroyChunk(_chunks[i]);
            _chunks.RemoveAt(i);
        }
    }

    void SpawnChunk()
    {
        var chunkBaseY = _nextChunkY;
        var chunkTopY = chunkBaseY + chunkHeight;
        var chunk = new LevelChunk { TopY = chunkTopY };
        var cloudSlots = Mathf.Max(2, Mathf.FloorToInt(chunkHeight / rowStep));

        for (var slot = 0; slot < cloudSlots; slot++)
        {
            var spawned = TrySpawnCloudScattered(chunk, chunkBaseY, chunkTopY, slot);

            if (spawned && !_placedPlayer && _chunks.Count == 0 && slot == 0)
            {
                PlacePlayerOnCloud(chunk.Objects[^1].transform);
                _placedPlayer = true;
            }

            if (spawned && ShouldSpawnHealthPickup(slot))
                TrySpawnHealthPickup(chunk, slot);
        }

        if (!_placedPlayer && _chunks.Count == 0)
        {
            var startSize = Vector2.Lerp(minCloudWorldSize, maxCloudWorldSize, 0.55f);
            if (TrySpawnCloudAtPosition(chunk, new Vector2(0f, chunkBaseY), 0, startSize))
            {
                PlacePlayerOnCloud(chunk.Objects[^1].transform);
                _placedPlayer = true;
            }
        }

        _chunks.Add(chunk);
        _nextChunkY = chunkTopY;
        _chunkSeed++;
    }

    bool ShouldSpawnHealthPickup(int slot)
    {
        if (slot <= 0)
            return false;

        return Hash01(_chunkSeed, slot, 77) < healthPickupChance || slot % 2 == 0;
    }

    bool TrySpawnCloudScattered(LevelChunk chunk, float chunkBaseY, float chunkTopY, int slot)
    {
        for (var attempt = 0; attempt < MaxSpawnAttempts; attempt++)
        {
            var salt = slot * 19 + attempt * 7;
            var worldSize = PickCloudWorldSize(_globalCloudIndex, salt);
            Vector2 position;

            if (!_hasLastSpawn)
            {
                position = new Vector2(0f, chunkBaseY);
            }
            else
            {
                var scatterX = Mathf.Lerp(SpawnMinX, SpawnMaxX, Hash01(_chunkSeed, salt, 1));
                var scatterY = Mathf.Lerp(
                    _lastSpawnTopY + rowStep * 0.45f,
                    Mathf.Min(chunkTopY, _lastSpawnTopY + rowStep * 1.35f),
                    Hash01(_chunkSeed, salt, 2));

                scatterX += (Hash01(_chunkSeed, salt, 4) - 0.5f) * 2.2f;
                scatterY += (Hash01(_chunkSeed, salt, 6) - 0.5f) * 1.4f;

                var maxDx = maxHorizontalStep + 1.2f;
                scatterX = Mathf.Clamp(scatterX, _lastSpawnX - maxDx, _lastSpawnX + maxDx);
                scatterX = Mathf.Clamp(scatterX, SpawnMinX, SpawnMaxX);
                scatterY = Mathf.Clamp(scatterY, chunkBaseY, chunkTopY);

                position = new Vector2(scatterX, scatterY - worldSize.y * 0.5f);
            }

            if (TrySpawnCloudAtPosition(chunk, position, salt, worldSize))
                return true;
        }

        return false;
    }

    Vector2 PickCloudWorldSize(int cloudIndex, int salt)
    {
        var tW = Hash01(cloudIndex, salt + 5);
        var tH = Hash01(cloudIndex, salt + 9);
        return new Vector2(
            Mathf.Lerp(minCloudWorldSize.x, maxCloudWorldSize.x, tW),
            Mathf.Lerp(minCloudWorldSize.y, maxCloudWorldSize.y, tH));
    }

    bool TrySpawnCloudAtPosition(LevelChunk chunk, Vector2 position, int salt, Vector2 worldSize)
    {
        worldSize = ClampWorldSize(worldSize);
        var flipX = Hash01(salt, 37, 1) > 0.5f ? -1f : 1f;
        var estimated = EstimateBounds(position, worldSize);
        if (OverlapsAny(estimated))
            return false;

        var cloud = Instantiate(cloudPrefab, _levelContainer);
        cloud.name = $"Cloud_{_globalCloudIndex + 1:000}";
        cloud.transform.position = position;
        ApplyWorldSize(cloud.transform, worldSize, flipX);

        var platform = cloud.GetComponent<CloudPlatformCollider>();
        if (platform != null)
            platform.Configure();

        Physics2D.SyncTransforms();
        var actualBounds = GetSpriteWorldBounds(cloud.transform);
        actualBounds.Expand(cloudOverlapPadding);

        if (OverlapsAny(actualBounds))
        {
            Destroy(cloud);
            return false;
        }

        chunk.Objects.Add(cloud);
        chunk.CloudBounds.Add(actualBounds);
        _activeCloudBounds.Add(actualBounds);
        _globalCloudIndex++;

        if (_hasLastSpawn)
        {
            _previousSpawnX = _lastSpawnX;
            _previousSpawnTopY = _lastSpawnTopY;
            _hasPreviousSpawn = true;
        }

        _hasLastSpawn = true;
        _lastSpawnX = cloud.transform.position.x;
        _lastSpawnTopY = actualBounds.max.y;
        return true;
    }

    bool TrySpawnHealthPickup(LevelChunk chunk, int slot)
    {
        if (!_hasPreviousSpawn)
            return false;

        var midX = (_previousSpawnX + _lastSpawnX) * 0.5f;
        var midY = (_previousSpawnTopY + _lastSpawnTopY) * 0.5f;

        for (var attempt = 0; attempt < 10; attempt++)
        {
            var salt = slot * 13 + attempt * 5;
            var x = midX + (Hash01(_chunkSeed, salt, 3) - 0.5f) * 2.4f;
            var y = midY + (Hash01(_chunkSeed, salt, 5) - 0.5f) * 1.2f;
            var pickupBounds = new Bounds(new Vector3(x, y, 0f), new Vector3(0.9f, 0.9f, 0.1f));

            if (OverlapsAny(pickupBounds))
                continue;

            chunk.Objects.Add(SpawnHealthPickup(_levelContainer, new Vector2(x, y)));
            return true;
        }

        return false;
    }

    Vector2 ClampWorldSize(Vector2 size)
    {
        return new Vector2(
            Mathf.Clamp(size.x, minCloudWorldSize.x, maxCloudWorldSize.x),
            Mathf.Clamp(size.y, minCloudWorldSize.y, maxCloudWorldSize.y));
    }

    void ApplyWorldSize(Transform cloud, Vector2 worldSize, float flipX)
    {
        if (_spriteUnitSize.x <= 0.001f || _spriteUnitSize.y <= 0.001f)
            return;

        cloud.localScale = new Vector3(
            worldSize.x / _spriteUnitSize.x * flipX,
            worldSize.y / _spriteUnitSize.y,
            1f);
    }

    Bounds EstimateBounds(Vector2 position, Vector2 worldSize)
    {
        var bounds = new Bounds(new Vector3(position.x, position.y, 0f), new Vector3(worldSize.x, worldSize.y, 0.1f));
        bounds.Expand(cloudOverlapPadding);
        return bounds;
    }

    static Bounds GetSpriteWorldBounds(Transform cloud)
    {
        var sr = cloud.GetComponent<SpriteRenderer>();
        return sr != null ? sr.bounds : new Bounds(cloud.position, Vector3.one);
    }

    bool OverlapsAny(Bounds bounds)
    {
        for (var i = 0; i < _activeCloudBounds.Count; i++)
        {
            if (_activeCloudBounds[i].Intersects(bounds))
                return true;
        }

        return false;
    }

    void DestroyChunk(LevelChunk chunk)
    {
        foreach (var bounds in chunk.CloudBounds)
            _activeCloudBounds.Remove(bounds);

        foreach (var obj in chunk.Objects)
        {
            if (obj != null)
                Destroy(obj);
        }

        chunk.Objects.Clear();
        chunk.CloudBounds.Clear();
    }

    static GameObject SpawnHealthPickup(Transform parent, Vector2 position)
    {
        var pickupGo = new GameObject("HealthPickup");
        pickupGo.transform.SetParent(parent, false);
        pickupGo.transform.position = new Vector3(position.x, position.y, 0f);
        pickupGo.AddComponent<HealthPickup>();
        return pickupGo;
    }

    static float Hash01(int seed, int row, int salt)
    {
        var n = Mathf.Sin(seed * 17.17f + row * 12.9898f + salt * 78.233f) * 43758.5453f;
        return n - Mathf.Floor(n);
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

        player.ApplyBaseScale(Vector3.one * playerScale);

        if (player.GetComponent<PlayerHealthBar>() == null)
            player.gameObject.AddComponent<PlayerHealthBar>();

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

        GameManager.SetStartAltitude(pos.y);
    }
}
