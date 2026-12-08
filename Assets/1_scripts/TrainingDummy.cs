using UnityEngine;

/// <summary>
/// 허수아비 보스(임시). 맞아주기만 하고, testAttacks를 켜 두면 주기적으로 예고 후 범위 공격을 해서
/// 패링/대시를 테스트할 수 있다. 패링당하면 경직되고 이때 받는 피해가 늘어난다.
/// 나중에 진짜 보스는 IDamageable / IParryable만 구현하면 플레이어와 그대로 연동된다.
/// </summary>
public class TrainingDummy : MonoBehaviour, IDamageable, IParryable
{
    enum State { Idle, Telegraph, Recover, Staggered }

    [Header("Stats")]
    public float maxHealth = 300f;

    [Header("Test Attack")]
    public bool testAttacks = true;
    public float attackInterval = 3f;
    public float telegraphTime = 0.7f;
    public float attackRadius = 1.6f;
    public float attackDamage = 15f;
    public float attackKnockback = 4f;
    public float engageDistance = 3.5f;

    [Header("Parry")]
    public float staggerTime = 2f;
    public float staggerDamageMultiplier = 2f;

    [Header("FX (씬 빌더가 연결)")]
    public SpriteRenderer visual;
    public SpriteRenderer ringFx;

    public float Health { get; private set; }

    State state = State.Idle;
    float timer;
    float flashTimer;
    float shakeTimer;
    Vector3 visualOrigin;
    PlayerController player;
    GUIStyle labelStyle;

    void Awake()
    {
        Health = maxHealth;
        if (visual != null) visualOrigin = visual.transform.localPosition;
        timer = attackInterval;
    }

    void Start()
    {
        if (ringFx != null) ringFx.enabled = false;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        if (player == null) player = FindFirstObjectByType<PlayerController>();

        timer += state == State.Idle ? -dt : dt;

        switch (state)
        {
            case State.Idle:
                if (testAttacks && player != null && timer <= 0f && DistanceToPlayer() <= engageDistance)
                {
                    state = State.Telegraph;
                    timer = 0f;
                }
                else if (timer < 0f)
                {
                    timer = 0f; // 사거리 밖이면 대기
                }
                break;

            case State.Telegraph:
                if (timer >= telegraphTime) Strike();
                break;

            case State.Recover:
                if (timer >= 0.5f) GoIdle();
                break;

            case State.Staggered:
                if (timer >= staggerTime) GoIdle();
                break;
        }

        UpdateVisuals(dt);
    }

    float DistanceToPlayer()
    {
        return Vector2.Distance(player.transform.position, transform.position);
    }

    void GoIdle()
    {
        state = State.Idle;
        timer = attackInterval;
    }

    void Strike()
    {
        state = State.Recover;
        timer = 0f;
        flashTimer = 0f;

        if (ringFx != null)
        {
            ringFx.enabled = true;
            ringFx.color = Color.white;
        }

        if (player != null && DistanceToPlayer() <= attackRadius + 0.3f)
        {
            // 패링되면 플레이어 쪽에서 OnParried()를 호출해 Staggered로 바뀐다.
            player.TakeDamage(new DamageInfo
            {
                amount = attackDamage,
                source = transform.position,
                attacker = gameObject,
                knockback = attackKnockback,
                canParry = true,
                isMelee = true,
                groggyValue = 1
            });
        }
    }

    public DamageResult TakeDamage(DamageInfo info)
    {
        float dmg = info.amount * (state == State.Staggered ? staggerDamageMultiplier : 1f);
        Health -= dmg;
        flashTimer = 0.12f;
        shakeTimer = 0.15f;
        Debug.Log($"[Dummy] -{dmg} (HP {Mathf.Max(0f, Health)}/{maxHealth})" + (state == State.Staggered ? " RIPOSTE!" : ""));

        if (Health <= 0f)
        {
            Debug.Log("[Dummy] 쓰러짐 - 체력 초기화");
            Health = maxHealth;
        }
        return DamageResult.Hit;
    }

    public void OnParried(DamageInfo info)
    {
        state = State.Staggered;
        timer = 0f;
        shakeTimer = 0.25f;
        if (ringFx != null) ringFx.enabled = false;
        Debug.Log("[Dummy] 패링당함! 경직");
    }

    void UpdateVisuals(float dt)
    {
        if (visual == null) return;

        flashTimer -= dt;
        shakeTimer -= dt;

        Color c = Color.white;
        if (state == State.Telegraph) c = Color.Lerp(Color.white, new Color(1f, 0.3f, 0.3f), timer / telegraphTime);
        else if (state == State.Staggered) c = new Color(0.6f, 0.75f, 1f);
        if (flashTimer > 0f) c = new Color(1f, 0.4f, 0.4f);
        visual.color = c;

        visual.transform.localPosition = visualOrigin +
            (shakeTimer > 0f ? (Vector3)(Random.insideUnitCircle * 0.05f) : Vector3.zero);

        if (ringFx == null) return;
        float worldRadius = ringFx.sprite != null ? ringFx.sprite.bounds.extents.x : 1f;
        ringFx.transform.localScale = Vector3.one * (attackRadius / worldRadius);

        if (state == State.Telegraph)
        {
            ringFx.enabled = true;
            ringFx.color = new Color(1f, 0.2f, 0.2f, Mathf.Lerp(0.25f, 1f, timer / telegraphTime));
        }
        else if (state == State.Recover)
        {
            ringFx.color = new Color(1f, 1f, 1f, Mathf.Clamp01(1f - timer / 0.2f));
            if (timer >= 0.2f) ringFx.enabled = false;
        }
    }

    // 디버그용 체력 표시 (보스 UI는 나중에 제대로 추가)
    void OnGUI()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (labelStyle == null)
        {
            labelStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 18, fontStyle = FontStyle.Bold };
            labelStyle.normal.textColor = Color.white;
        }

        Vector3 sp = cam.WorldToScreenPoint(transform.position + Vector3.up * 1.2f);
        string text = $"{Mathf.CeilToInt(Mathf.Max(0f, Health))} / {maxHealth}" + (state == State.Staggered ? "\nSTAGGER" : "");
        GUI.Label(new Rect(sp.x - 80f, Screen.height - sp.y - 20f, 160f, 50f), text, labelStyle);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRadius);
    }
}
