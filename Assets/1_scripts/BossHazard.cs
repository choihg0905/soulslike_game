using UnityEngine;

/// <summary>
/// 바닥에 잠깐 남는 위험 지대 (가시). 솟아오른 뒤 남아 있는 동안 닿으면 피해를 준다.
/// 피격 후 무적 시간이 있어서 위에 서 있으면 무적이 끝날 때마다 한 번씩 맞는다 (맞으면서 지나갈 수 있음).
/// </summary>
public class BossHazard : MonoBehaviour
{
    public float radius = 0.4f;
    public float lifetime = 2f;
    public float riseTime = 0.08f;
    public float fadeTime = 0.3f;
    public DamageInfo damage;
    public PlayerController target;

    SpriteRenderer sr;
    Color baseColor;
    float age;

    // 그림 애니메이션 모드 (팀원 가시 그림): 경고 표시 → 솟아오름 → 유지 → 사라짐
    Sprite[] warningFrames;
    Sprite[] riseFrames;
    float warningTime;
    const float FrameTime = 0.05f;
    bool Animated => riseFrames != null && riseFrames.Length > 0;

    /// <summary>경고 → 솟아오르는 그림 애니메이션 가시. lifetime은 솟은 뒤 남아 있는 시간.</summary>
    public static BossHazard SpawnAnimated(Sprite[] warning, Sprite[] rise, float warningTime, Vector2 position,
                                           float lifetime, float radius, DamageInfo info, PlayerController target)
    {
        var h = Spawn(rise[0], Color.white, position, lifetime + warningTime, radius, info, target);
        h.warningFrames = warning;
        h.riseFrames = rise;
        h.warningTime = (warning != null && warning.Length > 0) ? warningTime : 0f;
        h.riseTime = rise.Length * FrameTime;
        h.UpdateVisual();
        return h;
    }

    public static BossHazard Spawn(Sprite sprite, Color color, Vector2 position, float lifetime, float radius,
                                   DamageInfo info, PlayerController target)
    {
        var go = new GameObject("BossSpike");
        go.transform.position = position;

        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;

        var h = go.AddComponent<BossHazard>();
        h.sr = sr;
        h.baseColor = color;
        h.lifetime = lifetime;
        h.radius = radius;
        h.damage = info;
        h.target = target;
        h.UpdateVisual();
        return h;
    }

    void Update()
    {
        age += Time.deltaTime;
        if (age >= lifetime) { Destroy(gameObject); return; }

        UpdateVisual();

        float start = Animated ? warningTime + FrameTime : riseTime * 0.5f; // 경고 중에는 피해 없음
        bool active = age >= start && age <= lifetime - fadeTime * 0.5f;
        if (!active || target == null) return;

        Vector2 pos = transform.position;
        float r = radius + Boss.GetPlayerRadius(target);
        if (((Vector2)target.transform.position - pos).sqrMagnitude <= r * r)
        {
            damage.source = pos;
            target.TakeDamage(damage);
        }
    }

    void UpdateVisual()
    {
        if (sr == null) return;
        if (Animated)
        {
            if (age < warningTime)
                sr.sprite = warningFrames[Mathf.FloorToInt(age / 0.08f) % warningFrames.Length];
            else
                sr.sprite = riseFrames[Mathf.Min(riseFrames.Length - 1, Mathf.FloorToInt((age - warningTime) / FrameTime))];
            transform.localScale = Vector3.one;
        }
        else
        {
            float rise = riseTime > 0f ? Mathf.Clamp01(age / riseTime) : 1f;
            transform.localScale = new Vector3(1f, Mathf.Max(0.05f, rise), 1f);
        }

        float fade = fadeTime > 0f ? Mathf.Clamp01((lifetime - age) / fadeTime) : 1f;
        var c = baseColor;
        c.a *= fade;
        sr.color = c;
        sr.sortingOrder = Mathf.RoundToInt(-(transform.position.y - 0.4f) * 100f);
    }
}
