using System.Collections;
using LucasoftArts.InfiniteCharacterForge;
using UnityEngine;

/// <summary>
/// Общая логика врагов: здоровье, получение урона, контактный урон герою,
/// вспышка при попадании, анимация смерти и исчезновение тела.
/// </summary>
public abstract class EnemyBase : MonoBehaviour
{
    [Header("Бой")]
    public int maxHealth = 2;
    public int contactDamage = 1;
    public CharacterVisual visual;
    public LevelAudio audioPlayer;

    protected SpriteRenderer sr;
    protected PlayerController player;
    protected int health;
    protected bool dead;

    public bool IsDead
    {
        get { return dead; }
    }

    protected virtual void Awake()
    {
        if (visual == null) visual = GetComponent<CharacterVisual>();
        if (visual != null) visual.EnsureBuilt();
        sr = GetComponent<SpriteRenderer>();
        health = maxHealth;

        if (visual != null && visual.Animator != null)
            visual.Animator.AnimationCompleted += OnAnimationCompleted;
    }

    protected virtual void Start()
    {
        player = FindFirstObjectByType<PlayerController>();
    }

    protected virtual void OnDestroy()
    {
        if (visual != null && visual.Animator != null)
            visual.Animator.AnimationCompleted -= OnAnimationCompleted;
    }

    protected virtual void Update()
    {
        if (dead || player == null || player.IsDead) return;
        if (player.level != null && !player.level.IsPlaying) return;

        Vector2 mine = (Vector2)transform.position + new Vector2(0f, 0.5f);
        Vector2 target = (Vector2)player.transform.position + new Vector2(0f, 0.5f);

        if (Mathf.Abs(mine.x - target.x) < 0.62f && Mathf.Abs(mine.y - target.y) < 0.78f)
            player.TakeDamage(contactDamage, transform.position);
    }

    public virtual void TakeDamage(int amount, Vector2 hitOrigin, float knockback = 3.2f)
    {
        if (dead) return;

        health -= amount;
        if (audioPlayer != null) audioPlayer.PlayHit();

        if (health <= 0)
        {
            Die(hitOrigin, knockback);
            return;
        }

        if (visual != null && visual.Animator != null)
        {
            visual.Animator.speed = 1f;
            visual.Animator.Play(ForgeAnimation.Hurt, true);
        }

        ApplyKnockback(hitOrigin, knockback);

        if (isActiveAndEnabled)
            StartCoroutine(FlashRoutine());
    }

    protected virtual void ApplyKnockback(Vector2 hitOrigin, float knockback)
    {
        var rb = GetComponent<Rigidbody2D>();
        if (rb != null && rb.bodyType == RigidbodyType2D.Dynamic)
        {
            float dir = transform.position.x >= hitOrigin.x ? 1f : -1f;
            rb.linearVelocity = new Vector2(dir * knockback, 2.4f);
        }
    }

    protected virtual void Die(Vector2 hitOrigin, float knockback)
    {
        dead = true;

        if (audioPlayer != null) audioPlayer.PlayDeath();

        if (visual != null && visual.Animator != null)
        {
            visual.Animator.speed = 1f;
            visual.Animator.Play(ForgeAnimation.Die, true);
        }

        ApplyKnockback(hitOrigin, knockback * 0.6f);

        foreach (var col in GetComponentsInChildren<Collider2D>(true))
            col.enabled = false;

        if (isActiveAndEnabled)
            StartCoroutine(DeathRoutine());
    }

    protected virtual void OnAnimationCompleted(ForgeAnimation animation)
    {
    }

    private IEnumerator FlashRoutine()
    {
        if (sr == null) yield break;

        sr.color = new Color(1f, 0.45f, 0.42f, 1f);
        yield return new WaitForSeconds(0.1f);
        if (!dead && sr != null) sr.color = Color.white;
    }

    private IEnumerator DeathRoutine()
    {
        yield return new WaitForSeconds(1.1f);

        float time = 0f;
        const float fade = 0.4f;
        Color start = sr != null ? sr.color : Color.white;

        while (time < fade)
        {
            time += Time.deltaTime;
            if (sr != null)
            {
                var c = start;
                c.a = Mathf.Lerp(start.a, 0f, Mathf.Clamp01(time / fade));
                sr.color = c;
            }
            yield return null;
        }

        Destroy(gameObject);
    }
}
