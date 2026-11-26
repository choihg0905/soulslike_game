using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 탑뷰 소울라이크 플레이어: 이동 / 일반공격 / 대시(구르기) / 패링.
/// 조작: WASD(이동), 마우스 좌클릭(공격), Space·LShift(대시), 마우스 우클릭(패링), R(죽었을 때 부활)
/// 공격과 패링은 마우스 방향으로 나간다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats))]
public class PlayerController : MonoBehaviour, IDamageable
{
    public enum State { Free, Attack, Dash, Parry, Hurt, Dead }

    [Header("Move")]
    public float moveSpeed = 4.5f;

    [Header("Attack")]
    public float attackStaminaCost = 15f;
    public float attackWindup = 0.12f;
    public float attackActive = 0.12f;
    public float attackRecovery = 0.25f;
    public float attackRange = 1.2f;
    [Range(10f, 360f)] public float attackArc = 130f;
    public float attackLunge = 3f;
    public float attackKnockback = 2f;
    [Range(0f, 1f)] public float attackMoveMultiplier = 0.15f;

    [Header("Dash")]
    public float dashStaminaCost = 20f;
    public float dashDuration = 0.22f;
    public float dashSpeed = 11f;
    [Tooltip("대시 시작 후 무적 시간")]
    public float dashInvincibleTime = 0.16f;
    public float dashRecovery = 0.08f;

    [Header("Parry")]
    public float parryStaminaCost = 10f;
    [Tooltip("패링이 성립하는 시간(초). 이 안에 공격을 받으면 성공")]
    public float parryActive = 0.22f;
    public float parryRecovery = 0.35f;
    public float parrySuccessRecovery = 0.12f;
    public float parryStaminaRefund = 25f;
    [Range(0f, 1f)] public float parryMoveMultiplier = 0.2f;

    [Header("Hurt")]
    public float hurtStun = 0.25f;
    public float hurtInvincible = 0.6f;

    [Header("Input")]
    public float inputBuffer = 0.2f;

    [Header("FX (씬 빌더가 연결)")]
    public SpriteRenderer bodyRenderer;
    public SpriteRenderer slashFx;
    public SpriteRenderer parryFx;

    public State CurrentState => state;

    Rigidbody2D rb;
    PlayerStats stats;
    Camera cam;

    State state = State.Free;
    float stateTimer;
    float stateDuration = float.PositiveInfinity;
    bool parried;

    Vector2 moveInput;
    Vector2 aimDir = Vector2.right;
    Vector2 actionDir = Vector2.right;
    Vector2 velocity;
    float invincibleTimer;
    Vector2 spawnPosition;

    float attackBuf, dashBuf, parryBuf;
    readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();
    Coroutine hitStopRoutine;

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        stats = GetComponent<PlayerStats>();
        spawnPosition = transform.position;
    }

    void Start()
    {
        cam = Camera.main;
        if (slashFx != null) slashFx.enabled = false;
        if (parryFx != null) parryFx.enabled = false;
    }

    void OnDisable()
    {
        Time.timeScale = 1f;
    }

    // ───────────────────────── Update ─────────────────────────

    void Update()
    {
        float dt = Time.deltaTime;
        ReadInput(dt);

        invincibleTimer -= dt;
        stateTimer += dt;

        switch (state)
        {
            case State.Free: UpdateFree(); break;
            case State.Attack: UpdateAttack(); break;
            case State.Dash: UpdateDash(); break;
            case State.Parry: UpdateParry(); break;
            case State.Hurt: UpdateHurt(dt); break;
            case State.Dead: UpdateDead(); break;
        }

        if (state != State.Dead && state != State.Free && stateTimer >= stateDuration)
            EnterFree();

        UpdateVisuals();
    }

    void FixedUpdate()
    {
        rb.linearVelocity = velocity;
    }

    // ───────────────────────── Input ─────────────────────────

    void ReadInput(float dt)
    {
        attackBuf -= dt;
        dashBuf -= dt;
        parryBuf -= dt;

        var kb = Keyboard.current;
        var mouse = Mouse.current;

        moveInput = Vector2.zero;
        if (kb != null)
        {
            float x = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f)
                    - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
            float y = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f)
                    - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
            moveInput = Vector2.ClampMagnitude(new Vector2(x, y), 1f);

            if (kb.spaceKey.wasPressedThisFrame || kb.leftShiftKey.wasPressedThisFrame) dashBuf = inputBuffer;
        }

        if (mouse != null)
        {
            if (mouse.leftButton.wasPressedThisFrame) attackBuf = inputBuffer;
            if (mouse.rightButton.wasPressedThisFrame) parryBuf = inputBuffer;

            if (cam == null) cam = Camera.main;
            if (cam != null)
            {
                Vector3 world = cam.ScreenToWorldPoint(mouse.position.ReadValue());
                Vector2 d = (Vector2)world - (Vector2)transform.position;
                if (d.sqrMagnitude > 0.01f) aimDir = d.normalized;
            }
        }
    }

    // ───────────────────────── States ─────────────────────────

    void SetState(State s, float duration)
    {
        state = s;
        stateTimer = 0f;
        stateDuration = duration;
        parried = false;
    }

    void EnterFree()
    {
        SetState(State.Free, float.PositiveInfinity);
    }

    bool TryStartAction(bool allowAttack)
    {
        if (!stats.CanSpendStamina) return false;

        if (parryBuf > 0f) { StartParry(); return true; }
        if (dashBuf > 0f) { StartDash(); return true; }
        if (allowAttack && attackBuf > 0f) { StartAttack(); return true; }
        return false;
    }

    // Free
    void UpdateFree()
    {
        velocity = moveInput * moveSpeed;
        TryStartAction(true);
    }

    // Attack
    void StartAttack()
    {
        attackBuf = 0f;
        stats.SpendStamina(attackStaminaCost);
        actionDir = aimDir;
        hitThisSwing.Clear();
        SetState(State.Attack, attackWindup + attackActive + attackRecovery);
    }

    void UpdateAttack()
    {
        float t = stateTimer;
        bool inActive = t >= attackWindup && t < attackWindup + attackActive;

        if (inActive)
        {
            velocity = actionDir * attackLunge;
            DoHitCheck();
        }
        else
        {
            velocity = moveInput * moveSpeed * attackMoveMultiplier;
        }

        // 후딜 후반부에는 대시/패링으로 캔슬 가능
        if (t >= attackWindup + attackActive + attackRecovery * 0.5f)
            TryStartAction(false);
    }

    void DoHitCheck()
    {
        Vector2 origin = rb.position;
        var cols = Physics2D.OverlapCircleAll(origin, attackRange);
        foreach (var c in cols)
        {
            if (c.transform.IsChildOf(transform)) continue;

            var target = c.GetComponentInParent<IDamageable>();
            if (target == null || hitThisSwing.Contains(target)) continue;

            Vector2 to = c.ClosestPoint(origin) - origin;
            if (to.sqrMagnitude > 0.0001f && Vector2.Angle(actionDir, to) > attackArc * 0.5f) continue;

            hitThisSwing.Add(target);
            target.TakeDamage(new DamageInfo
            {
                amount = stats.attackPower,
                source = origin,
                attacker = gameObject,
                knockback = attackKnockback
            });
            HitStop(0.06f);
        }
    }

    // Dash
    void StartDash()
    {
        dashBuf = 0f;
        stats.SpendStamina(dashStaminaCost);
        actionDir = moveInput.sqrMagnitude > 0.01f ? moveInput.normalized : -aimDir; // 입력이 없으면 백스텝
        invincibleTimer = Mathf.Max(invincibleTimer, dashInvincibleTime);
        SetState(State.Dash, dashDuration + dashRecovery);
    }

    void UpdateDash()
    {
        if (stateTimer < dashDuration)
        {
            float k = stateTimer / dashDuration;
            velocity = actionDir * Mathf.Lerp(dashSpeed, dashSpeed * 0.35f, k);
        }
        else
        {
            velocity = Vector2.zero;
        }
    }

    // Parry
    void StartParry()
    {
        parryBuf = 0f;
        stats.SpendStamina(parryStaminaCost);
        actionDir = aimDir;
        SetState(State.Parry, parryRecovery);
    }

    void UpdateParry()
    {
        velocity = moveInput * moveSpeed * parryMoveMultiplier;
    }

    bool IsParryWindow => state == State.Parry && !parried && stateTimer <= parryActive;

    // Hurt
    void EnterHurt(DamageInfo info)
    {
        Vector2 dir = (Vector2)transform.position - info.source;
        dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : -aimDir;
        velocity = dir * info.knockback;
        invincibleTimer = hurtInvincible;
        SetState(State.Hurt, hurtStun);
    }

    void UpdateHurt(float dt)
    {
        velocity = Vector2.Lerp(velocity, Vector2.zero, 10f * dt);
    }

    // Dead
    void Die()
    {
        SetState(State.Dead, float.PositiveInfinity);
        velocity = Vector2.zero;
    }

    void UpdateDead()
    {
        velocity = Vector2.zero;
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame)
        {
            stats.Revive();
            transform.position = spawnPosition;
            rb.position = spawnPosition;
            invincibleTimer = 1f;
            EnterFree();
        }
    }

    // ───────────────────────── Damage ─────────────────────────

    public bool TakeDamage(DamageInfo info)
    {
        if (state == State.Dead) return false;
        if (invincibleTimer > 0f) return false; // 대시 무적 / 피격 후 무적

        // 패링 판정: 패링 유효 시간 안에, 공격이 전방에서 들어온 경우
        if (IsParryWindow)
        {
            Vector2 toSource = info.source - (Vector2)transform.position;
            bool inFront = toSource.sqrMagnitude < 0.0001f || Vector2.Dot(actionDir, toSource.normalized) > -0.2f;
            if (inFront)
            {
                OnParrySuccess(info);
                return false;
            }
        }

        stats.TakeDamage(info.amount);
        if (stats.IsDead)
        {
            Die();
            return true;
        }

        EnterHurt(info);
        return true;
    }

    void OnParrySuccess(DamageInfo info)
    {
        parried = true;
        stateDuration = stateTimer + parrySuccessRecovery;
        invincibleTimer = Mathf.Max(invincibleTimer, 0.3f);
        stats.RestoreStamina(parryStaminaRefund);

        if (info.attacker != null)
        {
            var parryable = info.attacker.GetComponentInParent<IParryable>();
            if (parryable != null) parryable.OnParried();
        }
        HitStop(0.12f);
    }

    // ───────────────────────── Hit stop ─────────────────────────

    void HitStop(float duration)
    {
        if (hitStopRoutine != null) StopCoroutine(hitStopRoutine);
        hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
    }

    IEnumerator HitStopRoutine(float duration)
    {
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(duration);
        Time.timeScale = 1f;
        hitStopRoutine = null;
    }

    // ───────────────────────── Visuals ─────────────────────────

    void UpdateVisuals()
    {
        if (bodyRenderer != null)
        {
            if (state == State.Free || state == State.Attack || state == State.Parry)
            {
                Vector2 face = state == State.Free ? aimDir : actionDir;
                if (Mathf.Abs(face.x) > 0.1f) bodyRenderer.flipX = face.x < 0f;
            }

            Color c = Color.white;
            switch (state)
            {
                case State.Dash: c = new Color(0.6f, 0.9f, 1f, 0.6f); break;
                case State.Parry: c = parried ? Color.white : new Color(1f, 0.95f, 0.6f); break;
                case State.Hurt: c = new Color(1f, 0.35f, 0.35f); break;
                case State.Dead: c = new Color(0.35f, 0.35f, 0.35f); break;
            }
            // 피격 후 무적 동안 깜빡임
            if (state != State.Dash && state != State.Dead && invincibleTimer > 0f && state != State.Parry)
                c.a = Mathf.Sin(Time.time * 40f) > 0f ? 1f : 0.4f;
            bodyRenderer.color = c;
        }

        UpdateSlashFx();
        UpdateParryFx();
    }

    void UpdateSlashFx()
    {
        if (slashFx == null) return;

        float fxStart = attackWindup;
        float fxEnd = attackWindup + attackActive + 0.08f;
        bool show = state == State.Attack && stateTimer >= fxStart && stateTimer < fxEnd;
        slashFx.enabled = show;
        if (!show) return;

        slashFx.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(actionDir.y, actionDir.x) * Mathf.Rad2Deg);
        float k = Mathf.InverseLerp(fxStart, fxEnd, stateTimer);
        slashFx.color = new Color(1f, 1f, 1f, 1f - k);
    }

    void UpdateParryFx()
    {
        if (parryFx == null) return;

        bool show = state == State.Parry;
        parryFx.enabled = show;
        if (!show) return;

        parryFx.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(actionDir.y, actionDir.x) * Mathf.Rad2Deg);
        if (parried)
        {
            parryFx.color = Color.white;
        }
        else if (stateTimer <= parryActive)
        {
            parryFx.color = new Color(1f, 0.85f, 0.2f, 1f); // 패링 유효 시간
        }
        else
        {
            parryFx.color = new Color(0.6f, 0.6f, 0.6f, 0.4f); // 헛스윙 후딜
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, attackRange);
    }
}
