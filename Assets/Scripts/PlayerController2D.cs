using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(50)]
[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(SpriteRenderer))]
[RequireComponent(typeof(BoxCollider2D))]
[RequireComponent(typeof(Animator))]
public sealed class PlayerController2D : MonoBehaviour
{
    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int VerticalVelocityHash = Animator.StringToHash("VerticalVelocity");
    static readonly int IsGroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int LandHash = Animator.StringToHash("Land");

    [SerializeField] Transform groundCheck;
    [SerializeField] float moveSpeed = 6f;
    [SerializeField] float jumpForce = 18.75f;
    [SerializeField] float jumpCooldown = 0.5f;
    [SerializeField] float groundCheckRadius = 0.22f;
    [SerializeField] float failBelowCameraMargin = 2.5f;
    [SerializeField] float riseIgnoreVelocity = 0.05f;
    [SerializeField] float dropThroughDuration = 1f;

    Rigidbody2D _rb;
    SpriteRenderer _sr;
    BoxCollider2D _col;
    Animator _anim;
    bool _wasGrounded;
    bool _jumpRequested;
    float _moveInput;
    float _lastJumpTime = -999f;
    float _referenceSpriteHeight;
    Vector3 _baseScale;
    Vector2 _baseColliderSize;
    Vector2 _baseColliderOffset;
    Vector3 _baseGroundCheckLocalPos;
    float _referenceHeadTopLocalY;
    Transform _headAnchor;
    readonly List<DropThroughIgnore> _dropThroughIgnores = new();

    struct DropThroughIgnore
    {
        public Collider2D Collider;
        public float EndTime;
    }

    void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _sr = GetComponent<SpriteRenderer>();
        _col = GetComponent<BoxCollider2D>();
        _anim = GetComponent<Animator>();
        _baseScale = transform.localScale;
        if (_baseScale.sqrMagnitude < 0.0001f)
            _baseScale = Vector3.one;

        if (_sr.sprite != null)
            _referenceSpriteHeight = _sr.sprite.bounds.size.y;

        FitColliderToSprite();
        _baseColliderSize = _col.size;
        _baseColliderOffset = _col.offset;
        CacheReferenceHeadTopLocalY();
        EnsureHeadAnchor();

        if (groundCheck != null)
            _baseGroundCheckLocalPos = groundCheck.localPosition;
    }

    public Transform HeadAnchor => _headAnchor;

    void CacheReferenceHeadTopLocalY()
    {
        if (_sr != null && _sr.sprite != null)
            _referenceHeadTopLocalY = _sr.sprite.bounds.max.y;
        else
            _referenceHeadTopLocalY = _baseColliderOffset.y + _baseColliderSize.y * 0.5f;
    }

    void EnsureHeadAnchor()
    {
        if (_headAnchor != null)
            return;

        var anchorGo = new GameObject("HeadAnchor");
        _headAnchor = anchorGo.transform;
        _headAnchor.SetParent(transform, false);
        _headAnchor.localPosition = new Vector3(0f, _referenceHeadTopLocalY, 0f);
    }

    public void ApplyBaseScale(Vector3 scale)
    {
        _baseScale = scale;
        transform.localScale = scale;
        EnsureHeadAnchor();
        if (_headAnchor != null)
            _headAnchor.localPosition = new Vector3(0f, _referenceHeadTopLocalY, 0f);
    }

    void LateUpdate()
    {
        if (GameManager.IsGameOver || _sr.sprite == null || _referenceSpriteHeight <= 0f)
            return;

        StabilizeSpriteScale();
        UpdateHeadAnchor();
    }

    void UpdateHeadAnchor()
    {
        if (_headAnchor == null)
            return;

        _headAnchor.localPosition = new Vector3(0f, _referenceHeadTopLocalY, 0f);
    }

    void StabilizeSpriteScale()
    {
        var spriteHeight = _sr.sprite.bounds.size.y;
        if (spriteHeight <= 0.0001f)
            return;

        var scaleMul = _referenceSpriteHeight / spriteHeight;
        transform.localScale = _baseScale * scaleMul;
        _col.size = _baseColliderSize / scaleMul;
        _col.offset = _baseColliderOffset / scaleMul;

        if (groundCheck != null)
            groundCheck.localPosition = _baseGroundCheckLocalPos / scaleMul;
    }

    void FitColliderToSprite()
    {
        if (_sr.sprite == null)
            return;

        var b = _sr.sprite.bounds;
        _col.size = new Vector2(b.size.x * 0.72f, b.size.y * 0.92f);
        _col.offset = new Vector2(b.center.x, b.center.y + b.size.y * 0.02f);

        if (groundCheck != null)
            groundCheck.localPosition = new Vector3(0f, b.min.y + 0.04f, 0f);
    }

    void Update()
    {
        if (GameManager.IsGameOver)
            return;

        _moveInput = ReadHorizontal();

        if (_moveInput > 0.01f)
            _sr.flipX = false;
        else if (_moveInput < -0.01f)
            _sr.flipX = true;

        CleanupDropThroughIgnores();

        if (ReadDropThroughPressed() && IsGrounded())
            TryDropThrough();
        else
            RequestJump();

        if (IsBelowCameraFailLine())
            GameManager.FailGame();

        var grounded = IsGrounded();
        UpdateAnimator(_moveInput, grounded);
        GameAudioController.Instance?.UpdateMovementSfx(_moveInput * moveSpeed, grounded);
    }

    void RequestJump()
    {
        if (!ReadJumpPressed())
            return;

        if (Time.time < _lastJumpTime + jumpCooldown)
            return;

        _jumpRequested = true;
    }

    void TryDropThrough()
    {
        var standing = GetStandingCloudCollider();
        if (standing == null)
            return;

        _dropThroughIgnores.Add(new DropThroughIgnore
        {
            Collider = standing,
            EndTime = Time.time + dropThroughDuration
        });

        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, -3.5f);
        UpdateCloudCollisionIgnores();
    }

    void FixedUpdate()
    {
        if (GameManager.IsGameOver)
            return;

        _rb.linearVelocity = new Vector2(_moveInput * moveSpeed, _rb.linearVelocity.y);
        UpdateCloudCollisionIgnores();

        if (!_jumpRequested)
            return;

        _jumpRequested = false;
        _lastJumpTime = Time.time;
        _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
        GameAudioController.Instance?.PlayJump();
    }

    void CleanupDropThroughIgnores()
    {
        for (var i = _dropThroughIgnores.Count - 1; i >= 0; i--)
        {
            if (Time.time >= _dropThroughIgnores[i].EndTime)
                _dropThroughIgnores.RemoveAt(i);
        }
    }

    bool IsDropThroughIgnored(Collider2D cloudCol)
    {
        for (var i = 0; i < _dropThroughIgnores.Count; i++)
        {
            var entry = _dropThroughIgnores[i];
            if (entry.Collider == cloudCol && Time.time < entry.EndTime)
                return true;
        }

        return false;
    }

    void UpdateCloudCollisionIgnores()
    {
        var risingIgnore = _rb.linearVelocity.y > riseIgnoreVelocity && !IsGrounded();

        foreach (var cloudCol in CloudPlatformCollider.AllColliders)
        {
            if (cloudCol == null)
                continue;

            var ignore = risingIgnore || IsDropThroughIgnored(cloudCol);
            Physics2D.IgnoreCollision(_col, cloudCol, ignore);
        }

    }

    static float ReadHorizontal()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return 0f;

        var h = 0f;
        if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
            h -= 1f;
        if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
            h += 1f;
        return h;
    }

    static bool ReadJumpPressed()
    {
        var keyboard = Keyboard.current;
        return keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
    }

    static bool ReadDropThroughPressed()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null)
            return false;

        var downHeld = keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed;
        return downHeld && keyboard.spaceKey.wasPressedThisFrame;
    }

    Collider2D GetStandingCloudCollider()
    {
        if (groundCheck == null)
            return null;

        var hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius);
        foreach (var hit in hits)
        {
            if (hit == null || hit == _col)
                continue;
            if (hit.CompareTag("Cloud"))
                return hit;
        }

        return null;
    }

    void UpdateAnimator(float horizontal, bool grounded)
    {
        if (_anim == null || !_anim.isActiveAndEnabled)
            return;

        if (grounded && !_wasGrounded && _rb.linearVelocity.y <= 0.2f)
        {
            _anim.SetTrigger(LandHash);
            GameAudioController.Instance?.PlayLand();
        }

        _wasGrounded = grounded;
        _anim.SetBool(IsGroundedHash, grounded);
        _anim.SetFloat(SpeedHash, Mathf.Abs(horizontal));

        var animVerticalVelocity = _rb.linearVelocity.y;
        if (IsActivelyDroppingThrough())
            animVerticalVelocity = -4f;

        _anim.SetFloat(VerticalVelocityHash, animVerticalVelocity);
    }

    bool IsActivelyDroppingThrough()
    {
        for (var i = 0; i < _dropThroughIgnores.Count; i++)
        {
            if (Time.time < _dropThroughIgnores[i].EndTime)
                return true;
        }

        return false;
    }

    bool IsBelowCameraFailLine()
    {
        var cam = Camera.main;
        if (cam == null)
            return transform.position.y < -11f;

        var failY = cam.transform.position.y - cam.orthographicSize - failBelowCameraMargin;
        return transform.position.y < failY;
    }

    bool IsGrounded()
    {
        if (groundCheck == null)
            return false;

        var hits = Physics2D.OverlapCircleAll(groundCheck.position, groundCheckRadius);
        foreach (var hit in hits)
        {
            if (hit == null || hit == _col)
                continue;
            if (IsDropThroughIgnored(hit))
                continue;
            if (hit.CompareTag("Cloud") && _rb.linearVelocity.y <= 0.02f)
                return true;
        }

        return false;
    }
}
