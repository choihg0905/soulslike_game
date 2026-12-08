using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Soulslike > Add Boss To Scene
///   현재 씬에 보스, 보스 체력바를 만들고 Boss 프리팹으로 저장한다.
///   플레이어 / HUD / 아레나는 건드리지 않는다. (허수아비는 공격이 겹치지 않게 비활성화)
///   임시 도트 스프라이트는 Assets/4_resourse/boss 에 만들어지며, 이미 있으면 덮어쓰지 않는다.
///
/// Tools > Soulslike > Regenerate Boss Outline
///   boss.png 그림을 바꾼 뒤 실행하면 공격 테두리(boss_outline.png)를 새 그림에 맞게 다시 만든다.
/// </summary>
public static class BossSetup
{
    const string ArtDir = "Assets/4_resourse";
    const string BossArtDir = "Assets/4_resourse/boss";
    const string PrefabDir = "Assets/3_prefeb";
    const int PPU = 16;

    [MenuItem("Tools/Soulslike/Add Boss To Scene")]
    public static void AddBoss()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("보스 추가", "플레이 모드를 끄고 실행해 주세요.", "확인");
            return;
        }

        var oldBoss = GameObject.Find("Boss");
        var oldHud = GameObject.Find("BossHUD");
        if (oldBoss != null || oldHud != null)
        {
            if (!EditorUtility.DisplayDialog("보스 추가",
                    "씬에 이미 Boss가 있습니다. 지우고 새로 만들까요?\n(씬에서 바꾼 보스 수치도 기본값으로 돌아갑니다)",
                    "새로 만들기", "취소"))
                return;
            if (oldBoss != null) UnityEngine.Object.DestroyImmediate(oldBoss);
            if (oldHud != null) UnityEngine.Object.DestroyImmediate(oldHud);
        }

        Directory.CreateDirectory(BossArtDir);
        Directory.CreateDirectory(PrefabDir);

        // ── 스프라이트 ──
        Sprite bossSpr = EnsureSprite(BossArtDir + "/boss.png", 24, 24, DrawBoss);
        Sprite outlineSpr = BuildOutlineSprite();
        Sprite daggerSpr = EnsureSprite(BossArtDir + "/dagger.png", 12, 5, DrawDagger);
        Sprite spikeSpr = EnsureSprite(BossArtDir + "/spike.png", 14, 14, DrawSpike);
        Sprite flashSpr = EnsureSprite(BossArtDir + "/eye_flash.png", 9, 9, DrawFlash);
        Sprite slashSpr = EnsureSprite(ArtDir + "/fx_slash.png", 40, 40, t => Arc(t, 20, 20, 14, 19, 60));
        Sprite ringSpr = EnsureSprite(ArtDir + "/fx_ring.png", 64, 64, t => Arc(t, 32, 32, 29.5f, 32, 180));

        // ── 보스 오브젝트 ──
        var go = new GameObject("Boss");
        go.transform.position = new Vector3(5f, 0f, 0f);

        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.mass = 50f; // 플레이어가 밀어도 잘 안 밀리게
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

        var col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.6f;

        var bodyGo = new GameObject("Body");
        bodyGo.transform.SetParent(go.transform, false);
        var bodySr = bodyGo.AddComponent<SpriteRenderer>();
        bodySr.sprite = bossSpr;

        var outlineGo = new GameObject("Outline");
        outlineGo.transform.SetParent(bodyGo.transform, false);
        var outlineSr = outlineGo.AddComponent<SpriteRenderer>();
        outlineSr.sprite = outlineSpr;
        outlineSr.enabled = false;

        var eye = MakeFx(go.transform, "EyeFlash", flashSpr);
        var slash = MakeFx(go.transform, "SlashFX", slashSpr);
        var ring = MakeFx(go.transform, "SpinRing", ringSpr);

        var boss = go.AddComponent<Boss>();
        boss.body = bodySr;
        boss.outline = outlineSr;
        boss.eyeFlash = eye;
        boss.slashFx = slash;
        boss.ringFx = ring;
        boss.daggerSprite = daggerSpr;
        boss.spikeSprite = spikeSpr;
        boss.eyeOffset = new Vector2(0.22f, 0.34f);

        // ── 허수아비 비활성화 (공격이 섞이지 않게. 필요하면 하이어라키에서 다시 체크) ──
        var dummy = GameObject.Find("Training Dummy");
        if (dummy != null) dummy.SetActive(false);

        // ── 보스 체력바 ──
        BuildBossHud(boss);

        // ── 저장 ──
        PrefabUtility.SaveAsPrefabAssetAndConnect(go, PrefabDir + "/Boss.prefab", InteractionMode.AutomatedAction);
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = go;
        Debug.Log("[BossSetup] 보스 추가 완료. 플레이해서 보스에게 다가가면 전투가 시작됩니다.");
    }

    [MenuItem("Tools/Soulslike/Regenerate Boss Outline")]
    public static void RegenerateOutline()
    {
        if (!File.Exists(BossArtDir + "/boss.png"))
        {
            EditorUtility.DisplayDialog("테두리 다시 만들기", BossArtDir + "/boss.png 가 없습니다. 먼저 Add Boss To Scene을 실행하세요.", "확인");
            return;
        }
        BuildOutlineSprite();
        Debug.Log("[BossSetup] boss_outline.png 다시 만듦");
    }

    // ───────────────────────── HUD ─────────────────────────

    static void BuildBossHud(Boss boss)
    {
        var canvasGo = new GameObject("BossHUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // 바 묶음 (화면 아래 중앙에서 조금 위)
        var bar = new GameObject("BossBar", typeof(RectTransform));
        bar.transform.SetParent(canvasGo.transform, false);
        var barRt = bar.GetComponent<RectTransform>();
        barRt.anchorMin = barRt.anchorMax = new Vector2(0.5f, 0f);
        barRt.pivot = new Vector2(0.5f, 0f);
        barRt.anchoredPosition = new Vector2(0f, 150f);
        barRt.sizeDelta = new Vector2(1000f, 22f);

        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(bar.transform, false);
        Stretch(bg.GetComponent<RectTransform>(), 0f);
        bg.GetComponent<Image>().color = new Color(0.05f, 0.05f, 0.05f, 0.85f);

        var trail = MakeFill(bar.transform, "Trail", new Color(0.95f, 0.75f, 0.3f));
        var fill = MakeFill(bar.transform, "Fill", new Color(0.6f, 0.08f, 0.08f));

        // 이름 (바 왼쪽 위)
        var nameGo = new GameObject("BossName", typeof(RectTransform), typeof(Text), typeof(Shadow));
        nameGo.transform.SetParent(bar.transform, false);
        var nameRt = nameGo.GetComponent<RectTransform>();
        nameRt.anchorMin = nameRt.anchorMax = new Vector2(0f, 1f);
        nameRt.pivot = new Vector2(0f, 0f);
        nameRt.anchoredPosition = new Vector2(0f, 6f);
        nameRt.sizeDelta = new Vector2(600f, 40f);
        var text = nameGo.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 28;
        text.alignment = TextAnchor.LowerLeft;
        text.color = new Color(0.92f, 0.9f, 0.85f);
        text.text = boss.bossName;

        var hud = canvasGo.AddComponent<BossHUD>();
        hud.boss = boss;
        hud.root = bar;
        hud.fill = fill;
        hud.trail = trail;
        hud.nameText = text;

        bar.SetActive(false); // 전투가 시작되면 켜짐
    }

    static RectTransform MakeFill(Transform parent, string name, Color color)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        Stretch(rt, 3f);
        rt.pivot = new Vector2(0f, 0.5f);
        go.GetComponent<Image>().color = color;
        return rt;
    }

    static void Stretch(RectTransform rt, float inset)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(inset, inset);
        rt.offsetMax = new Vector2(-inset, -inset);
    }

    static SpriteRenderer MakeFx(Transform parent, string name, Sprite sprite)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.enabled = false;
        return sr;
    }

    // ───────────────────────── Sprites ─────────────────────────

    internal static Sprite EnsureSprite(string path, int w, int h, Action<Texture2D> draw)
    {
        if (!File.Exists(path))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(new Color32[w * h]);
            draw(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }
        return ConfigureSprite(path);
    }

    static Sprite ConfigureSprite(string path)
    {
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PPU;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        var s = new TextureImporterSettings();
        imp.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Center;
        s.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(s);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    /// <summary>boss.png의 실루엣을 1픽셀 두껍게 한 흰색 그림 → 보스 뒤에 깔아서 테두리로 쓴다.</summary>
    static Sprite BuildOutlineSprite()
    {
        string src = BossArtDir + "/boss.png";
        string dst = BossArtDir + "/boss_outline.png";

        var srcTex = new Texture2D(2, 2);
        srcTex.LoadImage(File.ReadAllBytes(src));
        int w = srcTex.width, h = srcTex.height;
        var px = srcTex.GetPixels32();

        // 가로세로 2픽셀 큰 캔버스 (가운데 정렬이라 위치가 맞는다)
        int ow = w + 2, oh = h + 2;
        var outTex = new Texture2D(ow, oh, TextureFormat.RGBA32, false);
        var outPx = new Color32[ow * oh];
        var white = new Color32(255, 255, 255, 255);
        for (int y = 0; y < oh; y++)
            for (int x = 0; x < ow; x++)
            {
                bool filled = false;
                for (int dy = -1; dy <= 1 && !filled; dy++)
                    for (int dx = -1; dx <= 1 && !filled; dx++)
                    {
                        int sx = x - 1 + dx, sy = y - 1 + dy;
                        if (sx < 0 || sy < 0 || sx >= w || sy >= h) continue;
                        if (px[sy * w + sx].a > 20) filled = true;
                    }
                if (filled) outPx[y * ow + x] = white;
            }
        outTex.SetPixels32(outPx);
        outTex.Apply();
        File.WriteAllBytes(dst, outTex.EncodeToPNG());
        UnityEngine.Object.DestroyImmediate(srcTex);
        UnityEngine.Object.DestroyImmediate(outTex);
        AssetDatabase.ImportAsset(dst, ImportAssetOptions.ForceSynchronousImport);
        return ConfigureSprite(dst);
    }

    internal static void Rect(Texture2D t, int x0, int y0, int x1, int y1, Color c)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                if (x >= 0 && y >= 0 && x < t.width && y < t.height) t.SetPixel(x, y, c);
    }

    internal static void Disc(Texture2D t, float cx, float cy, float r, Color c)
    {
        for (int y = 0; y < t.height; y++)
            for (int x = 0; x < t.width; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) t.SetPixel(x, y, c);
            }
    }

    static void Arc(Texture2D t, float cx, float cy, float rIn, float rOut, float halfAngle)
    {
        for (int y = 0; y < t.height; y++)
            for (int x = 0; x < t.width; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                if (r < rIn || r > rOut) continue;
                float ang = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                if (ang <= halfAngle) t.SetPixel(x, y, Color.white);
            }
    }

    // 임시 보스: 망토 두른 어두운 기사, 오른쪽을 바라봄
    static void DrawBoss(Texture2D t)
    {
        var outline = new Color32(0x12, 0x0c, 0x14, 255);
        var armor = new Color32(0x4a, 0x44, 0x58, 255);
        var armorLight = new Color32(0x7a, 0x72, 0x90, 255);
        var cape = new Color32(0x6b, 0x1a, 0x24, 255);
        var blade = new Color32(0xc8, 0xcc, 0xd8, 255);
        var eye = new Color32(0xff, 0x30, 0x30, 255);

        Rect(t, 2, 2, 8, 15, outline);       // 망토
        Rect(t, 3, 3, 7, 14, cape);
        Disc(t, 12f, 9.5f, 8.5f, outline);   // 몸통
        Disc(t, 12f, 9.5f, 7.3f, armor);
        Rect(t, 9, 8, 15, 9, armorLight);    // 갑옷 줄
        Disc(t, 13f, 17.5f, 5.2f, outline);  // 투구
        Disc(t, 13f, 17.5f, 4.1f, armorLight);
        Rect(t, 14, 17, 17, 17, outline);    // 바이저
        Rect(t, 15, 17, 16, 17, eye);        // 눈
        Rect(t, 20, 3, 22, 18, outline);     // 대검
        Rect(t, 21, 5, 21, 17, blade);
        Rect(t, 19, 5, 23, 5, outline);      // 손잡이 가드
    }

    static void DrawDagger(Texture2D t)
    {
        var dark = new Color32(0x55, 0x55, 0x55, 255);
        Rect(t, 0, 1, 3, 3, dark);            // 손잡이
        Rect(t, 4, 0, 4, 4, Color.white);     // 가드
        Rect(t, 5, 1, 10, 3, Color.white);    // 날
        Rect(t, 11, 2, 11, 2, Color.white);   // 끝
    }

    static void DrawSpike(Texture2D t)
    {
        var light = new Color(1f, 1f, 1f);
        var shade = new Color(0.65f, 0.65f, 0.65f);
        Spike(t, 3.5f, 3f, 8, light, shade);
        Spike(t, 10.5f, 3f, 9, light, shade);
        Spike(t, 7f, 3.5f, 13, light, shade);
    }

    static void Spike(Texture2D t, float cx, float halfW, int height, Color light, Color shade)
    {
        for (int y = 0; y < height; y++)
        {
            float hw = halfW * (1f - (float)y / height);
            for (int x = 0; x < t.width; x++)
            {
                float dx = x + 0.5f - cx;
                if (Mathf.Abs(dx) <= hw) t.SetPixel(x, y, dx < 0f ? shade : light);
            }
        }
    }

    static void DrawFlash(Texture2D t)
    {
        Rect(t, 4, 0, 4, 8, Color.white);
        Rect(t, 0, 4, 8, 4, Color.white);
        Rect(t, 3, 3, 5, 5, Color.white);
    }
}
