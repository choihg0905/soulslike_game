using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// 탑뷰 소울라이크 플레이어: 이동 / 일반공격 / 대시(구르기) / 패링.
/// 조작: WASD(이동), 마우스 좌클릭(공격), Space·LShift(대시), 마우스 우클릭(패링), R(에스트 / 죽었을 때 부활)
/// 공격과 패링은 마우스 방향으로 나간다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D), typeof(PlayerStats))]
public class PlayerController : MonoBehaviour, IDamageable
{
    public enum State { Free, Attack, Dash, Parry, Hurt, Dead, Heal, Ultimate }

    [Header("Move")]
    public float moveSpeed = 4.5f;

    [Header("Attack")]
    public float attackStaminaCost = 15f;
    public float attackWindup = 0.12f;
    public float attackActive = 0.12f;
    public float attackRecovery = 0.25f;
    public float attackRange = 1.2f;
    [Range(10f, 360f)] public float attackArc = 130f;
    public float attackKnockback = 2f;
    [Tooltip("공격 중 이동 속도 배율 (공격할 때 앞으로 미끄러지는 전진은 없음)")]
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
    [Tooltip("패링으로 막을 수 있는 방향 범위(도). 마우스 방향 기준 정면 중심. 360이면 전방향")]
    [Range(30f, 360f)] public float parryAngle = 240f;
    [Tooltip("패링이 성립하는 거리(유닛). 공격이 시작된 위치가 이 거리 안일 때만 막음. 씬에서 Player를 선택하면 하늘색 원으로 보임")]
    public float parryRange = 2.6f;
    public float parryRecovery = 0.35f;
    public float parrySuccessRecovery = 0.12f;
    public float parryStaminaRefund = 25f;
    [Range(0f, 1f)] public float parryMoveMultiplier = 0.2f;

    [Header("Heal (에스트, 회복량/횟수는 PlayerStats)")]
    [Tooltip("마시는 전체 시간")]
    public float healDuration = 1.2f;
    [Tooltip("마시기 시작 후 실제로 회복되는 시점. 이 전에 맞으면 회복 없이 1회만 소모")]
    public float healApplyTime = 0.8f;
    [Tooltip("마시는 동안 이동 속도 배율 (0 = 정지)")]
    [Range(0f, 1f)] public float healMoveMultiplier = 0.15f;
    [Tooltip("마시는 동안 초록 입자가 나오는 간격(초). 클수록 적게 나옴")]
    public float healFxInterval = 0.15f;
    [Tooltip("회복 순간 사방으로 퍼지는 입자 개수 (0이면 없음)")]
    public int healBurstCount = 5;

    [Header("Ultimate (Q 궁극기, 게이지는 PlayerStats)")]
    [Tooltip("준비 동작 시간")]
    public float ultWindup = 0.7f;
    [Tooltip("준비 동작 끝에서 반짝이는 시간 (이 시간이 지나면 바로 베기)")]
    public float ultFlashTime = 0.15f;
    [Tooltip("반짝일 때 번쩍이는 별의 크기")]
    public float ultFlashSize = 2.5f;
    public float ultActive = 0.18f;
    public float ultRecovery = 0.5f;
    [Tooltip("공격 범위 (평타 Attack Range보다 조금 길게)")]
    public float ultRange = 2f;
    [Range(10f, 360f)] public float ultArc = 200f;
    [Tooltip("피해량 = 공격력 x 이 배율")]
    public float ultDamageMultiplier = 8f;
    public float ultKnockback = 5f;
    public float ultHitStop = 0.12f;
    [Header("Ultimate 색")]
    [Tooltip("준비하는 동안 몸이 깜빡이는 색")]
    public Color ultChargeColor = new Color(1f, 0.75f, 0.35f);
    [Tooltip("반짝일 때 몸 색 + 별 색")]
    public Color ultFlashColor = new Color(1f, 1f, 0.8f);
    [Tooltip("베기 범위 표시 색")]
    public Color ultSlashColor = new Color(1f, 0.7f, 0.25f);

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

    // 애니메이션용 정보 (PlayerVisual)
    public float StateTime => stateTimer;
    public Vector2 AimDir => aimDir;
    public Vector2 ActionDir => actionDir;
    public bool IsMoving => moveInput.sqrMagnitude > 0.01f;
    public bool ParrySucceeded => parried;

    // 시작 화면 연출용: 잠그면 키보드/마우스 입력을 무시하고 scriptedMove/scriptedAim대로만 움직인다
    [System.NonSerialized] public bool inputLocked;
    [System.NonSerialized] public Vector2 scriptedMove;
    [System.NonSerialized] public Vector2 scriptedAim;

    float ultBuf;
    bool ultFlashed;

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

    float attackBuf, dashBuf, parryBuf, healBuf;
    bool healApplied;
    float healFlash;
    float healFxTimer;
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
            case State.Heal: UpdateHeal(); break;
            case State.Ultimate: UpdateUltimate(); break;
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
        healBuf -= dt;
        ultBuf -= dt;

        if (inputLocked)
        {
            attackBuf = dashBuf = parryBuf = healBuf = ultBuf = 0f;
            moveInput = Vector2.ClampMagnitude(scriptedMove, 1f);
            if (scriptedAim.sqrMagnitude > 0.01f) aimDir = scriptedAim.normalized;
            return;
        }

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
            if (kb.rKey.wasPressedThisFrame && state != State.Dead) healBuf = inputBuffer;
            if (kb.qKey.wasPressedThisFrame && state != State.Dead) ultBuf = inputBuffer;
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

    bool TryStartAction(bool allowAttack, bool allowHeal)
    {
        // 궁극기: 게이지가 가득 차 있을 때만 (스테미나 소모 없음)
        if (allowAttack && ultBuf > 0f && stats.UltReady) { StartUltimate(); return true; }

        if (stats.CanSpendStamina)
        {
            if (parryBuf > 0f) { StartParry(); return true; }
            if (dashBuf > 0f) { StartDash(); return true; }
            if (allowAttack && attackBuf > 0f) { StartAttack(); return true; }
        }
        // 에스트는 스테미나가 없어도 마실 수 있음
        if (allowHeal && healBuf > 0f && stats.Flasks > 0) { StartHeal(); return true; }
        return false;
    }

    // Free
    void UpdateFree()
    {
        velocity = moveInput * moveSpeed;
        TryStartAction(true, true);
    }

    // Heal (에스트): 마시는 동안 거의 정지에 가깝게 느려지고, 공격/대시/패링으로 캔슬 불가.
    // 회복은 healApplyTime에 들어가며, 그 전에 맞으면 회복 없이 1회만 소모된다.
    void StartHeal()
    {
        healBuf = 0f;
        stats.UseFlask();
        healApplied = false;
        healFxTimer = 0f;
        SetState(State.Heal, healDuration);
    }

    void UpdateHeal()
    {
        velocity = moveInput * moveSpeed * healMoveMultiplier;

        // 마시는 동안 초록 입자가 몸 주변에서 피어오름
        healFxTimer -= Time.deltaTime;
        if (healFxTimer <= 0f)
        {
            healFxTimer = Mathf.Max(0.01f, healFxInterval);
            Vector2 p = rb.position + Random.insideUnitCircle * 0.45f + new Vector2(0f, -0.15f);
            HealParticle.Spawn(p, new Vector2(0f, Random.Range(0.8f, 1.5f)), Random.Range(0.45f, 0.7f));
        }

        if (!healApplied && stateTimer >= healApplyTime)
        {
            healApplied = true;
            stats.Heal(stats.healAmount);
            healFlash = 0.3f;

            // 회복 순간: 사방으로 퍼지는 초록 입자
            for (int i = 0; i < healBurstCount; i++)
            {
                float a = (float)i / healBurstCount * Mathf.PI * 2f;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                HealParticle.Spawn(rb.position + dir * 0.2f, dir * 2.2f + new Vector2(0f, 0.6f), 0.5f);
            }
        }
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

        velocity = moveInput * moveSpeed * attackMoveMultiplier;
        if (inActive) DoHitCheck(attackRange, attackArc, stats.attackPower, attackKnockback, 0.06f, true);

        // 후딜 후반부에는 대시/패링으로 캔슬 가능 (공격, 에스트는 불가)
        if (t >= attackWindup + attackActive + attackRecovery * 0.5f)
            TryStartAction(false, false);
    }

    void DoHitCheck(float range, float arc, float amount, float knockback, float hitStop, bool gainUlt)
    {
        Vector2 origin = rb.position;
        var cols = Physics2D.OverlapCircleAll(origin, range);
        foreach (var c in cols)
        {
            if (c.transform.IsChildOf(transform)) continue;

            var target = c.GetComponentInParent<IDamageable>();
            if (target == null || hitThisSwing.Contains(target)) continue;

            Vector2 to = c.ClosestPoint(origin) - origin;
            if (to.sqrMagnitude > 0.0001f && Vector2.Angle(actionDir, to) > arc * 0.5f) continue;

            hitThisSwing.Add(target);
            var result = target.TakeDamage(new DamageInfo
            {
                amount = amount,
                source = origin,
                attacker = gameObject,
                knockback = knockback
            });
            // 때리면 궁극기 게이지 상승 (궁극기 자체로 때린 건 제외)
            if (gainUlt && result == DamageResult.Hit) stats.AddUlt(stats.ultGainHit);
            HitStop(hitStop);
        }
    }

    // Ultimate (Q): 준비 -> 강한 베기 -> 후딜. 시작부터 끝까지 슈퍼아머 (맞아도 안 끊김)
    void StartUltimate()
    {
        ultBuf = 0f;
        stats.ConsumeUlt();
        actionDir = aimDir;
        hitThisSwing.Clear();
        ultFlashed = false;
        SetState(State.Ultimate, ultWindup + ultActive + ultRecovery);
    }

    void UpdateUltimate()
    {
        velocity = Vector2.zero;
        float t = stateTimer;
        // 준비 끝에서 반짝! 그 다음 바로 베기 (보스 패턴과 같은 느낌)
        if (!ultFlashed && t >= ultWindup - ultFlashTime)
        {
            ultFlashed = true;
            ParrySpark.Spawn(transform.position + Vector3.up * 0.5f, ultFlashColor, ultFlashSize * 0.4f, ultFlashSize, 0.25f);
        }
        if (t >= ultWindup && t < ultWindup + ultActive)
            DoHitCheck(ultRange, ultArc, stats.attackPower * ultDamageMultiplier, ultKnockback, ultHitStop, false);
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

        // 노란 부채꼴 안에 들어온 패링 가능 단검은 몸에 닿기 전에도 패링된다
        if (IsParryWindow)
        {
            var list = BossProjectile.Active.ToArray();
            foreach (var p in list)
            {
                if (p == null || !p.CanParry || !IsParryWindow) continue;
                if (PointInParryFan(p.transform.position, p.Radius)) p.TryHitFromParry();
            }
        }
    }

    // 패링 자세 중에 공격을 받았는데 패링이 안 되는 경우, 이유를 Console에 알려준다 (디버그용)
    void LogParryMiss(DamageInfo info)
    {
        if (state != State.Parry || parried) return;
        Vector2 to = info.source - (Vector2)transform.position;
        float dist = to.magnitude;
        if (!info.canParry) { Debug.Log("[패링 실패] 빨간 공격(패링 불가)"); return; }
        if (stateTimer > parryActive) { Debug.Log($"[패링 실패] 유효 시간 지남 ({stateTimer:0.00}s > Parry Active {parryActive:0.00}s)"); return; }
        if (!ZoneTouches(info))
        {
            float ang = Vector2.Angle(actionDir, to);
            Debug.Log($"[패링 실패] 범위 밖 - 거리 {dist:0.00} (몸 {info.sourceRadius:0.00} 빼면 {dist - info.sourceRadius:0.00}) / Parry Range {parryRange:0.00}, 각도 {ang:0}° / 허용 {parryAngle * 0.5f:0}°");
        }
    }

    /// <summary>패링 자세(노란 존이 떠 있는 동안)이고, 이 노란 공격이 노란 존에 닿는지. 보스가 판정 전에 물어본다.</summary>
    public bool WouldParry(DamageInfo info)
    {
        return info.canParry && IsParryWindow && ZoneTouches(info);
    }

    /// <summary>공격이 노란 패링 존에 조금이라도 닿는지 (원형 공격: 몸 크기, 부채꼴 공격: 공격 범위 전체).</summary>
    bool ZoneTouches(DamageInfo info)
    {
        if (PointInParryFan(info.source, info.sourceRadius)) return true;
        if (info.fanRange <= 0f) return false;

        float half = info.fanArc * 0.5f;
        Vector2 fromAtk = (Vector2)transform.position - info.source;
        if (fromAtk.magnitude <= info.fanRange && Vector2.Angle(info.fanDir, fromAtk) <= half) return true; // 플레이어가 공격 안

        // 공격 부채꼴 위의 점들을 훑어서 노란 존 안에 들어오는 게 있는지
        float step = Mathf.Max(4f, info.fanArc / 12f);
        Vector2 d = info.fanDir.normalized;
        for (float r = 0.3f; r <= info.fanRange + 0.3f; r += 0.3f)
        {
            float rr = Mathf.Min(r, info.fanRange);
            for (float a = -half; a <= half + 0.01f; a += step)
            {
                float rad = a * Mathf.Deg2Rad;
                float c = Mathf.Cos(rad), s = Mathf.Sin(rad);
                Vector2 dir = new Vector2(d.x * c - d.y * s, d.x * s + d.y * c);
                if (PointInParryFan(info.source + dir * rr, 0f)) return true;
            }
        }
        return false;
    }

    /// <summary>화면에 그려지는 노란 부채꼴(반지름 Parry Range, 각도 Parry Angle)에 공격 몸이 조금이라도 닿는지.</summary>
    bool PointInParryFan(Vector2 source, float sourceRadius)
    {
        Vector2 to = source - (Vector2)transform.position;
        float dist = to.magnitude;
        if (dist <= sourceRadius || dist < 0.0001f) return true;
        if (dist - sourceRadius > parryRange) return false;
        float half = parryAngle * 0.5f;
        if (half >= 180f) return true;
        float bodyAng = Mathf.Asin(Mathf.Clamp01(sourceRadius / dist)) * Mathf.Rad2Deg;
        return Vector2.Angle(actionDir, to) - bodyAng <= half + 0.01f;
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
            healBuf = 0f;
            ultBuf = 0f;
            EnterFree();
        }
    }

    // ───────────────────────── Damage ─────────────────────────

    public DamageResult TakeDamage(DamageInfo info)
    {
        if (state == State.Dead) return DamageResult.Ignored;
        if (invincibleTimer > 0f) return DamageResult.Dodged; // 대시 무적 / 피격 후 무적

        LogParryMiss(info);

        // 패링 판정: 패링 가능한(노란) 공격이 패링 유효 시간 안에 전방에서 들어온 경우
        if (info.canParry && IsParryWindow)
        {
            Vector2 toSource = info.source - (Vector2)transform.position;
            if (ZoneTouches(info))
            {
                OnParrySuccess(info, toSource);
                return DamageResult.Parried;
            }
        }

        // 슈퍼아머: 궁극기 중에는 피해는 받지만 경직 / 끊김 없음
        if (state == State.Ultimate)
        {
            stats.TakeDamage(info.amount);
            if (stats.IsDead) { Die(); return DamageResult.Hit; }
            invincibleTimer = Mathf.Max(invincibleTimer, 0.25f);
            return DamageResult.Hit;
        }

        stats.TakeDamage(info.amount);
        if (stats.IsDead)
        {
            Die();
            return DamageResult.Hit;
        }

        EnterHurt(info);
        return DamageResult.Hit;
    }

    void OnParrySuccess(DamageInfo info, Vector2 toSource)
    {
        parried = true;
        stateDuration = stateTimer + parrySuccessRecovery;
        invincibleTimer = Mathf.Max(invincibleTimer, 0.3f);
        stats.RestoreStamina(parryStaminaRefund);
        stats.AddUlt(stats.ultGainParry);

        // 성공 표시: 작은 섬광 (패링 방향으로 살짝 앞)
        Vector2 sparkDir = toSource.sqrMagnitude > 0.0001f ? toSource.normalized : actionDir;
        ParrySpark.Spawn((Vector2)transform.position + sparkDir * Mathf.Min(0.8f, toSource.magnitude));

        if (info.attacker != null)
        {
            var parryable = info.attacker.GetComponentInParent<IParryable>();
            if (parryable != null) parryable.OnParried(info);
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
            if (state == State.Free || state == State.Attack || state == State.Parry || state == State.Ultimate)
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
                case State.Ultimate: c = UltimateBodyColor(); break;
                case State.Heal: c = Color.Lerp(Color.white, new Color(0.6f, 1f, 0.6f), 0.5f + 0.5f * Mathf.Sin(Time.time * 10f)); break;
            }
            healFlash -= Time.deltaTime;
            if (healFlash > 0f) c = new Color(0.7f, 1f, 0.6f); // 회복 순간
            // 피격 후 무적 동안 깜빡임
            if (state != State.Dash && state != State.Dead && invincibleTimer > 0f && state != State.Parry && state != State.Ultimate)
                c.a = Mathf.Sin(Time.time * 40f) > 0f ? 1f : 0.4f;
            bodyRenderer.color = c;
        }

        UpdateSlashFx();
        UpdateParryFx();
    }

    Color UltimateBodyColor()
    {
        float t = stateTimer;
        if (t < ultWindup - ultFlashTime)
            return Color.Lerp(Color.white, ultChargeColor, 0.5f + 0.5f * Mathf.Sin(Time.time * 14f)); // 준비 중 깜빡임
        if (t < ultWindup) return ultFlashColor;                                                        // 반짝
        return Color.Lerp(Color.white, ultSlashColor, 0.5f);                                            // 베는 중
    }

    void UpdateSlashFx()
    {
        if (slashFx == null) return;

        bool ult = state == State.Ultimate;
        float fxStart = ult ? ultWindup : attackWindup;
        float fxEnd = ult ? ultWindup + ultActive + 0.12f : attackWindup + attackActive + 0.08f;
        bool show = (state == State.Attack || ult) && stateTimer >= fxStart && stateTimer < fxEnd;
        slashFx.enabled = show;
        if (!show) return;

        slashFx.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(actionDir.y, actionDir.x) * Mathf.Rad2Deg);
        // 실제 판정과 같은 부채꼴 (반지름 = 판정 거리, 각도 = 판정 각도)
        slashFx.sprite = FxShapes.Sector(ult ? ultArc : attackArc);
        slashFx.transform.localPosition = Vector3.zero;
        slashFx.transform.localScale = Vector3.one * (ult ? ultRange : attackRange);
        float k = Mathf.InverseLerp(fxStart, fxEnd, stateTimer);
        Color baseCol = ult ? ultSlashColor : Color.white;
        slashFx.color = new Color(baseCol.r, baseCol.g, baseCol.b, 1f - k);
    }

    void UpdateParryFx()
    {
        if (parryFx == null) return;

        // 부채꼴은 실제로 패링이 되는 시간(유효 시간)에만 보인다 = 보이는 동안만 패링 가능
        bool show = state == State.Parry && (parried || stateTimer <= parryActive);
        parryFx.enabled = show;
        if (!show) return;

        parryFx.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(actionDir.y, actionDir.x) * Mathf.Rad2Deg);
        // 실제 패링 판정과 같은 부채꼴 (반지름 = Parry Range, 각도 = Parry Angle)
        parryFx.sprite = FxShapes.Sector(parryAngle);
        parryFx.transform.localPosition = Vector3.zero;
        parryFx.transform.localScale = Vector3.one * parryRange;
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
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, parryRange);
        Gizmos.color = new Color(1f, 0.6f, 0.1f);
        Gizmos.DrawWireSphere(transform.position, ultRange);
    }
}
