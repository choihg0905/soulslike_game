using UnityEngine;

/// <summary>
/// 보스가 던지는 단검. 물리(Rigidbody/Collider) 없이 매 프레임 거리로 판정한다.
/// - 플레이어에게 맞거나 패링당하면 사라진다.
/// - 대시 무적으로 피하면 그대로 통과해서 날아간다.
/// - 벽(정적 콜라이더)에 닿거나 수명이 끝나면 사라진다.
/// </summary>
public class BossProjectile : MonoBehaviour
{
    public Vector2 direction = Vector2.right;
    public float speed = 8f;
    public float radius = 0.2f;
    public float lifetime = 5f;
    public DamageInfo damage;
    public PlayerController target;

    float age;

    // 패링 판정용: 날아가는 단검 목록
    public static readonly System.Collections.Generic.List<BossProjectile> Active = new System.Collections.Generic.List<BossProjectile>();
    public bool CanParry => damage.canParry;
    public float Radius => radius;
    void OnEnable() { Active.Add(this); }
    void OnDisable() { Active.Remove(this); }

    /// <summary>플레이어 패링 범위(노란 부채꼴) 안에 들어왔을 때 플레이어가 호출: 닿지 않았어도 패링 판정을 시도한다.</summary>
    public void TryHitFromParry()
    {
        if (target == null) return;
        damage.source = transform.position;
        damage.sourceRadius = radius;
        var result = target.TakeDamage(damage);
        if (result == DamageResult.Hit || result == DamageResult.Parried) Destroy(gameObject);
    }

    public static BossProjectile Spawn(Sprite sprite, Color color, Vector2 position, Vector2 direction,
                                       float speed, float radius, DamageInfo info, PlayerController target)
    {
        var go = new GameObject("BossDagger");
        go.transform.position = position;
        go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = 30000; // 날아가는 물체는 항상 위에 그린다

        var p = go.AddComponent<BossProjectile>();
        p.direction = direction.normalized;
        p.speed = speed;
        p.radius = radius;
        p.damage = info;
        p.target = target;
        return p;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= lifetime) { Destroy(gameObject); return; }

        Vector2 pos = (Vector2)transform.position + direction * speed * dt;
        transform.position = pos;

        if (Boss.IsWallAt(pos, radius)) { Destroy(gameObject); return; }

        if (target == null) return;
        float r = radius + Boss.GetPlayerRadius(target);
        if (((Vector2)target.transform.position - pos).sqrMagnitude > r * r) return;

        // 단검이 날아온 쪽을 공격 위치로 넘겨야 패링 방향 판정 / 넉백 방향이 맞는다
        damage.source = pos - direction;
        damage.sourceRadius = radius + 1f; // 위에서 1칸 뒤를 기준점으로 잡았으니 그만큼 크기로 보정
        var result = target.TakeDamage(damage);
        if (result == DamageResult.Hit || result == DamageResult.Parried)
            Destroy(gameObject);
    }
}
