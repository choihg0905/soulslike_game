using UnityEngine;

/// <summary>
/// 보스 4방향 그림 / 애니메이션. Boss의 상태와 자세(준비/공격)를 읽어서 그림만 바꾼다.
/// - 따라다니기 / 그로기 / 사망: Idle (그로기 파란색, 사망 회색은 Boss가 그대로 처리)
/// - 각 패턴: 준비 모션(windup) → 공격 모션(cast)
/// - 회전베기: 4방향 Idle 그림을 빠르게 돌려서 회전처럼 보이게 함
/// - 노랑/빨강 테두리: 그림 모양을 따라 셰이더로 그림 (Resources/Sprite-Outline)
/// 프레임은 Tools > Soulslike > Apply Team Art 메뉴가 연결한다.
/// </summary>
[DefaultExecutionOrder(100)]
public class BossVisual : MonoBehaviour
{
    public Boss boss;
    public SpriteRenderer body;

    [Header("Frames")]
    public DirectionalFrames idle = new DirectionalFrames();
    public DirectionalFrames meleeWindup = new DirectionalFrames();
    public DirectionalFrames meleeCast = new DirectionalFrames();
    public DirectionalFrames comboWindup = new DirectionalFrames();
    [Tooltip("3연격: 한 타당 2프레임씩 (총 6프레임)")]
    public DirectionalFrames comboCast = new DirectionalFrames();
    public DirectionalFrames throwWindup = new DirectionalFrames();
    public DirectionalFrames throwCast = new DirectionalFrames();
    public DirectionalFrames radialWindup = new DirectionalFrames();
    public DirectionalFrames radialCast = new DirectionalFrames();
    public DirectionalFrames spikeWindup = new DirectionalFrames();
    public DirectionalFrames spikeCast = new DirectionalFrames();
    public DirectionalFrames dashWindup = new DirectionalFrames();
    public DirectionalFrames dashCast = new DirectionalFrames();

    [Header("Speed (초당 프레임)")]
    public float idleFps = 3f;
    public float windupFps = 5f;
    public float castFps = 10f;

    static readonly Vector2[] SpinOrder = { Vector2.down, Vector2.right, Vector2.up, Vector2.left };
    static readonly int OutlineId = Shader.PropertyToID("_Outline");
    static readonly int OutlineColorId = Shader.PropertyToID("_OutlineColor");

    MaterialPropertyBlock mpb;
    bool useShaderOutline;

    void Awake()
    {
        if (boss == null) boss = GetComponentInParent<Boss>();
    }

    void Start()
    {
        // 그림 모양 테두리 셰이더가 있으면 사용하고, 예전 테두리(통짜 실루엣)는 끈다
        var shader = Resources.Load<Shader>("Sprite-Outline");
        if (shader != null && body != null)
        {
            body.material = new Material(shader);
            mpb = new MaterialPropertyBlock();
            useShaderOutline = true;
            if (boss != null && boss.outline != null) boss.outline.gameObject.SetActive(false);
        }
    }

    void LateUpdate()
    {
        if (boss == null || body == null) return;

        Vector2 dir = boss.LookDir;
        float t = Time.time - boss.PoseStartTime;
        Sprite s = null;

        if (boss.CurrentState == Boss.State.Attack)
        {
            switch (boss.CurrentPose)
            {
                case Boss.Pose.Spin:
                    int k = Mathf.FloorToInt(boss.SpinAngle / 90f) % 4;
                    s = idle.Frame(SpinOrder[k], 0f, 0f, false);
                    break;
                case Boss.Pose.Windup:
                    s = WindupOf(boss.CurrentPattern)?.Frame(dir, t, windupFps, false);
                    break;
                case Boss.Pose.Cast:
                    if (boss.CurrentPattern == Boss.Pattern.Combo)
                        s = comboCast.FrameIndex(dir, boss.ComboHit * 2 + (t * castFps >= 1f ? 1 : 0));
                    else
                        s = CastOf(boss.CurrentPattern)?.Frame(dir, t, castFps, false);
                    break;
            }
        }

        if (s == null) s = idle.Frame(dir, Time.time, idleFps, true);
        if (s != null) body.sprite = s;

        // Boss가 예전 방식으로 넣는 좌우 반전 / 회전은 4방향 그림에서는 끔
        body.flipX = false;
        body.transform.localRotation = Quaternion.identity;

        if (useShaderOutline)
        {
            body.GetPropertyBlock(mpb);
            mpb.SetFloat(OutlineId, boss.OutlineVisible ? 1f : 0f);
            Color c = boss.OutlineColor;
            c.a = 0.75f + 0.25f * Mathf.Sin(Time.time * 20f);
            mpb.SetColor(OutlineColorId, c);
            body.SetPropertyBlock(mpb);
        }
    }

    DirectionalFrames WindupOf(Boss.Pattern p)
    {
        switch (p)
        {
            case Boss.Pattern.Slash: return meleeWindup;
            case Boss.Pattern.Combo: return comboWindup;
            case Boss.Pattern.Dagger: return throwWindup;
            case Boss.Pattern.DaggerRing:
            case Boss.Pattern.DaggerRingRed: return radialWindup;
            case Boss.Pattern.Spikes: return spikeWindup;
            case Boss.Pattern.Charge: return dashWindup;
            case Boss.Pattern.Spin: return meleeWindup; // 회전 전 준비
        }
        return null;
    }

    DirectionalFrames CastOf(Boss.Pattern p)
    {
        switch (p)
        {
            case Boss.Pattern.Slash: return meleeCast;
            case Boss.Pattern.Combo: return comboCast;
            case Boss.Pattern.Dagger: return throwCast;
            case Boss.Pattern.DaggerRing:
            case Boss.Pattern.DaggerRingRed: return radialCast;
            case Boss.Pattern.Spikes: return spikeCast;
            case Boss.Pattern.Charge: return dashCast;
        }
        return null;
    }
}
