using UnityEngine;

/// <summary>
/// 에스트 회복 이펙트용 초록 입자 (+ 모양 도트). 그림 파일 없이 코드에서 만든다.
/// 위로 떠오르며 서서히 사라진다.
/// </summary>
public class HealParticle : MonoBehaviour
{
    public static Color particleColor = new Color(0.45f, 1f, 0.45f);

    static Sprite sprite;

    Vector2 velocity;
    float life;
    float age;
    SpriteRenderer sr;

    public static void Spawn(Vector2 position, Vector2 velocity, float life)
    {
        var go = new GameObject("HealFx");
        go.transform.position = position;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSprite();
        sr.color = particleColor;
        sr.sortingOrder = 31000;

        var p = go.AddComponent<HealParticle>();
        p.sr = sr;
        p.velocity = velocity;
        p.life = Mathf.Max(0.05f, life);
    }

    void Update()
    {
        float dt = Time.deltaTime;
        age += dt;
        if (age >= life) { Destroy(gameObject); return; }

        transform.position += (Vector3)(velocity * dt);
        velocity *= Mathf.Max(0f, 1f - 2.5f * dt); // 점점 느려짐

        var c = particleColor;
        c.a = 1f - age / life;
        sr.color = c;
    }

    static Sprite GetSprite()
    {
        if (sprite != null) return sprite;
        var tex = new Texture2D(5, 5, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.SetPixels32(new Color32[25]);
        for (int i = 0; i < 5; i++)
        {
            tex.SetPixel(2, i, Color.white);
            tex.SetPixel(i, 2, Color.white);
        }
        tex.Apply();
        sprite = Sprite.Create(tex, new Rect(0f, 0f, 5f, 5f), new Vector2(0.5f, 0.5f), 16f);
        return sprite;
    }
}
