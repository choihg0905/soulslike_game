using UnityEngine;

/// <summary>
/// 패링 성공 표시: 작고 짧은 섬광 하나. 그림 파일 없이 코드로 만든 작은 별 모양.
/// 크기 / 시간 / 색은 아래 값 수정.
/// </summary>
public class ParrySpark : MonoBehaviour
{
    // ── 패링 섬광 기본값 조정 ──
    const float DefaultStart = 0.5f;   // 시작 크기 (유닛)
    const float DefaultEnd = 1.1f;     // 끝 크기
    const float DefaultDuration = 0.16f; // 지속 시간(초)
    static readonly Color DefaultColor = new Color(1f, 0.95f, 0.6f, 1f);

    float StartScale = DefaultStart, EndScale = DefaultEnd, Duration = DefaultDuration;
    Color SparkColor = DefaultColor;

    static Sprite sprite;
    SpriteRenderer sr;
    float t;

    public static void Spawn(Vector2 pos)
    {
        Spawn(pos, DefaultColor, DefaultStart, DefaultEnd, DefaultDuration);
    }

    public static void Spawn(Vector2 pos, Color color, float startScale, float endScale, float duration)
    {
        var go = new GameObject("ParrySpark");
        go.transform.position = pos;
        var sp = go.AddComponent<ParrySpark>();
        sp.SparkColor = color; sp.StartScale = startScale; sp.EndScale = endScale; sp.Duration = duration;
        sp.Apply();
    }

    void Awake()
    {
        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = GetSprite();
        sr.sortingOrder = 31000;
        transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 45f));
    }

    void Apply()
    {
        sr.color = SparkColor;
        transform.localScale = Vector3.one * StartScale;
    }

    void Update()
    {
        t += Time.unscaledDeltaTime; // 패링 때 잠깐 느려지는 히트스톱에도 같은 속도로 재생
        float k = Mathf.Clamp01(t / Duration);
        transform.localScale = Vector3.one * Mathf.Lerp(StartScale, EndScale, 1f - (1f - k) * (1f - k));
        var c = SparkColor;
        c.a = 1f - k;
        sr.color = c;
        if (k >= 1f) Destroy(gameObject);
    }

    // 16x16 4갈래 별 (가운데 밝고 끝으로 갈수록 가늘어짐)
    static Sprite GetSprite()
    {
        if (sprite != null) return sprite;
        const int n = 16;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        var px = new Color32[n * n];
        float c = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = Mathf.Abs(x - c), dy = Mathf.Abs(y - c);
                float major = Mathf.Max(dx, dy), minor = Mathf.Min(dx, dy);
                bool on = minor <= 0.9f * (1f - major / (c + 0.5f)) + 0.2f;
                if (on) px[y * n + x] = new Color32(255, 255, 255, 255);
            }
        tex.SetPixels32(px);
        tex.Apply();
        sprite = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
        return sprite;
    }
}
