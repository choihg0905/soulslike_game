using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 판정 범위 표시용 부채꼴 그림을 코드로 만든다. 반지름 1유닛짜리라 Scale = 실제 판정 거리.
/// 흰색(플레이어 평타) / 노란색(패링 · 보스 패링 가능 공격) / 빨간색(보스 패링 불가 공격)이
/// 모두 실제 판정(거리, 각도)과 같은 모양으로 그려지게 하는 데 쓴다.
/// </summary>
public static class FxShapes
{
    static readonly Dictionary<int, Sprite> cache = new Dictionary<int, Sprite>();

    /// <summary>+x 방향을 보는 부채꼴. arcDegrees가 360이면 원. 안쪽은 반투명, 가장자리는 진하게.</summary>
    public static Sprite Sector(float arcDegrees)
    {
        int key = Mathf.Clamp(Mathf.RoundToInt(arcDegrees), 1, 360);
        Sprite s;
        if (cache.TryGetValue(key, out s) && s != null) return s;

        const int n = 128;
        const float fillAlpha = 0.12f; // 안쪽은 아주 연하게 (바깥 호가 판정 거리)
        const float edgeAlpha = 0.9f;
        const float ringPx = 7f;  // 바깥 호 두께
        const float sidePx = 2f;  // 옆 변 두께
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[n * n];
        float c = (n - 1) * 0.5f, R = n * 0.5f;
        float half = key * 0.5f;
        bool full = key >= 359;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - c, dy = y - c;
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                if (d > R - 0.5f) continue;
                float ang = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                if (!full && ang > half) continue;

                bool edge = d > R - ringPx;
                if (!full && !edge)
                {
                    // 부채꼴 옆 변 가까이도 진하게
                    float diff = half - ang;
                    float side = diff >= 90f ? d : d * Mathf.Sin(diff * Mathf.Deg2Rad);
                    edge = side < sidePx;
                }
                byte a = (byte)Mathf.RoundToInt((edge ? edgeAlpha : fillAlpha) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        tex.Apply();
        s = Sprite.Create(tex, new Rect(0f, 0f, n, n), new Vector2(0.5f, 0.5f), n * 0.5f); // 반지름이 정확히 1유닛
        cache[key] = s;
        return s;
    }
}
