using LucasoftArts.InfiniteCharacterForge;
using UnityEngine;

/// <summary>
/// Враг-метатель: замечает героя на расстоянии, разворачивается к нему
/// и бросает жёлудь по баллистической траектории.
/// </summary>
public class ThrowerEnemy : EnemyBase
{
    [Header("Метание")]
    public float sightRange = 13f;
    public float sightHeight = 4.5f;
    public float throwCooldown = 2f;
    public float firstThrowDelay = 0.6f;
    public float acornSpeed = 9f;
    public float acornGravity = 11f;
    public Sprite acornSprite;

    private float _cooldown;
    private bool _throwing;
    private bool _facingRight;

    protected override void Awake()
    {
        base.Awake();

        _cooldown = firstThrowDelay;

        if (visual != null && visual.Animator != null)
            visual.Animator.ThrowMoment += OnThrowMoment;
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (visual != null && visual.Animator != null)
            visual.Animator.ThrowMoment -= OnThrowMoment;
    }

    protected override void Update()
    {
        base.Update();

        if (dead) return;
        if (player != null && player.level != null && !player.level.IsPlaying) return;

        if (_cooldown > 0f) _cooldown -= Time.deltaTime;

        if (player == null || player.IsDead)
        {
            if (visual != null && visual.Animator != null && !_throwing &&
                visual.Animator.CurrentAnimation != ForgeAnimation.Idle)
            {
                visual.Animator.speed = 1f;
                visual.Animator.Play(ForgeAnimation.Idle);
            }
            return;
        }

        Vector2 delta = (Vector2)player.transform.position - (Vector2)transform.position;

        if (!CanSeePlayer(delta))
        {
            if (!_throwing && visual != null && visual.Animator != null &&
                visual.Animator.CurrentAnimation != ForgeAnimation.Idle &&
                visual.Animator.CurrentAnimation != ForgeAnimation.Hurt)
            {
                visual.Animator.speed = 1f;
                visual.Animator.Play(ForgeAnimation.Idle);
            }
            return;
        }

        _facingRight = delta.x >= 0f;
        if (sr != null) sr.flipX = !_facingRight;

        if (!_throwing && _cooldown <= 0f && visual != null && visual.Animator != null)
        {
            _throwing = true;
            visual.Animator.speed = 1.6f;
            visual.Animator.Play(ForgeAnimation.Throw, true);
        }
    }

    private bool CanSeePlayer(Vector2 delta)
    {
        return Mathf.Abs(delta.x) <= sightRange && Mathf.Abs(delta.y) <= sightHeight;
    }

    private void OnThrowMoment()
    {
        if (!_throwing || dead || player == null || player.IsDead) return;

        Vector2 from = (Vector2)transform.position + new Vector2(_facingRight ? 0.3f : -0.3f, 0.72f);
        Vector2 target = (Vector2)player.transform.position + new Vector2(0f, 0.5f);
        Vector2 delta = target - from;

        float flightTime = Mathf.Clamp(Mathf.Abs(delta.x) / Mathf.Max(0.1f, acornSpeed), 0.55f, 1.7f);
        float vx = delta.x / flightTime;
        float vy = (delta.y + 0.5f * acornGravity * flightTime * flightTime) / flightTime;

        AcornProjectile.Spawn(from, new Vector2(vx, vy), acornGravity, acornSprite,
            AcornProjectile.Target.Player, contactDamage, 0.7f);

        if (audioPlayer != null) audioPlayer.PlayThrow();
    }

    protected override void OnAnimationCompleted(ForgeAnimation animation)
    {
        if (animation == ForgeAnimation.Throw)
        {
            _throwing = false;
            _cooldown = throwCooldown;
            if (visual != null && visual.Animator != null) visual.Animator.speed = 1f;
        }
        else if (animation == ForgeAnimation.Hurt)
        {
            _throwing = false;
            if (visual != null && visual.Animator != null) visual.Animator.speed = 1f;
        }
    }

    public override void TakeDamage(int amount, Vector2 hitOrigin, float knockback = 3.2f)
    {
        bool wasThrowing = _throwing;
        _throwing = false;
        _cooldown = Mathf.Max(_cooldown, 0.9f);
        base.TakeDamage(amount, hitOrigin, knockback);
        if (wasThrowing && !dead && visual != null && visual.Animator != null)
        {
            visual.Animator.speed = 1f;
            visual.Animator.Play(ForgeAnimation.Hurt, true);
        }
    }
}
