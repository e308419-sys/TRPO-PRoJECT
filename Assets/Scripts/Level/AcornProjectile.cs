using UnityEngine;

/// <summary>
/// Летящий жёлудь. Двигается вручную (без физики), проверяет попадание
/// в цель и в землю/декорации, вращается по направлению полёта.
/// </summary>
public class AcornProjectile : MonoBehaviour
{
    public enum Target
    {
        Enemy,
        Player
    }

    private const int GroundMask = 1 << 0;
    private const int EnemyMask = 1 << 7;
    private const int PlayerMask = 1 << 6;
    private const float FlightZ = -0.6f;

    private Vector2 _velocity;
    private float _gravity;
    private Target _target;
    private int _damage;
    private float _life;
    private float _radius = 0.16f;
    private int _hitMask;

    public static void Spawn(Vector2 position, Vector2 velocity, float gravity, Sprite sprite,
        Target target, int damage, float scale = 0.75f)
    {
        var go = new GameObject(target == Target.Enemy ? "Player Acorn" : "Enemy Acorn");
        go.layer = 8;
        go.transform.position = new Vector3(position.x, position.y, FlightZ);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 0;
        sr.color = target == Target.Enemy
            ? new Color(1f, 0.97f, 0.82f, 1f)
            : new Color(1f, 0.78f, 0.72f, 1f);
        go.transform.localScale = Vector3.one * scale;

        var projectile = go.AddComponent<AcornProjectile>();
        projectile._velocity = velocity;
        projectile._gravity = gravity;
        projectile._target = target;
        projectile._damage = damage;
        projectile._life = 2.4f;
        projectile._hitMask = target == Target.Enemy ? EnemyMask : PlayerMask;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        _life -= dt;
        if (_life <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        _velocity.y -= _gravity * dt;
        Vector2 pos = (Vector2)transform.position + _velocity * dt;

        Collider2D hit = Physics2D.OverlapCircle(pos, _radius, _hitMask);
        if (hit != null)
        {
            if (_target == Target.Enemy)
            {
                var enemy = hit.GetComponentInParent<EnemyBase>();
                if (enemy != null && !enemy.IsDead)
                {
                    enemy.TakeDamage(_damage, pos - _velocity.normalized * 0.3f, 2.4f);
                    Destroy(gameObject);
                    return;
                }
            }
            else
            {
                var pc = hit.GetComponentInParent<PlayerController>();
                if (pc != null && !pc.IsDead)
                {
                    pc.TakeDamage(_damage, pos - _velocity.normalized * 0.3f);
                    Destroy(gameObject);
                    return;
                }
            }
        }

        if (Physics2D.OverlapCircle(pos, _radius, GroundMask) != null)
        {
            Destroy(gameObject);
            return;
        }

        transform.position = new Vector3(pos.x, pos.y, FlightZ);
        float angle = Mathf.Atan2(_velocity.y, _velocity.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
    }
}
