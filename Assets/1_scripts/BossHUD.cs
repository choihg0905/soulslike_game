using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 소울라이크식 보스 체력바 (화면 아래 중앙, 이름은 바 왼쪽 위).
/// 전투가 시작되면 나타나고, 보스가 죽으면 잠시 뒤 사라진다.
/// 깎인 체력은 노란 바(trail)로 잠깐 남았다가 따라 줄어든다.
/// Fill / Trail은 pivot.x = 0 인 RectTransform이며 localScale.x로 비율을 표현한다.
/// </summary>
public class BossHUD : MonoBehaviour
{
    public Boss boss;
    [Tooltip("켜고 끌 체력바 묶음 (이 스크립트가 붙은 오브젝트가 아니라 그 자식)")]
    public GameObject root;
    public RectTransform fill;
    public RectTransform trail;
    public Text nameText;
    [Tooltip("체크하면 이름이 바 왼쪽 위, 끄면 오른쪽 위")]
    public bool nameOnLeft = true;

    [Tooltip("피가 깎인 뒤 노란 바가 줄어들기 시작할 때까지 대기 시간")]
    public float trailDelay = 0.6f;
    [Tooltip("노란 바가 줄어드는 속도 (초당 비율)")]
    public float trailSpeed = 0.5f;
    public float hideDelayAfterDeath = 2f;

    float trailRatio = 1f;
    float lastRatio = 1f;
    float trailHold;
    float deadTimer;

    void Start()
    {
        ApplyNameSide();
    }

    /// <summary>이름 위치를 바 왼쪽 위 / 오른쪽 위로 맞춘다 (씬을 다시 만들 필요 없이 실행 시 적용).</summary>
    public void ApplyNameSide()
    {
        if (nameText == null) return;
        var rt = nameText.rectTransform;
        float x = nameOnLeft ? 0f : 1f;
        rt.anchorMin = rt.anchorMax = new Vector2(x, 1f);
        rt.pivot = new Vector2(x, 0f);
        rt.anchoredPosition = new Vector2(0f, rt.anchoredPosition.y);
        nameText.alignment = nameOnLeft ? TextAnchor.LowerLeft : TextAnchor.LowerRight;
    }

    void Update()
    {
        if (boss == null) boss = FindFirstObjectByType<Boss>();

        bool show = false;
        if (boss != null)
        {
            if (boss.CurrentState == Boss.State.Dead)
            {
                deadTimer += Time.unscaledDeltaTime;
                show = deadTimer < hideDelayAfterDeath;
            }
            else
            {
                deadTimer = 0f;
                show = boss.IsInCombat;
            }
        }

        if (root != null && root.activeSelf != show) root.SetActive(show);
        if (boss == null) return;

        float ratio = boss.maxHealth > 0f ? Mathf.Clamp01(boss.Health / boss.maxHealth) : 0f;
        if (!show)
        {
            trailRatio = lastRatio = ratio;
            return;
        }

        if (nameText != null) nameText.text = boss.bossName;

        if (ratio < lastRatio) trailHold = trailDelay;
        if (ratio > trailRatio) trailRatio = ratio; // 회복/리셋
        lastRatio = ratio;

        trailHold -= Time.unscaledDeltaTime;
        if (trailHold <= 0f) trailRatio = Mathf.MoveTowards(trailRatio, ratio, trailSpeed * Time.unscaledDeltaTime);

        SetRatio(fill, ratio);
        SetRatio(trail, trailRatio);
    }

    static void SetRatio(RectTransform rt, float ratio)
    {
        if (rt == null) return;
        rt.localScale = new Vector3(Mathf.Clamp01(ratio), 1f, 1f);
    }
}
