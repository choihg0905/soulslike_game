using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 보스. 플레이어를 따라다니다가 거리에 따라 패턴을 골라 사용한다.
///
/// 근거리 패턴: 평타(o), 3연격(o), 회전베기
/// 원거리 패턴: 단검 투척(o), 가시 장판, 돌진(o)
/// 거리 상관없음: 원형 단검(o), 빨간 원형 단검
/// (o) = 패링 가능 (노란색), 나머지는 회피만 가능 (빨간색)
///
/// 그로기: groggyWindow초 안에 근접 공격을 groggyThreshold번 패링하면 groggyDuration초 기절.
/// 피격: 움찔하지 않고(슈퍼아머) 빨갛게 번쩍이며 체력만 깎인다.
///
/// 수치는 전부 인스펙터에서 조정할 수 있다. 패턴 weight를 0으로 하면 그 패턴은 안 나온다.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Boss : MonoBehaviour, IDamageable, IParryable
{
    public enum State { Sleep, Chase, Attack, Groggy, Dead }
    /// <summary>애니메이션용 자세 (BossVisual이 읽음)</summary>
    public enum Pose { Idle, Windup, Cast, Spin }
    public enum Pattern { Slash, Combo, Spin, Dagger, DaggerRing, Spikes, Charge, DaggerRingRed }

    public static readonly Color ParryColor = new Color(1f, 0.85f, 0.2f);   // 노랑: 패링 가능
    public static readonly Color DangerColor = new Color(1f, 0.22f, 0.18f); // 빨강: 회피만 가능

    // ───────────────────────── 패턴별 설정 ─────────────────────────

    [System.Serializable]
    public class SlashSettings
    {
        [Tooltip("패턴이 뽑힐 확률 가중치 (0이면 안 씀)")] public float weight = 1f;
        [Tooltip("때리기 준비 모션 시간")] public float windup = 0.5f;
        public float damage = 15f;
        public float range = 1.9f;
        [Range(10f, 360f)] public float arc = 120f;
        [Tooltip("휘두를 때 앞으로 미끄러지는 속도")] public float lunge = 3f;
        public float knockback = 3f;
        [Tooltip("공격 후 빈틈")] public float recovery = 0.6f;
        [Tooltip("패링당했을 때 쌓이는 그로기 수치")] public int groggyValue = 1;
    }

    [System.Serializable]
    public class ComboSettings
    {
        public float weight = 0.8f;
        [Tooltip("첫 타 준비 시간")] public float firstWindup = 0.6f;
        [Tooltip("2타, 3타 준비 시간 (너무 짧으면 연속 패링이 어려움)")] public float nextWindup = 0.42f;
        public int hits = 3;
        public float damage = 10f;
        public float range = 1.9f;
        [Range(10f, 360f)] public float arc = 120f;
        public float lunge = 2.5f;
        public float knockback = 2f;
        public float recovery = 0.9f;
        public int groggyValue = 1;
    }

    [System.Serializable]
    public class SpinSettings
    {
        public float weight = 0.8f;
        public float windup = 0.6f;
        [Tooltip("제자리 회전 시간")] public float duration = 2f;
        public float radius = 2f;
        public float damage = 12f;
        [Tooltip("회전 중 다시 맞을 수 있는 간격")] public float hitInterval = 0.5f;
        public float knockback = 5f;
        [Tooltip("초당 회전 각도 (보기용)")] public float spinSpeed = 1080f;
        [Tooltip("회전 끝나고 어지러운 빈틈")] public float recovery = 1.2f;
    }

    [System.Serializable]
    public class DaggerSettings
    {
        public float weight = 1f;
        public float windup = 0.35f;
        public float speed = 9f;
        public float damage = 10f;
        public float knockback = 2f;
        public float recovery = 0.5f;
    }

    [System.Serializable]
    public class DaggerRingSettings
    {
        public float weight = 0.6f;
        [Tooltip("체크 = 노란 단검(패링 가능), 해제 = 빨간 단검(회피만 가능)")]
        public bool canParry = true;
        public float windup = 0.55f;
        [Tooltip("한 번에 퍼지는 단검 개수")] public int count = 16;
        [Tooltip("몇 번 연속으로 퍼뜨릴지")] public int waves = 2;
        public float waveInterval = 0.45f;
        public float speed = 5f;
        public float damage = 8f;
        public float knockback = 2f;
        public float recovery = 0.8f;
    }

    [System.Serializable]
    public class SpikeSettings
    {
        public float weight = 1f;
        [Tooltip("발 구르기 준비 시간")] public float windup = 0.6f;
        [Tooltip("가시 개수 (길이)")] public int count = 12;
        [Tooltip("가시 사이 간격")] public float spacing = 0.85f;
        [Tooltip("보스 몸에서 첫 가시까지 거리")] public float startOffset = 1f;
        [Tooltip("가시가 하나씩 생겨나는 간격 (작을수록 빠르게 뻗어나감)")] public float spawnInterval = 0.06f;
        [Tooltip("가시가 남아 있는 시간")] public float lifetime = 1.8f;
        public float radius = 0.4f;
        public float damage = 12f;
        public float knockback = 1.5f;
        public float recovery = 0.8f;
    }

    [System.Serializable]
    public class ChargeSettings
    {
        public float weight = 1f;
        public float windup = 0.7f;
        public float speed = 13f;
        public float maxDistance = 10f;
        [Tooltip("돌진 중 플레이어를 맞히는 반경")] public float hitRadius = 0.9f;
        public float damage = 20f;
        public float knockback = 6f;
        public float recovery = 1f;
        [Tooltip("패링당했을 때 쌓이는 그로기 수치. 그로기 기준치(기본 3)로 올리면 돌진 패링 한 번에 바로 기절")]
        public int groggyValue = 1;
    }

    // ───────────────────────── 인스펙터 ─────────────────────────

    [Header("Info")]
    public string bossName = "잊혀진 기사";
    public float maxHealth = 800f;

    [Header("Move")]
    public float moveSpeed = 2.5f;
    [Tooltip("이 거리까지만 다가간다 (겹침 방지)")]
    public float stopDistance = 1.4f;
    [Tooltip("플레이어가 이 거리 안에 들어오거나 보스를 때리면 전투 시작")]
    public float aggroRange = 7f;
    [Tooltip("이 거리 이하면 근거리 패턴, 넘으면 원거리 패턴")]
    public float nearRange = 2.8f;
    [Tooltip("패턴 사이에 따라다니기만 하는 시간 (최소, 최대)")]
    public Vector2 idleTimeRange = new Vector2(0.5f, 1.1f);

    [Header("Groggy (근접 패링만 누적)")]
    public int groggyThreshold = 3;
    [Tooltip("이 시간(초) 안에 쌓인 패링만 센다")]
    public float groggyWindow = 5f;
    public float groggyDuration = 3f;
    [Tooltip("그로기 중 받는 피해 배율 (1 = 그대로)")]
    public float groggyDamageMultiplier = 1f;

    [Header("Patterns - 근거리")]
    public SlashSettings slash = new SlashSettings();
    public ComboSettings combo = new ComboSettings();
    public SpinSettings spin = new SpinSettings();

    [Header("Patterns - 원거리")]
    public DaggerSettings dagger = new DaggerSettings();
    public SpikeSettings spikes = new SpikeSettings();
    public ChargeSettings charge = new ChargeSettings();

    [Header("Patterns - 거리 상관없음")]
    [Tooltip("노란 원형 단검 (패링 가능)")]
    public DaggerRingSettings daggerRing = new DaggerRingSettings();
    [Tooltip("빨간 원형 단검 (패링 불가, 대시로 피해야 함)")]
    public DaggerRingSettings daggerRingRed = new DaggerRingSettings { canParry = false, weight = 0.5f, count = 12, speed = 4.5f };

    [Header("Feel")]
    [Tooltip("공격 판정이 유지되는 시간")]
    public float meleeActiveTime = 0.12f;
    [Tooltip("스킬 전 눈 반짝임 시간")]
    public float eyeFlashTime = 0.4f; // (옛 값, 사용 안 함 → Eye Flash Duration)
    [Tooltip("눈 반짝임 시간. 준비 동작의 맨 끝에서 반짝이고 곧바로 공격이 나감")]
    public float eyeFlashDuration = 0.2f;
    [Tooltip("눈 반짝임 크기 배율 (클수록 눈에 띔)")]
    public float eyeFlashSize = 4f;
    [Tooltip("준비 모션 때 뒤로 젖히는 정도")]
    public float windupLean = 0.15f;
    public float daggerRadius = 0.2f;

    [Header("Visual (Add Boss 메뉴가 연결)")]
    public SpriteRenderer body;
    [Tooltip("공격 중 노랑/빨강 테두리")]
    public SpriteRenderer outline;
    public SpriteRenderer eyeFlash;
    public SpriteRenderer slashFx;
    public SpriteRenderer ringFx;
    [Tooltip("회전베기 범위 빨간 칠 진하기 (0~1)")]
    [Range(0f, 1f)] public float spinFillAlpha = 0.4f;
    public Sprite daggerSprite;
    public Sprite spikeSprite;
    [Tooltip("눈 반짝임 위치 (오른쪽을 볼 때 기준)")]
    public Vector2 eyeOffset = new Vector2(0.22f, 0.3f);
    public float bodyRadius = 0.6f;
    [Tooltip("몸 그림 위치 보정 (그림의 발이 콜라이더 아래쪽에 오도록)")]
    public Vector2 bodyOffset = Vector2.zero;
    [Tooltip("단검 색칠 강도 (1 = 노랑/빨강으로 완전히 칠함, 0 = 그림 원래 색)")]
    [Range(0f, 1f)] public float daggerTintStrength = 1f;

    [Header("Spike Art (Apply Team Art 메뉴가 연결, 비어 있으면 예전 방식)")]
    public Sprite[] spikeWarningFrames;
    public Sprite[] spikeRiseFrames;
    [Tooltip("가시가 솟기 전 바닥 경고 표시 시간 (이 동안은 피해 없음)")]
    public float spikeWarningTime = 0.25f;
    [Tooltip("y정렬 발 위치 보정")]
    public float sortYOffset = -0.6f;

    [Header("처치 연출")]
    [Tooltip("체력이 0이 된 뒤 흔들리면서 사라지는 시간(초)")]
    public float deathDuration = 1.5f;
    [Tooltip("사라지는 동안 흔들리는 세기 (클수록 크게 흔들림)")]
    public float deathShake = 0.12f;

    // ───────────────────────── 런타임 ─────────────────────────

    public State CurrentState => state;
    public float Health { get; private set; }
    public bool IsInCombat => state == State.Chase || state == State.Attack || state == State.Groggy;

    // 애니메이션용 정보 (BossVisual)
    public Pose CurrentPose => pose;
    public float PoseStartTime => poseStartTime;
    public Pattern CurrentPattern => currentPattern;
    public int ComboHit => comboHit;
    public float SpinAngle => spinAngle;
    public Vector2 LookDir => state == State.Attack ? aimDir : lookDir;
    public bool OutlineVisible => outlineOn && state == State.Attack;
    public Color OutlineColor => attackColor;

    struct ParryRecord { public float time; public int value; }

    Rigidbody2D rb;
    Collider2D bossCollider;
    PlayerController player;
    Collider2D playerCollider;
    bool ignoringPlayer;
    bool playerWasDead;

    State state = State.Sleep;
    Pattern? lastPattern;
    Pattern currentPattern;
    Vector2 velocity;
    Vector2 facing = Vector2.left;
    Vector2 aimDir = Vector2.left;
    Vector2 lookDir = Vector2.down;
    Pose pose = Pose.Idle;
    float poseStartTime;
    int comboHit;
    Vector2 spawnPosition;

    readonly List<ParryRecord> parryLog = new List<ParryRecord>();
    bool pendingGroggy;
    float groggyTimer;
    bool chargeInterrupted;

    // 연출 상태
    Vector2 lean;
    bool outlineOn;
    Color attackColor = ParryColor;
    float eyeFlashTimer;
    float slashTimer;
    const float SlashFadeTime = 0.2f;
    bool spinning;
    float spinAngle;
    float hurtFlash;
    float shake;
    float deathTimer;

    static readonly Pattern[] NearPatterns = { Pattern.Slash, Pattern.Combo, Pattern.Spin, Pattern.DaggerRing, Pattern.DaggerRingRed };
    static readonly Pattern[] FarPatterns = { Pattern.Dagger, Pattern.Spikes, Pattern.Charge, Pattern.DaggerRing, Pattern.DaggerRingRed };

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        bossCollider = GetComponent<Collider2D>();
        Health = maxHealth;
        spawnPosition = transform.position;
    }

    void Start()
    {
        ResetAttackVisuals();
        if (eyeFlash != null) eyeFlash.enabled = false;
    }

    // ───────────────────────── Update ─────────────────────────

    void Update()
    {
        if (player == null)
        {
            player = FindFirstObjectByType<PlayerController>();
            if (player == null) return;
            playerCollider = player.GetComponent<Collider2D>();
        }

        HandlePlayerDeath();
        UpdateDashPassThrough();

        switch (state)
        {
            case State.Sleep:
                if (!holdSleep && !playerWasDead && DistToPlayer <= aggroRange) Engage();
                break;

            case State.Groggy:
                groggyTimer -= Time.deltaTime;
                if (groggyTimer <= 0f)
                {
                    state = State.Chase;
                    StartCoroutine(Brain());
                }
                break;
        }

        // 그로기는 코루틴 밖(여기)에서 처리해야 진행 중인 패턴을 안전하게 끊을 수 있다
        if (pendingGroggy)
        {
            pendingGroggy = false;
            if (state == State.Attack || state == State.Chase) EnterGroggy();
        }
    }

    void FixedUpdate()
    {
        if (state == State.Sleep || state == State.Groggy || state == State.Dead) velocity = Vector2.zero;
        rb.linearVelocity = velocity;
    }

    void HandlePlayerDeath()
    {
        bool dead = player.CurrentState == PlayerController.State.Dead;
        if (state != State.Dead)
        {
            if (dead && !playerWasDead)
            {
                // 플레이어 사망: 공격 중지
                StopAllCoroutines();
                ResetAttackVisuals();
                ClearHazards();
                state = State.Sleep;
            }
            else if (!dead && playerWasDead)
            {
                // 플레이어 부활: 보스도 처음 상태로
                ResetBoss();
            }
        }
        playerWasDead = dead;
    }

    /// <summary>플레이어가 대시(무적) 중이면 보스 몸을 통과할 수 있게 한다.</summary>
    void UpdateDashPassThrough()
    {
        if (bossCollider == null || playerCollider == null) return;
        bool ignore = player.CurrentState == PlayerController.State.Dash;
        if (ignore == ignoringPlayer) return;
        Physics2D.IgnoreCollision(bossCollider, playerCollider, ignore);
        ignoringPlayer = ignore;
    }

    // ───────────────────────── 상태 전환 ─────────────────────────

    /// <summary>true면 플레이어가 가까이 와도, 맞아도 전투를 시작하지 않는다 (시작 화면 연출용).</summary>
    [System.NonSerialized] public bool holdSleep;

    /// <summary>전투 시작 (시작 화면이 호출).</summary>
    public void BeginFight()
    {
        holdSleep = false;
        Engage();
    }

    void Engage()
    {
        if (state != State.Sleep) return;
        state = State.Chase;
        StartCoroutine(Brain());
    }

    void EnterGroggy()
    {
        StopAllCoroutines();
        ResetAttackVisuals();
        parryLog.Clear();
        state = State.Groggy;
        groggyTimer = groggyDuration;
        velocity = Vector2.zero;
        shake = 0.3f;
        Debug.Log("[Boss] 그로기!");
    }

    void Die()
    {
        StopAllCoroutines();
        ResetAttackVisuals();
        ClearHazards();
        state = State.Dead;
        velocity = Vector2.zero;
        if (bossCollider != null) bossCollider.enabled = false;
        Debug.Log("[Boss] 처치!");
    }

    void ResetBoss()
    {
        StopAllCoroutines();
        ResetAttackVisuals();
        ClearHazards();
        Health = maxHealth;
        parryLog.Clear();
        pendingGroggy = false;
        lastPattern = null;
        velocity = Vector2.zero;
        rb.position = spawnPosition;
        transform.position = spawnPosition;
        state = State.Sleep;
    }

    void ClearHazards()
    {
        foreach (var p in FindObjectsByType<BossProjectile>(FindObjectsSortMode.None)) Destroy(p.gameObject);
        foreach (var h in FindObjectsByType<BossHazard>(FindObjectsSortMode.None)) Destroy(h.gameObject);
    }

    // ───────────────────────── 두뇌 (패턴 선택) ─────────────────────────

    IEnumerator Brain()
    {
        while (true)
        {
            // 쉬는 동안 따라다니기
            state = State.Chase;
            float idle = Random.Range(idleTimeRange.x, idleTimeRange.y);
            float t = 0f;
            do
            {
                ChaseStep();
                yield return null;
                t += Time.deltaTime;
            } while (t < idle);

            var pick = PickPattern();
            if (pick == null) continue;

            currentPattern = pick.Value;
            lastPattern = currentPattern;
            state = State.Attack;
            velocity = Vector2.zero;
            aimDir = DirToPlayer;

            switch (currentPattern)
            {
                case Pattern.Slash: yield return DoSlash(); break;
                case Pattern.Combo: yield return DoCombo(); break;
                case Pattern.Spin: yield return DoSpin(); break;
                case Pattern.Dagger: yield return DoDagger(); break;
                case Pattern.DaggerRing: yield return DoDaggerRing(daggerRing); break;
                case Pattern.DaggerRingRed: yield return DoDaggerRing(daggerRingRed); break;
                case Pattern.Spikes: yield return DoSpikes(); break;
                case Pattern.Charge: yield return DoCharge(); break;
            }

            ResetAttackVisuals();
            velocity = Vector2.zero;
        }
    }

    Pattern? PickPattern()
    {
        var pool = DistToPlayer <= nearRange ? NearPatterns : FarPatterns;

        // 같은 패턴이 연속으로 나오지 않게 직전 패턴은 뺀다 (그것밖에 없으면 허용)
        var candidates = new List<Pattern>();
        foreach (var p in pool) if (WeightOf(p) > 0f && p != lastPattern) candidates.Add(p);
        if (candidates.Count == 0)
            foreach (var p in pool) if (WeightOf(p) > 0f) candidates.Add(p);
        if (candidates.Count == 0) return null;

        float total = 0f;
        foreach (var p in candidates) total += WeightOf(p);
        float r = Random.value * total;
        foreach (var p in candidates)
        {
            r -= WeightOf(p);
            if (r <= 0f) return p;
        }
        return candidates[candidates.Count - 1];
    }

    float WeightOf(Pattern p)
    {
        switch (p)
        {
            case Pattern.Slash: return slash.weight;
            case Pattern.Combo: return combo.weight;
            case Pattern.Spin: return spin.weight;
            case Pattern.Dagger: return dagger.weight;
            case Pattern.DaggerRing: return daggerRing.weight;
            case Pattern.DaggerRingRed: return daggerRingRed.weight;
            case Pattern.Spikes: return spikes.weight;
            case Pattern.Charge: return charge.weight;
        }
        return 0f;
    }

    void ChaseStep()
    {
        Vector2 to = ToPlayer;
        float d = to.magnitude;
        if (d > 0.001f) Face(to / d);
        velocity = d > stopDistance ? to / d * moveSpeed : Vector2.zero;
    }

    // ───────────────────────── 패턴 ─────────────────────────

    // 근접 평타: 준비 모션 → 부채꼴 베기 (눈 반짝임 없음)
    IEnumerator DoSlash()
    {
        var s = slash;
        yield return Windup(s.windup, true, true, false);
        yield return Swing(aimDir, s.range, s.arc, s.lunge, MakeInfo(s.damage, s.knockback, true, true, s.groggyValue));
        yield return Recover(s.recovery);
    }

    // 3연격: 평타를 세 번 연속 (전부 패링하면 그로기 → 플레이어에게 주는 찬스 패턴)
    IEnumerator DoCombo()
    {
        var s = combo;
        for (int i = 0; i < s.hits; i++)
        {
            comboHit = i;
            yield return Windup(i == 0 ? s.firstWindup : s.nextWindup, true, true, i == 0);
            yield return Swing(aimDir, s.range, s.arc, s.lunge, MakeInfo(s.damage, s.knockback, true, true, s.groggyValue));
        }
        yield return Recover(s.recovery);
    }

    // 회전베기: 제자리에서 회전하며 주변 전체 공격 (패링 불가 → 거리 벌리기)
    IEnumerator DoSpin()
    {
        var s = spin;
        yield return Windup(s.windup, false, false, true);

        spinning = true;
        SetPose(Pose.Spin);
        outlineOn = true;
        attackColor = DangerColor;
        if (ringFx != null)
        {
            ringFx.sprite = GetDiscSprite(); // 테두리가 아니라 범위 전체를 칠함
            ringFx.enabled = true;
            ringFx.color = new Color(DangerColor.r, DangerColor.g, DangerColor.b, spinFillAlpha);
            SetFxRadius(ringFx, s.radius + GetPlayerRadius(player)); // 실제 판정 = 반지름 + 플레이어 반지름
        }

        var info = MakeInfo(s.damage, s.knockback, false, true, 0);
        float hitCooldown = 0f;
        for (float t = 0f; t < s.duration; t += Time.deltaTime)
        {
            velocity = Vector2.zero;
            spinAngle += s.spinSpeed * Time.deltaTime;
            hitCooldown -= Time.deltaTime;

            if (hitCooldown <= 0f && DistToPlayer <= s.radius + GetPlayerRadius(player))
            {
                info.source = rb.position;
                if (player.TakeDamage(info) == DamageResult.Hit) hitCooldown = s.hitInterval;
            }
            yield return null;
        }

        spinning = false;
        spinAngle = 0f;
        SetPose(Pose.Idle);
        if (ringFx != null) ringFx.enabled = false;
        yield return Recover(s.recovery);
    }

    // 단검 투척: 플레이어에게 하나 (눈 반짝임 없음)
    IEnumerator DoDagger()
    {
        var s = dagger;
        yield return Windup(s.windup, true, true, false);
        SetPose(Pose.Cast);
        SpawnDagger(aimDir, s.speed, MakeInfo(s.damage, s.knockback, true, false, 0));
        yield return Recover(s.recovery);
    }

    // 원형 단검: 사방으로 퍼지는 탄막 (노랑 = 패링 가능, 빨강 = 회피만)
    IEnumerator DoDaggerRing(DaggerRingSettings s)
    {
        yield return Windup(s.windup, s.canParry, false, true);

        var info = MakeInfo(s.damage, s.knockback, s.canParry, false, 0);
        int count = Mathf.Max(1, s.count);
        SetPose(Pose.Cast);
        for (int w = 0; w < s.waves; w++)
        {
            float offset = w * 180f / count; // 웨이브마다 살짝 엇갈리게
            for (int i = 0; i < count; i++)
            {
                float a = (offset + 360f * i / count) * Mathf.Deg2Rad;
                SpawnDagger(new Vector2(Mathf.Cos(a), Mathf.Sin(a)), s.speed, info);
            }
            if (w < s.waves - 1) yield return Hold(s.waveInterval);
        }
        yield return Recover(s.recovery);
    }

    // 가시 장판: 발 구르기 → 플레이어 방향으로 가시가 줄지어 솟아남
    IEnumerator DoSpikes()
    {
        var s = spikes;
        yield return Windup(s.windup, false, true, true);
        shake = 0.2f;
        SetPose(Pose.Cast);
        StartCoroutine(SpikeTrail(rb.position, aimDir));
        yield return Recover(s.recovery);
    }

    IEnumerator SpikeTrail(Vector2 origin, Vector2 dir)
    {
        var s = spikes;
        var info = MakeInfo(s.damage, s.knockback, false, false, 0);
        for (int i = 0; i < s.count; i++)
        {
            Vector2 pos = origin + dir * (s.startOffset + i * s.spacing);
            if (IsWallAt(pos, 0.1f)) yield break; // 벽에서 멈춤
            if (spikeRiseFrames != null && spikeRiseFrames.Length > 0)
                BossHazard.SpawnAnimated(spikeWarningFrames, spikeRiseFrames, spikeWarningTime, pos, s.lifetime, s.radius, info, player);
            else
                BossHazard.Spawn(spikeSprite, DangerColor, pos, s.lifetime, s.radius, info, player);
            for (float t = 0f; t < s.spawnInterval; t += Time.deltaTime) yield return null;
        }
    }

    // 돌진: 플레이어 방향으로 몸통박치기
    IEnumerator DoCharge()
    {
        var s = charge;
        yield return Windup(s.windup, true, true, true);

        Vector2 dir = aimDir;
        chargeInterrupted = false;
        SetPose(Pose.Cast);
        var info = MakeInfo(s.damage, s.knockback, true, true, s.groggyValue);
        info.sourceRadius = s.hitRadius; // 돌진하는 몸통 크기
        float maxTime = s.maxDistance / Mathf.Max(0.01f, s.speed);

        for (float t = 0f; t < maxTime; t += Time.deltaTime)
        {
            if (chargeInterrupted) break;
            if (WallAhead(dir, s.speed * Time.deltaTime + 0.05f)) break;
            velocity = dir * s.speed;

            info.source = rb.position;
            if (DistToPlayer <= s.hitRadius + GetPlayerRadius(player) || player.WouldParry(info))
            {
                var result = player.TakeDamage(info);
                if (result == DamageResult.Hit || result == DamageResult.Parried) break;
                // Dodged(대시 무적)면 그대로 통과
            }
            yield return null;
        }

        velocity = Vector2.zero;
        yield return Recover(s.recovery);
    }

    // ───────────────────────── 패턴 공통 동작 ─────────────────────────

    /// <summary>준비 모션. parryable이면 노란 테두리, 아니면 빨간 테두리. flash면 눈 반짝임.</summary>
    IEnumerator Windup(float time, bool parryable, bool trackPlayer, bool flash)
    {
        outlineOn = true;
        attackColor = parryable ? ParryColor : DangerColor;
        SetPose(Pose.Windup);

        float t = 0f;
        bool flashed = false;
        do
        {
            // 준비 동작의 맨 끝에서 반짝 → 바로 공격
            if (flash && !flashed && t >= time - eyeFlashDuration)
            {
                flashed = true;
                eyeFlashTimer = eyeFlashDuration;
            }
            if (trackPlayer) aimDir = DirToPlayer;
            Face(aimDir);
            velocity = Vector2.zero;
            lean = -aimDir * windupLean * Mathf.Clamp01(t / Mathf.Max(0.01f, time));
            yield return null;
            t += Time.deltaTime;
        } while (t < time);

        lean = Vector2.zero;
    }

    /// <summary>부채꼴 근접 공격 (플레이어 평타와 같은 방식).</summary>
    IEnumerator Swing(Vector2 dir, float range, float arc, float lunge, DamageInfo info)
    {
        ShowSlash(dir, range, arc, info.canParry ? ParryColor : DangerColor);
        SetPose(Pose.Cast);
        lean = dir * windupLean;
        bool done = false;
        float t = 0f;
        info.fanDir = dir;
        info.fanRange = range + GetPlayerRadius(player); // 화면에 그려지는 베기 부채꼴과 같은 크기
        info.fanArc = arc;
        do
        {
            velocity = dir * lunge;
            info.source = rb.position;
            // 플레이어가 베기 안에 있거나, 베기가 플레이어의 노란 패링 존에 닿으면 판정
            if (!done && (PlayerInFan(dir, range, arc) || player.WouldParry(info)))
            {
                // 대시 무적으로 피한 경우(Dodged)는 판정 시간 동안 계속 검사
                if (player.TakeDamage(info) != DamageResult.Dodged) done = true;
            }
            yield return null;
            t += Time.deltaTime;
        } while (t < meleeActiveTime);

        velocity = Vector2.zero;
        lean = Vector2.zero;
    }

    IEnumerator Recover(float time)
    {
        outlineOn = false;
        yield return Hold(time);
    }

    IEnumerator Hold(float time)
    {
        for (float t = 0f; t < time; t += Time.deltaTime)
        {
            velocity = Vector2.zero;
            yield return null;
        }
    }

    void SpawnDagger(Vector2 dir, float speed, DamageInfo info)
    {
        Vector2 pos = rb.position + dir * (bodyRadius + 0.1f);
        Color tint = Color.Lerp(Color.white, info.canParry ? ParryColor : DangerColor, daggerTintStrength);
        BossProjectile.Spawn(daggerSprite, tint, pos, dir, speed, daggerRadius, info, player);
    }

    DamageInfo MakeInfo(float damage, float knockback, bool canParry, bool isMelee, int groggyValue)
    {
        return new DamageInfo
        {
            amount = damage,
            source = rb.position,
            attacker = gameObject,
            knockback = knockback,
            sourceRadius = bodyRadius,
            canParry = canParry,
            isMelee = isMelee,
            groggyValue = groggyValue
        };
    }

    bool PlayerInFan(Vector2 dir, float range, float arc)
    {
        Vector2 to = ToPlayer;
        float d = to.magnitude;
        float pr = GetPlayerRadius(player);
        if (d > range + pr) return false;
        if (d <= bodyRadius + pr) return true;
        return Vector2.Angle(dir, to) <= arc * 0.5f;
    }

    // ───────────────────────── 피격 / 패링 ─────────────────────────

    public DamageResult TakeDamage(DamageInfo info)
    {
        if (state == State.Dead) return DamageResult.Ignored;
        if (state == State.Sleep)
        {
            if (holdSleep) return DamageResult.Ignored;
            Engage();
        }

        float dmg = info.amount * (state == State.Groggy ? groggyDamageMultiplier : 1f);
        Health = Mathf.Max(0f, Health - dmg);
        hurtFlash = 0.1f; // 움찔 없이 빨갛게만

        if (Health <= 0f) Die();
        return DamageResult.Hit;
    }

    public void OnParried(DamageInfo info)
    {
        if (state != State.Attack) return;
        shake = 0.15f;
        if (currentPattern == Pattern.Charge) chargeInterrupted = true; // 돌진은 패링되면 멈춤

        if (!info.isMelee) return; // 단검 패링은 그로기에 안 쌓임

        float now = Time.time;
        parryLog.Add(new ParryRecord { time = now, value = Mathf.Max(1, info.groggyValue) });
        parryLog.RemoveAll(r => now - r.time > groggyWindow);

        int sum = 0;
        foreach (var r in parryLog) sum += r.value;
        Debug.Log($"[Boss] 패링당함 ({sum}/{groggyThreshold})");
        if (sum >= groggyThreshold) pendingGroggy = true;
    }

    // ───────────────────────── 연출 ─────────────────────────

    void LateUpdate()
    {
        float dt = Time.deltaTime;
        hurtFlash -= dt;
        eyeFlashTimer -= dt;
        slashTimer -= dt;
        shake -= dt;
        deathTimer = state == State.Dead ? deathTimer + dt : 0f;

        int order = Mathf.RoundToInt(-(transform.position.y + sortYOffset) * 100f);

        if (body != null)
        {
            Vector2 off = lean;
            if (shake > 0f) off += Random.insideUnitCircle * 0.06f;
            if (state == State.Dead && deathTimer < deathDuration)
                off += Random.insideUnitCircle * deathShake * (0.5f + 0.5f * deathTimer / Mathf.Max(0.01f, deathDuration)); // 점점 세게 흔들림
            if (state == State.Groggy) off.x += Mathf.Sin(Time.time * 7f) * 0.06f;
            body.transform.localPosition = bodyOffset + off;
            body.transform.localRotation = spinning ? Quaternion.Euler(0f, 0f, -spinAngle) : Quaternion.identity;
            if (!spinning) body.flipX = facing.x < 0f;

            Color c = Color.white;
            if (state == State.Groggy) c = new Color(0.6f, 0.75f, 1f);
            if (state == State.Dead)
            {
                // 붉게 깜빡이며 흔들리다가 투명해짐 (처음 20%는 그대로, 나머지 동안 사라짐)
                float k = Mathf.Clamp01((deathTimer - deathDuration * 0.2f) / Mathf.Max(0.01f, deathDuration * 0.8f));
                c = Color.Lerp(Color.white, new Color(1f, 0.45f, 0.45f), 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
                c.a = 1f - k;
            }
            if (hurtFlash > 0f) c = new Color(1f, 0.35f, 0.35f, c.a);
            body.color = c;
            body.sortingOrder = order;
        }

        if (outline != null)
        {
            outline.enabled = outlineOn && state == State.Attack;
            if (body != null) outline.flipX = body.flipX;
            var oc = attackColor;
            oc.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 20f);
            outline.color = oc;
            outline.sortingOrder = order - 1;
        }

        if (eyeFlash != null)
        {
            bool show = eyeFlashTimer > 0f && state == State.Attack;
            eyeFlash.enabled = show;
            if (show)
            {
                float k = 1f - eyeFlashTimer / Mathf.Max(0.01f, eyeFlashDuration);
                float sc = Mathf.Lerp(0.5f, 1f, k * k) * eyeFlashSize; // 점점 커지다 공격 직전에 최대
                eyeFlash.transform.localPosition = new Vector3(facing.x < 0f ? -eyeOffset.x : eyeOffset.x, eyeOffset.y, 0f);
                eyeFlash.transform.localScale = new Vector3(sc, sc, 1f);
                eyeFlash.transform.localRotation = Quaternion.Euler(0f, 0f, k * 90f);
                eyeFlash.color = Color.Lerp(attackColor, Color.white, k); // 마지막에 하얗게 번쩍
                eyeFlash.sortingOrder = order + 3;
            }
        }

        if (slashFx != null)
        {
            slashFx.enabled = slashTimer > 0f;
            var sc = slashFx.color;
            sc.a = Mathf.Clamp01(slashTimer / SlashFadeTime);
            slashFx.color = sc;
            slashFx.sortingOrder = order + 1;
        }

        if (ringFx != null)
        {
            ringFx.sortingOrder = -31000; // 바닥 위, 보스 / 플레이어 아래
            if (ringFx.enabled)
            {
                var rc = DangerColor;
                rc.a = spinFillAlpha * (0.8f + 0.2f * Mathf.Sin(Time.time * 14f));
                ringFx.color = rc;
            }
        }
    }

    void ShowSlash(Vector2 dir, float range, float arc, Color color)
    {
        if (slashFx == null) return;
        slashFx.sprite = FxShapes.Sector(arc);                    // 실제 판정 각도와 같은 부채꼴
        slashFx.transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
        SetFxRadius(slashFx, range + GetPlayerRadius(player));    // 실제 판정 = 범위 + 플레이어 반지름
        slashFx.color = color;
        slashTimer = meleeActiveTime + SlashFadeTime;
    }

    static Sprite discSprite;

    /// <summary>꽉 찬 흰 원 (코드에서 생성). 색은 SpriteRenderer.color로 칠한다.</summary>
    static Sprite GetDiscSprite()
    {
        if (discSprite != null) return discSprite;
        const int n = 64;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var px = new Color32[n * n];
        float c = (n - 1) * 0.5f, r = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
                if ((x - c) * (x - c) + (y - c) * (y - c) <= r * r) px[y * n + x] = new Color32(255, 255, 255, 255);
        tex.SetPixels32(px);
        tex.Apply();
        discSprite = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), 16f);
        return discSprite;
    }

    /// <summary>스프라이트 바깥 반지름이 worldRadius가 되도록 크기 조절.</summary>
    static void SetFxRadius(SpriteRenderer sr, float worldRadius)
    {
        float r = sr.sprite != null ? sr.sprite.bounds.extents.x : 1f;
        sr.transform.localScale = Vector3.one * (worldRadius / Mathf.Max(0.01f, r));
    }

    void ResetAttackVisuals()
    {
        pose = Pose.Idle;
        outlineOn = false;
        spinning = false;
        spinAngle = 0f;
        lean = Vector2.zero;
        eyeFlashTimer = 0f;
        slashTimer = 0f;
        if (outline != null) outline.enabled = false;
        if (slashFx != null) slashFx.enabled = false;
        if (ringFx != null) ringFx.enabled = false;
        if (eyeFlash != null) eyeFlash.enabled = false;
    }

    // ───────────────────────── 유틸 ─────────────────────────

    Vector2 ToPlayer => (Vector2)player.transform.position - rb.position;
    float DistToPlayer => ToPlayer.magnitude;
    Vector2 DirToPlayer
    {
        get
        {
            Vector2 d = ToPlayer;
            return d.sqrMagnitude > 0.0001f ? d.normalized : facing;
        }
    }

    void SetPose(Pose p)
    {
        pose = p;
        poseStartTime = Time.time;
    }

    void Face(Vector2 dir)
    {
        if (dir.sqrMagnitude > 0.0001f) lookDir = dir;
        if (Mathf.Abs(dir.x) > 0.05f) facing = dir;
    }

    static readonly Collider2D[] overlapBuffer = new Collider2D[16];
    static readonly RaycastHit2D[] castBuffer = new RaycastHit2D[16];
    static ContactFilter2D solidFilter = new ContactFilter2D { useTriggers = false };

    /// <summary>벽 = Rigidbody가 없는 일반(트리거 아닌) 콜라이더. 아레나 벽이 이 조건에 맞는다.</summary>
    public static bool IsWallAt(Vector2 pos, float radius)
    {
        if (ArenaBounds.IsOutside(pos, 0f)) return true; // 원형 아레나 밖
        int n = Physics2D.OverlapCircle(pos, radius, solidFilter, overlapBuffer);
        for (int i = 0; i < n; i++)
            if (overlapBuffer[i].attachedRigidbody == null) return true;
        return false;
    }

    bool WallAhead(Vector2 dir, float distance)
    {
        if (ArenaBounds.IsOutside(rb.position + dir * distance, bodyRadius)) return true;
        int n = Physics2D.CircleCast(rb.position, bodyRadius * 0.9f, dir, solidFilter, castBuffer, distance);
        for (int i = 0; i < n; i++)
            if (castBuffer[i].collider.attachedRigidbody == null) return true;
        return false;
    }

    static PlayerController cachedPlayer;
    static float cachedPlayerRadius = 0.4f;

    public static float GetPlayerRadius(PlayerController p)
    {
        if (p != cachedPlayer)
        {
            cachedPlayer = p;
            var c = p != null ? p.GetComponent<CircleCollider2D>() : null;
            cachedPlayerRadius = c != null ? c.radius * Mathf.Abs(p.transform.lossyScale.x) : 0.4f;
        }
        return cachedPlayerRadius;
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, nearRange);
        Gizmos.color = Color.gray;
        Gizmos.DrawWireSphere(transform.position, aggroRange);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, spin.radius);
    }
}
