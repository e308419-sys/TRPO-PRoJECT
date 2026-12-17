using LucasoftArts.InfiniteCharacterForge;
using UnityEngine;

/// <summary>
/// Враг-ходок: расхаживает туда-сюда по своему участку, разворачиваясь
/// у стены, у края платформы или у границы патруля.
/// </summary>
public class WalkerEnemy : EnemyBase
{
    [Header("Патруль")]
    public float patrolLeft = -62f;
    public float patrolRight = -38f;
    public float moveSpeed = 2.2f;
    public float gravityScale = 3.8f;
    public float groundAheadDistance = 0.55f;
    public float wallCheckDistance = 0.65f;

    private const int GroundMask = 1 << 0;

    private Rigidbody2D _rb;
    private int _direction = -1;
    private float _stunTimer;

    public int Direction
    {
        get { return _direction; }
    }

    protected override void Awake()
    {
        base.Awake();

        _rb = GetComponent<Rigidbody2D>();
        if (_rb != null)
        {
            _rb.gravityScale = gravityScale;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        _direction = patrolRight > patrolLeft ? -1 : 1;
    }

    protected override void Update()
    {
        base.Update();

        if (dead) return;

        if (sr != null) sr.flipX = _direction < 0;

        if (visual != null && visual.Animator != null && _stunTimer <= 0f)
        {
            if (visual.Animator.CurrentAnimation != ForgeAnimation.Hurt)
            {
                visual.Animator.speed = 1.15f;
                visual.Animator.Play(ForgeAnimation.Walk);
            }
        }
    }

    private void FixedUpdate()
    {
        if (dead || _rb == null) return;

        if (player != null && player.level != null && !player.level.IsPlaying)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            return;
        }

        if (_stunTimer > 0f)
        {
            _stunTimer -= Time.fixedDeltaTime;
            return;
        }

        Vector2 pos = _rb.position;
        bool shouldTurn = false;

        if (_direction < 0 && pos.x <= patrolLeft) shouldTurn = true;
        if (_direction > 0 && pos.x >= patrolRight) shouldTurn = true;

        if (!shouldTurn)
        {
            Vector2 aheadFeet = pos + new Vector2(_direction * groundAheadDistance, 0.15f);
            if (!Physics2D.Raycast(aheadFeet, Vector2.down, 1.05f, GroundMask))
                shouldTurn = true;
        }

        if (!shouldTurn)
        {
            Vector2 wallOrigin = pos + new Vector2(0f, 0.45f);
            if (Physics2D.Raycast(wallOrigin, Vector2.right * _direction, wallCheckDistance, GroundMask).collider != null)
                shouldTurn = true;
        }

        if (shouldTurn)
            _direction = -_direction;

        _rb.linearVelocity = new Vector2(_direction * moveSpeed, _rb.linearVelocity.y);
    }

    protected override void ApplyKnockback(Vector2 hitOrigin, float knockback)
    {
        base.ApplyKnockback(hitOrigin, knockback);
        _stunTimer = 0.28f;
    }

    protected override void Die(Vector2 hitOrigin, float knockback)
    {
        base.Die(hitOrigin, knockback);
        if (_rb != null)
        {
            _rb.gravityScale = gravityScale * 0.8f;
            float dir = transform.position.x >= hitOrigin.x ? 1f : -1f;
            _rb.linearVelocity = new Vector2(dir * 2.2f, 3.2f);
        }
    }

    protected override void OnAnimationCompleted(ForgeAnimation animation)
    {
        if (animation == ForgeAnimation.Hurt && visual != null && visual.Animator != null)
        {
            visual.Animator.speed = 1.15f;
            visual.Animator.Play(ForgeAnimation.Walk);
        }
    }
}
