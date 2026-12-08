using UnityEngine;

/// <summary>
/// 원형 아레나. 테두리에 원형 벽(EdgeCollider2D)을 만들고, 보스의 단검 / 가시 / 돌진이 아레나 밖으로 나가지 않게 한다.
/// 아레나 오브젝트의 Scale을 바꾸면 그림과 벽이 같이 커지고 작아진다.
/// </summary>
[RequireComponent(typeof(EdgeCollider2D))]
public class ArenaBounds : MonoBehaviour
{
    [Tooltip("그림 기준 바닥 반지름 (Scale 1일 때, 유닛)")]
    public float localRadius = 3.9f;
    [Tooltip("벽 원을 몇 조각으로 나눌지")]
    public int segments = 48;

    public static ArenaBounds Current { get; private set; }

    public float WorldRadius => localRadius * Mathf.Abs(transform.lossyScale.x);
    public Vector2 Center => transform.position;

    void OnEnable() { Current = this; }
    void OnDisable() { if (Current == this) Current = null; }

    void Awake()
    {
        BuildWall();
    }

    /// <summary>EdgeCollider2D를 원 모양으로 만든다 (로컬 좌표라 Scale을 따라감).</summary>
    public void BuildWall()
    {
        var edge = GetComponent<EdgeCollider2D>();
        int n = Mathf.Max(8, segments);
        var pts = new Vector2[n + 1];
        for (int i = 0; i <= n; i++)
        {
            float a = (float)i / n * Mathf.PI * 2f;
            pts[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * localRadius;
        }
        edge.points = pts;
    }

    /// <summary>pos가 아레나 밖인지 (margin만큼 안쪽까지 밖으로 침). 아레나가 없으면 항상 false.</summary>
    public static bool IsOutside(Vector2 pos, float margin)
    {
        if (Current == null) return false;
        float r = Current.WorldRadius - margin;
        return (pos - Current.Center).sqrMagnitude > r * r;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.8f);
        Vector3 c = transform.position;
        float r = WorldRadius;
        Vector3 prev = c + new Vector3(r, 0f, 0f);
        for (int i = 1; i <= 48; i++)
        {
            float a = i / 48f * Mathf.PI * 2f;
            Vector3 p = c + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            Gizmos.DrawLine(prev, p);
            prev = p;
        }
    }
}
