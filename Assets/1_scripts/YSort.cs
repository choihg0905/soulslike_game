using UnityEngine;

/// <summary>탑뷰에서 y 좌표가 낮을수록(화면 아래) 앞에 그려지도록 sortingOrder를 갱신한다.</summary>
public class YSort : MonoBehaviour
{
    public SpriteRenderer target;
    [Tooltip("발 위치 보정 (스프라이트 중심에서 발까지의 y 오프셋)")]
    public float yOffset = 0f;
    [Tooltip("항상 target보다 한 칸 위에 그려질 렌더러 (공격 이펙트 등)")]
    public SpriteRenderer[] attached;

    void LateUpdate()
    {
        if (target == null) return;
        int order = Mathf.RoundToInt(-(transform.position.y + yOffset) * 100f);
        target.sortingOrder = order;
        if (attached == null) return;
        foreach (var r in attached)
            if (r != null) r.sortingOrder = order + 1;
    }
}
