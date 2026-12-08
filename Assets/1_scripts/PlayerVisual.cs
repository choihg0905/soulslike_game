using UnityEngine;

/// <summary>
/// 플레이어 4방향 그림 / 애니메이션. PlayerController의 상태를 읽어서 그림만 바꾼다 (게임 로직은 안 건드림).
/// - 평소 / 대시 / 에스트 / 피격 / 사망: Idle 그림 (색 변화는 PlayerController가 그대로 처리)
/// - 이동 중: Idle 그림이 살짝 통통 튐 (걷기 그림이 생기면 교체)
/// - 공격: Attack 4프레임 (준비 → 베기 → 베기 → 마무리)
/// - 패링: Parry 3프레임
/// 프레임은 Tools > Soulslike > Apply Team Art 메뉴가 연결한다.
/// </summary>
[DefaultExecutionOrder(100)]
public class PlayerVisual : MonoBehaviour
{
    public PlayerController player;
    public SpriteRenderer body;

    public DirectionalFrames idle = new DirectionalFrames();
    public DirectionalFrames attack = new DirectionalFrames();
    public DirectionalFrames parry = new DirectionalFrames();

    [Header("이동 통통 튀기")]
    public float walkBobHeight = 1f / 32f;
    public float walkBobSpeed = 14f;

    Vector3 baseLocalPos;

    void Awake()
    {
        if (player == null) player = GetComponentInParent<PlayerController>();
        if (body != null) baseLocalPos = body.transform.localPosition;

        // 예전 흰 베기 이펙트가 꺼져 있으면 다시 켠다 (Apply Team Art가 껐던 것 복구)
        if (player != null && player.slashFx == null)
        {
            var fx = player.transform.Find("SlashFX");
            if (fx != null)
            {
                fx.gameObject.SetActive(true);
                player.slashFx = fx.GetComponent<SpriteRenderer>();
            }
        }
    }

    void LateUpdate()
    {
        if (player == null || body == null) return;

        var st = player.CurrentState;
        float t = player.StateTime;
        Vector2 dir = player.AimDir;
        Sprite s = null;

        switch (st)
        {
            case PlayerController.State.Attack:
            {
                dir = player.ActionDir;
                float w = player.attackWindup, a = player.attackActive;
                int frame = t < w ? 0 : t < w + a * 0.5f ? 1 : t < w + a + 0.05f ? 2 : 3;
                s = attack.FrameIndex(dir, frame);
                break;
            }
            case PlayerController.State.Parry:
            {
                dir = player.ActionDir;
                float pa = player.parryActive;
                int frame = player.ParrySucceeded ? 2 : t < pa * 0.35f ? 0 : t < pa ? 1 : 2;
                s = parry.FrameIndex(dir, frame);
                break;
            }
            case PlayerController.State.Ultimate:
            {
                dir = player.ActionDir;
                float w = player.ultWindup, a = player.ultActive;
                int frame = t < w ? 0 : t < w + a * 0.5f ? 1 : t < w + a + 0.05f ? 2 : 3;
                s = attack.FrameIndex(dir, frame);
                break;
            }
            case PlayerController.State.Dash:
                dir = player.ActionDir;
                break;
        }

        if (s == null) s = idle.Frame(dir, 0f, 0f, false);
        if (s != null) body.sprite = s;
        body.flipX = false;

        float bob = 0f;
        if (st == PlayerController.State.Free && player.IsMoving)
            bob = Mathf.Abs(Mathf.Sin(Time.time * walkBobSpeed)) * walkBobHeight;
        body.transform.localPosition = baseLocalPos + new Vector3(0f, bob, 0f);
    }
}
