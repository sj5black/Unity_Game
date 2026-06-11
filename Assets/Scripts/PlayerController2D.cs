using UnityEngine;
using UnityEngine.InputSystem;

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
    [SerializeField] float jumpForce = 12.5f;
    [SerializeField] float groundCheckRadius = 0.22f;
    [SerializeField] float failFallY = -11f;
    [SerializeField] float riseIgnoreVelocity = 0.05f;

    Rigidbody2D _rb;
    SpriteRenderer _sr;
    BoxCollider2D _col;
    Animator _anim;
    bool _wasGrounded;
    bool _ignoringCloudCollisions;
    float _moveInput;
    float _referenceSpriteHeight;
    Vector3 _baseScale;
    Vector2 _baseColliderSize;
    Vector2 _baseColliderOffset;
    Vector3 _baseGroundCheckLocalPos;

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

        if (groundCheck != null)
            _baseGroundCheckLocalPos = groundCheck.localPosition;
    }

    public void ApplyBaseScale(Vector3 scale)
    {
        _baseScale = scale;
        transform.localScale = scale;
    }

    void LateUpdate()
    {
        if (GameManager.IsGameOver || _sr.sprite == null || _referenceSpriteHeight <= 0f)
            return;

        StabilizeSpriteScale();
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

        if (ReadJumpPressed() && IsGrounded())
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpForce);
            GameAudioController.Instance?.PlayJump();
        }

        if (transform.position.y < failFallY)
            GameManager.FailGame();

        var grounded = IsGrounded();
        UpdateAnimator(_moveInput, grounded);
        GameAudioController.Instance?.UpdateMovementSfx(_moveInput * moveSpeed, grounded);
    }

    void FixedUpdate()
    {
        if (GameManager.IsGameOver)
            return;

        _rb.linearVelocity = new Vector2(_moveInput * moveSpeed, _rb.linearVelocity.y);
        UpdateCloudCollisionIgnores();
    }

    void UpdateCloudCollisionIgnores()
    {
        var ignore = _rb.linearVelocity.y > riseIgnoreVelocity && !IsGrounded();
        if (ignore == _ignoringCloudCollisions)
            return;

        _ignoringCloudCollisions = ignore;
        foreach (var cloudCol in CloudPlatformCollider.AllColliders)
        {
            if (cloudCol != null)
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
        _anim.SetFloat(VerticalVelocityHash, _rb.linearVelocity.y);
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
            if (hit.CompareTag("Cloud") && _rb.linearVelocity.y <= 0.15f)
                return true;
        }

        return false;
    }
}
