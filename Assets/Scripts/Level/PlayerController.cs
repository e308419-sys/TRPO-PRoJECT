using System;
using LucasoftArts.InfiniteCharacterForge;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Герой: бег, прыжок, удар рукой, бросок жёлудя, здоровье и неуязвимость после урона.
/// Управление: A/D или стрелки — идти, Пробел/W/↑ — прыжок, J/ЛКМ — удар, K/ПКМ — бросок.
/// Геймпад: левый стик, A — прыжок, X — удар, Y — бросок (правый стик — прицел).
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Ссылки")]
    public CharacterVisual visual;
    public LevelController level;
    public CameraFollow cameraFollow;
    public LevelAudio audioPlayer;
    public LevelHUD hud;
    public Sprite acornSprite;

    [Header("Движение")]
    public float moveSpeed = 5.2f;
    public float jumpVelocity = 12.5f;
    public float gravityScale = 3.6f;
    public float fallGravityMultiplier = 1.25f;
    // Ниже этой высоты герой считается упавшим в яму. Пол уровня на y = 1,
    // поэтому порог с запасом ловит падение, даже если герой прижался к стенке ямы.
    public float respawnY = 0.25f;

    [Header("Бой")]
    public int maxHealth = 5;
    public int startingAcorns = 4;
    public int punchDamage = 1;
    public int acornDamage = 1;
    public float acornSpeed = 15.5f;
    public float acornGravity = 5.5f;
    public float hurtInvulnerability = 1.0f;
    public float exitSpeed = 6.8f;

    public event Action<int, int> HealthChanged;
    public event Action<int> AcornsChanged;
    public event Action<string> Notice;

    public int Health
    {
        get { return _health; }
    }

    public int MaxHealth
    {
        get { return maxHealth; }
    }

    public int Acorns
    {
        get { return _acorns; }
    }

    public bool IsDead
    {
        get { return _dead; }
    }

    public bool IsAtFullHealth
    {
        get { return _health >= maxHealth; }
    }

    public bool FacingRight
    {
        get { return _facingRight; }
    }

    public bool IsEnding
    {
        get { return _ending; }
    }

    private const int GroundMask = 1 << 0;
    private const int EnemyMask = 1 << 7;

    private Rigidbody2D _rb;
    private BoxCollider2D _collider;
    private SpriteRenderer _sr;
    private PixelCharacterAnimator _anim;

    private float _moveInput;
    private bool _facingRight = true;
    private int _health;
    private int _acorns;
    private bool _dead;
    private bool _ending;
    private bool _grounded;
    private float _coyoteTimer;
    private float _jumpBufferTimer;
    private float _punchCooldownTimer;
    private float _throwCooldownTimer;
    private float _invulnerableTimer;
    private float _blinkTimer;
    private bool _attacking;
    private bool _throwing;
    private Vector2 _throwDirection = Vector2.right;
    private Vector2 _lastSafePos;
    private float _safeTimer;

    private bool _jumpPressed;
    private bool _punchPressed;
    private bool _throwPressed;
    private bool _throwWithMouse;

    private void Awake()
    {
        _rb = GetComponent<Rigidbody2D>();
        _collider = GetComponent<BoxCollider2D>();
        _sr = GetComponent<SpriteRenderer>();

        if (visual == null) visual = GetComponent<CharacterVisual>();
        if (visual != null)
        {
            visual.EnsureBuilt();
            _anim = visual.Animator;
        }

        _health = maxHealth;
        _acorns = startingAcorns;
        _lastSafePos = _rb != null ? _rb.position : (Vector2)transform.position;

        if (_rb != null)
        {
            _rb.gravityScale = gravityScale;
            _rb.freezeRotation = true;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            _rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        }

        if (_anim != null)
        {
            _anim.AttackMoment += OnAttackMoment;
            _anim.ThrowMoment += OnThrowMoment;
            _anim.AnimationCompleted += OnAnimationCompleted;
        }
    }

    private void Start()
    {
        HealthChanged?.Invoke(_health, maxHealth);
        AcornsChanged?.Invoke(_acorns);
    }

    private void OnDestroy()
    {
        if (_anim != null)
        {
            _anim.AttackMoment -= OnAttackMoment;
            _anim.ThrowMoment -= OnThrowMoment;
            _anim.AnimationCompleted -= OnAnimationCompleted;
        }
    }

    // ─── Обновление ──────────────────────────────────────────────────────────

    private void Update()
    {
        float dt = Time.deltaTime;

        if (_punchCooldownTimer > 0f) _punchCooldownTimer -= dt;
        if (_throwCooldownTimer > 0f) _throwCooldownTimer -= dt;

        if (_ending)
        {
            transform.position += Vector3.right * (exitSpeed * dt);
            if (_anim != null)
            {
                _anim.speed = 1.2f;
                _anim.Play(ForgeAnimation.Run);
            }
            return;
        }

        if (_dead)
        {
            if (_sr != null) _sr.color = Color.white;
            return;
        }

        if (level != null && !level.IsPlaying)
        {
            _moveInput = 0f;
            return;
        }

        UpdateInvulnerability(dt);
        ReadInput();

        if (_jumpPressed) _jumpBufferTimer = 0.12f;
        if (_jumpBufferTimer > 0f) _jumpBufferTimer -= dt;

        UpdateGroundState(dt);

        if (_rb.position.y < respawnY)
        {
            HandleFall();
            return;
        }

        if (_grounded && _rb.linearVelocity.y <= 0.2f)
        {
            _safeTimer += dt;
            if (_safeTimer >= 0.12f)
            {
                _lastSafePos = _rb.position;
                _safeTimer = 0f;
            }
        }
        else
        {
            _safeTimer = 0f;
        }

        if (_jumpBufferTimer > 0f && _coyoteTimer > 0f && !_attacking && !_throwing)
        {
            _rb.linearVelocity = new Vector2(_rb.linearVelocity.x, jumpVelocity);
            _jumpBufferTimer = 0f;
            _coyoteTimer = 0f;
            _grounded = false;

            if (audioPlayer != null) audioPlayer.PlayJump();
            if (_anim != null)
            {
                _anim.speed = 1f;
                _anim.Play(ForgeAnimation.Jump, true);
            }
        }

        if (_punchPressed) TryPunch();
        if (_throwPressed) TryThrow();

        if (!_attacking && !_throwing && Mathf.Abs(_moveInput) > 0.01f)
            _facingRight = _moveInput > 0f;

        if (_sr != null) _sr.flipX = !_facingRight;

        UpdateLocomotionAnimation();
    }

    private void FixedUpdate()
    {
        if (_rb == null || _dead || _ending) return;

        if (level != null && !level.IsPlaying)
        {
            _rb.linearVelocity = new Vector2(0f, _rb.linearVelocity.y);
            return;
        }

        float speedMultiplier = 1f;
        if (_attacking) speedMultiplier = 0.35f;
        else if (_throwing) speedMultiplier = 0.55f;

        float targetX = _moveInput * moveSpeed * speedMultiplier;
        _rb.linearVelocity = new Vector2(targetX, _rb.linearVelocity.y);

        _rb.gravityScale = _rb.linearVelocity.y < -0.5f
            ? gravityScale * fallGravityMultiplier
            : gravityScale;
    }

    // ─── Ввод ────────────────────────────────────────────────────────────────

    private void ReadInput()
    {
        _jumpPressed = false;
        _punchPressed = false;
        _throwPressed = false;
        _throwWithMouse = false;

        float x = 0f;
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        var mouse = Mouse.current;

        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed) x -= 1f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed) x += 1f;

            if (keyboard.spaceKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame ||
                keyboard.upArrowKey.wasPressedThisFrame)
                _jumpPressed = true;

            if (keyboard.jKey.wasPressedThisFrame) _punchPressed = true;
            if (keyboard.kKey.wasPressedThisFrame) _throwPressed = true;
        }

        if (gamepad != null)
        {
            Vector2 stick = gamepad.leftStick.ReadValue();
            if (stick.x < -0.3f) x -= 1f;
            else if (stick.x > 0.3f) x += 1f;

            if (gamepad.dpad.left.isPressed) x -= 1f;
            if (gamepad.dpad.right.isPressed) x += 1f;

            if (gamepad.buttonSouth.wasPressedThisFrame) _jumpPressed = true;
            if (gamepad.buttonWest.wasPressedThisFrame) _punchPressed = true;
            if (gamepad.buttonEast.wasPressedThisFrame) _throwPressed = true;
        }

        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) _punchPressed = true;
            if (mouse.rightButton.wasPressedThisFrame)
            {
                _throwPressed = true;
                _throwWithMouse = true;
            }
        }

        _moveInput = Mathf.Clamp(x, -1f, 1f);
    }

    private void UpdateGroundState(float dt)
    {
        Vector2 feet = _rb.position;
        bool onGround = Physics2D.OverlapBox(feet + new Vector2(0f, 0.03f), new Vector2(0.36f, 0.12f), 0f, GroundMask) != null;
        _grounded = onGround && _rb.linearVelocity.y <= 0.35f;

        if (_grounded) _coyoteTimer = 0.1f;
        else if (_coyoteTimer > 0f) _coyoteTimer -= dt;
    }

    private void UpdateInvulnerability(float dt)
    {
        if (_invulnerableTimer > 0f)
        {
            _invulnerableTimer -= dt;
            if (_sr != null)
            {
                _blinkTimer -= dt;
                if (_blinkTimer <= 0f)
                {
                    _blinkTimer = 0.07f;
                    var c = _sr.color;
                    c.a = c.a > 0.5f ? 0.35f : 1f;
                    _sr.color = c;
                }
            }
        }
        else if (_sr != null && _sr.color.a < 1f)
        {
            _sr.color = Color.white;
        }
    }

    // ─── Атака ───────────────────────────────────────────────────────────────

    private void TryPunch()
    {
        if (_punchCooldownTimer > 0f || _attacking || _throwing) return;

        _attacking = true;
        _punchCooldownTimer = 0.42f;

        if (audioPlayer != null) audioPlayer.PlayPunch();
        if (_anim != null)
        {
            _anim.speed = 1.75f;
            _anim.Play(ForgeAnimation.Attack, true);
        }
    }

    private void OnAttackMoment()
    {
        if (!_attacking || _dead) return;
        DoPunchHit();
    }

    private void DoPunchHit()
    {
        Vector2 origin = _rb != null ? _rb.position : (Vector2)transform.position;
        float dir = _facingRight ? 1f : -1f;
        Vector2 center = origin + new Vector2(dir * 0.72f, 0.58f);
        Vector2 size = new Vector2(1.2f, 1.0f);

        Collider2D[] hits = Physics2D.OverlapBoxAll(center, size, 0f, EnemyMask);
        bool hitAny = false;

        for (int i = 0; i < hits.Length; i++)
        {
            var enemy = hits[i].GetComponentInParent<EnemyBase>();
            if (enemy == null || enemy.IsDead) continue;

            enemy.TakeDamage(punchDamage, origin, 3.2f);
            hitAny = true;
        }

        if (hitAny && cameraFollow != null)
            cameraFollow.Shake(0.12f);
    }

    private void TryThrow()
    {
        if (_throwCooldownTimer > 0f || _attacking || _throwing) return;

        if (_acorns <= 0)
        {
            ShowNotice("Жёлуди закончились! Ищи сундуки.");
            if (audioPlayer != null) audioPlayer.PlayDenied();
            _throwCooldownTimer = 0.35f;
            return;
        }

        Vector2 origin = (Vector2)transform.position + new Vector2(0f, 0.7f);
        Vector2 dir = ComputeAimDirection(origin);

        _facingRight = dir.x >= 0f;
        _throwDirection = dir;
        _throwing = true;
        _throwCooldownTimer = 0.55f;

        if (audioPlayer != null) audioPlayer.PlayThrow();
        if (_anim != null)
        {
            _anim.speed = 1.6f;
            _anim.Play(ForgeAnimation.Throw, true);
        }
    }

    private Vector2 ComputeAimDirection(Vector2 origin)
    {
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        var mouse = Mouse.current;

        if (_throwWithMouse && mouse != null && Camera.main != null)
        {
            Vector2 screen = mouse.position.ReadValue();
            Vector3 world = Camera.main.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            Vector2 toCursor = (Vector2)world - origin;
            if (toCursor.sqrMagnitude > 0.04f)
                return toCursor.normalized;
        }

        Vector2 dir = new Vector2(_facingRight ? 1f : -1f, 0f);

        if (gamepad != null)
        {
            Vector2 rightStick = gamepad.rightStick.ReadValue();
            if (rightStick.sqrMagnitude > 0.16f)
                return rightStick.normalized;

            if (gamepad.dpad.up.isPressed) dir.y = 0.85f;
            else if (gamepad.dpad.down.isPressed) dir.y = -0.4f;
        }

        if (keyboard != null)
        {
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed) dir.y = 0.85f;
            else if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed) dir.y = -0.4f;
        }

        return dir.normalized;
    }

    private void OnThrowMoment()
    {
        if (!_throwing || _dead || _acorns <= 0) return;

        _acorns--;
        AcornsChanged?.Invoke(_acorns);

        Vector2 spawn = (Vector2)transform.position + new Vector2(_facingRight ? 0.3f : -0.3f, 0.7f);
        AcornProjectile.Spawn(spawn, _throwDirection * acornSpeed, acornGravity, acornSprite,
            AcornProjectile.Target.Enemy, acornDamage, 0.75f);
    }

    private void OnAnimationCompleted(ForgeAnimation animation)
    {
        if (animation == ForgeAnimation.Attack)
        {
            _attacking = false;
            if (_anim != null) _anim.speed = 1f;
        }
        else if (animation == ForgeAnimation.Throw)
        {
            _throwing = false;
            if (_anim != null) _anim.speed = 1f;
        }
        else if (animation == ForgeAnimation.Hurt)
        {
            if (_anim != null) _anim.speed = 1f;
        }
    }

    private void UpdateLocomotionAnimation()
    {
        if (_anim == null || _attacking || _throwing || !_grounded) return;

        if (_anim.CurrentAnimation == ForgeAnimation.Hurt) return;

        _anim.speed = Mathf.Abs(_moveInput) > 0.01f ? 1.05f : 1f;
        _anim.Play(Mathf.Abs(_moveInput) > 0.01f ? ForgeAnimation.Run : ForgeAnimation.Idle);
    }

    // ─── Здоровье и урон ─────────────────────────────────────────────────────

    public void TakeDamage(int amount, Vector2 sourcePosition, float knockback = 4.2f, bool ignoreInvulnerability = false)
    {
        if (_dead || _ending) return;
        if (level != null && !level.IsPlaying) return;
        if (!ignoreInvulnerability && _invulnerableTimer > 0f) return;

        _health = Mathf.Max(0, _health - amount);
        HealthChanged?.Invoke(_health, maxHealth);

        _invulnerableTimer = hurtInvulnerability;
        _blinkTimer = 0f;

        _attacking = false;
        _throwing = false;

        if (_anim != null)
        {
            _anim.speed = 1f;
            _anim.Play(ForgeAnimation.Hurt, true);
        }

        if (audioPlayer != null) audioPlayer.PlayHurt();
        if (cameraFollow != null) cameraFollow.Shake(0.18f);

        if (_health <= 0)
        {
            Die();
            return;
        }

        if (knockback > 0.01f && _rb != null)
        {
            float dir = transform.position.x >= sourcePosition.x ? 1f : -1f;
            _rb.linearVelocity = new Vector2(dir * knockback, 3.8f);
            _grounded = false;
        }
    }

    public bool Heal(int amount)
    {
        if (_dead || amount <= 0 || _health >= maxHealth) return false;

        _health = Mathf.Min(maxHealth, _health + amount);
        HealthChanged?.Invoke(_health, maxHealth);
        return true;
    }

    public void AddAcorns(int amount)
    {
        if (_dead || amount <= 0) return;

        _acorns += amount;
        AcornsChanged?.Invoke(_acorns);
    }

    public void ShowNotice(string message)
    {
        Notice?.Invoke(message);
    }

    private void Die()
    {
        _dead = true;
        _attacking = false;
        _throwing = false;
        _moveInput = 0f;

        if (_anim != null)
        {
            _anim.speed = 1f;
            _anim.Play(ForgeAnimation.Die, true);
        }

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = 0f;
        }

        if (_collider != null) _collider.enabled = false;
        if (audioPlayer != null) audioPlayer.PlayDeath();
        if (level != null) level.OnPlayerDied();
    }

    private void HandleFall()
    {
        if (_rb == null) return;

        _rb.position = _lastSafePos + new Vector2(0f, 0.08f);
        _rb.linearVelocity = Vector2.zero;
        _grounded = false;

        ShowNotice("Осторожно, яма! Возвращаю на тропу.");
        if (audioPlayer != null) audioPlayer.PlayDenied();

        TakeDamage(1, _rb.position + Vector2.down, 0f, true);
    }

    // ─── Финал уровня ────────────────────────────────────────────────────────

    public void BeginEndRun()
    {
        if (_dead) return;

        _ending = true;
        _attacking = false;
        _throwing = false;
        _moveInput = 0f;
        _facingRight = true;
        _invulnerableTimer = 0f;

        if (_sr != null)
        {
            _sr.flipX = false;
            _sr.color = Color.white;
        }

        if (_anim != null)
        {
            _anim.speed = 1.2f;
            _anim.Play(ForgeAnimation.Run, true);
        }

        if (_collider != null) _collider.enabled = false;

        if (_rb != null)
        {
            _rb.linearVelocity = Vector2.zero;
            _rb.gravityScale = 0f;
            _rb.simulated = false;
        }
    }
}
