using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Tools > Soulslike > Build Test Scene
/// 임시 도트 스프라이트(이미 있으면 덮어쓰지 않음)를 만들고, 플레이어 / 허수아비 / HUD / 아레나가 있는 테스트 씬을 구성한다.
/// 스프라이트는 Assets/4_resourse 의 PNG를 원하는 도트 그래픽으로 교체하면 된다.
/// </summary>
public static class SoulslikeSceneBuilder
{
    const string ArtDir = "Assets/4_resourse";
    const string PrefabDir = "Assets/3_prefeb";
    const int PPU = 16;

    [MenuItem("Tools/Soulslike/Build Test Scene")]
    public static void Build()
    {
        Directory.CreateDirectory(ArtDir);
        Directory.CreateDirectory(PrefabDir);

        // ── 스프라이트 ──
        Sprite playerSpr = EnsureSprite("player", 16, 16, DrawPlayer);
        Sprite dummySpr = EnsureSprite("scarecrow", 16, 24, DrawScarecrow);
        Sprite floorSpr = EnsureSprite("floor_tile", 16, 16, DrawFloor);
        Sprite slashSpr = EnsureSprite("fx_slash", 40, 40, t => Arc(t, 20, 20, 14, 19, 60));
        Sprite parrySpr = EnsureSprite("fx_parry", 32, 32, t => Arc(t, 16, 16, 12, 15, 80));
        Sprite ringSpr = EnsureSprite("fx_ring", 64, 64, t => Arc(t, 32, 32, 29.5f, 32, 180));

        // ── 이전에 만든 오브젝트 정리 (재실행 가능) ──
        foreach (var n in new[] { "Player", "Training Dummy", "Arena", "HUD" })
        {
            var old = GameObject.Find(n);
            if (old != null) UnityEngine.Object.DestroyImmediate(old);
        }

        // ── 아레나 ──
        var arena = new GameObject("Arena");
        var floor = new GameObject("Floor");
        floor.transform.SetParent(arena.transform);
        var floorSr = floor.AddComponent<SpriteRenderer>();
        floorSr.sprite = floorSpr;
        floorSr.drawMode = SpriteDrawMode.Tiled;
        floorSr.size = new Vector2(28f, 16f);
        floorSr.sortingOrder = -32000;

        AddWall(arena.transform, "Wall_Top", new Vector2(0f, 8.5f), new Vector2(30f, 1f));
        AddWall(arena.transform, "Wall_Bottom", new Vector2(0f, -8.5f), new Vector2(30f, 1f));
        AddWall(arena.transform, "Wall_Left", new Vector2(-14.5f, 0f), new Vector2(1f, 18f));
        AddWall(arena.transform, "Wall_Right", new Vector2(14.5f, 0f), new Vector2(1f, 18f));

        // ── 플레이어 ──
        var player = new GameObject("Player");
        player.transform.position = new Vector3(-4f, 0f, 0f);
        var pSr = player.AddComponent<SpriteRenderer>();
        pSr.sprite = playerSpr;
        var rb = player.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        var col = player.AddComponent<CircleCollider2D>();
        col.radius = 0.4f;
        player.AddComponent<PlayerStats>();

        var slash = MakeFx(player.transform, "SlashFX", slashSpr);
        var parry = MakeFx(player.transform, "ParryFX", parrySpr);

        var pc = player.AddComponent<PlayerController>();
        pc.bodyRenderer = pSr;
        pc.slashFx = slash;
        pc.parryFx = parry;

        var pSort = player.AddComponent<YSort>();
        pSort.target = pSr;
        pSort.attached = new[] { slash, parry };

        // ── 허수아비 ──
        var dummy = new GameObject("Training Dummy");
        dummy.transform.position = new Vector3(3f, 0f, 0f);
        var drb = dummy.AddComponent<Rigidbody2D>();
        drb.bodyType = RigidbodyType2D.Kinematic;
        var dcol = dummy.AddComponent<CircleCollider2D>();
        dcol.radius = 0.4f;
        dcol.offset = new Vector2(0f, -0.4f);

        var visual = new GameObject("Visual");
        visual.transform.SetParent(dummy.transform, false);
        var dSr = visual.AddComponent<SpriteRenderer>();
        dSr.sprite = dummySpr;
        var ring = MakeFx(dummy.transform, "AttackRing", ringSpr);

        var td = dummy.AddComponent<TrainingDummy>();
        td.visual = dSr;
        td.ringFx = ring;

        var dSort = dummy.AddComponent<YSort>();
        dSort.target = dSr;
        dSort.yOffset = -0.6f;
        dSort.attached = new[] { ring };

        // ── 카메라 ──
        var camObj = Camera.main != null ? Camera.main.gameObject : new GameObject("Main Camera", typeof(Camera)) { tag = "MainCamera" };
        var cam = camObj.GetComponent<Camera>();
        cam.orthographic = true;
        cam.backgroundColor = new Color(0.05f, 0.05f, 0.08f);

        if (camObj.GetComponent<PixelPerfectCamera>() == null)
        {
            var ppc = camObj.AddComponent<PixelPerfectCamera>();
            ppc.assetsPPU = PPU;
            ppc.refResolutionX = 320;
            ppc.refResolutionY = 180;
        }

        var follow = camObj.GetComponent<CameraFollow>();
        if (follow == null) follow = camObj.AddComponent<CameraFollow>();
        follow.target = player.transform;
        camObj.transform.position = new Vector3(player.transform.position.x, player.transform.position.y, -10f);

        // ── HUD ──
        BuildHud(pc.GetComponent<PlayerStats>());

        // ── 프리팹 저장 ──
        PrefabUtility.SaveAsPrefabAssetAndConnect(player, PrefabDir + "/Player.prefab", InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(dummy, PrefabDir + "/Training Dummy.prefab", InteractionMode.AutomatedAction);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[SoulslikeSceneBuilder] 테스트 씬 구성 완료");
    }

    // ───────────────────────── Scene helpers ─────────────────────────

    static void AddWall(Transform parent, string name, Vector2 pos, Vector2 size)
    {
        var w = new GameObject(name);
        w.transform.SetParent(parent);
        w.transform.position = pos;
        w.AddComponent<BoxCollider2D>().size = size;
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

    static void BuildHud(PlayerStats stats)
    {
        var canvasGo = new GameObject("HUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var hud = canvasGo.AddComponent<PlayerHUD>();
        hud.stats = stats;
        hud.healthFill = MakeBar(canvasGo.transform, "HealthBar", new Vector2(40f, -40f), new Vector2(480f, 30f), new Color(0.8f, 0.15f, 0.15f));
        hud.staminaFill = MakeBar(canvasGo.transform, "StaminaBar", new Vector2(40f, -80f), new Vector2(340f, 20f), new Color(0.25f, 0.75f, 0.3f));
    }

    static RectTransform MakeBar(Transform parent, string name, Vector2 anchoredPos, Vector2 size, Color fillColor)
    {
        var bg = new GameObject(name, typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(parent, false);
        var bgRt = bg.GetComponent<RectTransform>();
        bgRt.anchorMin = bgRt.anchorMax = new Vector2(0f, 1f);
        bgRt.pivot = new Vector2(0f, 1f);
        bgRt.anchoredPosition = anchoredPos;
        bgRt.sizeDelta = size;
        bg.GetComponent<Image>().color = new Color(0.08f, 0.08f, 0.08f, 0.85f);

        var fill = new GameObject("Fill", typeof(RectTransform), typeof(Image));
        fill.transform.SetParent(bg.transform, false);
        var rt = fill.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0f, 0.5f);
        rt.offsetMin = new Vector2(3f, 3f);
        rt.offsetMax = new Vector2(-3f, -3f);
        fill.GetComponent<Image>().color = fillColor;
        return rt;
    }

    // ───────────────────────── Sprite generation ─────────────────────────

    static Sprite EnsureSprite(string name, int w, int h, Action<Texture2D> draw)
    {
        string path = $"{ArtDir}/{name}.png";
        if (!File.Exists(path))
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var clear = new Color32[w * h];
            tex.SetPixels32(clear);
            draw(tex);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        }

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

    static void Rect(Texture2D t, int x0, int y0, int x1, int y1, Color c)
    {
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
                t.SetPixel(x, y, c);
    }

    static void Disc(Texture2D t, float cx, float cy, float r, Color c)
    {
        for (int y = 0; y < t.height; y++)
            for (int x = 0; x < t.width; x++)
            {
                float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                if (dx * dx + dy * dy <= r * r) t.SetPixel(x, y, c);
            }
    }

    /// <summary>+x 방향을 향하는 호(arc). halfAngle=180이면 완전한 고리.</summary>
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

    static void DrawPlayer(Texture2D t)
    {
        var outline = new Color32(0x14, 0x1c, 0x33, 255);
        var body = new Color32(0x3a, 0x6e, 0xa5, 255);
        var helm = new Color32(0xb8, 0xc4, 0xd6, 255);
        Disc(t, 8f, 8f, 7.6f, outline);
        Disc(t, 8f, 8f, 6.4f, body);
        Disc(t, 8f, 8f, 3.8f, helm);
        Rect(t, 10, 8, 11, 8, outline);   // 바이저 (오른쪽이 정면)
        Rect(t, 10, 6, 11, 6, outline);
    }

    static void DrawScarecrow(Texture2D t)
    {
        var wood = new Color32(0x6b, 0x4a, 0x2b, 255);
        var sack = new Color32(0xc9, 0xa9, 0x6b, 255);
        var straw = new Color32(0xe8, 0xd2, 0x7a, 255);
        var dark = new Color32(0x22, 0x18, 0x10, 255);
        var hat = new Color32(0x4a, 0x2e, 0x5a, 255);

        Rect(t, 7, 0, 8, 20, wood);          // 기둥
        Rect(t, 5, 0, 10, 1, wood);          // 받침
        Rect(t, 0, 12, 15, 13, wood);        // 팔
        Rect(t, 0, 11, 1, 11, straw);        // 손(짚)
        Rect(t, 14, 11, 15, 11, straw);
        Rect(t, 4, 5, 11, 12, sack);         // 몸통 (자루)
        Rect(t, 4, 5, 11, 5, dark);
        Disc(t, 8f, 17f, 4f, straw);         // 머리
        Rect(t, 6, 17, 6, 18, dark);         // 눈
        Rect(t, 9, 17, 9, 18, dark);
        Rect(t, 6, 15, 9, 15, dark);         // 입
        Rect(t, 3, 21, 12, 21, hat);         // 모자 챙
        Rect(t, 5, 22, 10, 23, hat);         // 모자 윗부분
    }

    static void DrawFloor(Texture2D t)
    {
        var baseC = new Color32(0x2b, 0x2d, 0x3a, 255);
        var light = new Color32(0x34, 0x37, 0x4a, 255);
        var edge = new Color32(0x23, 0x25, 0x2f, 255);
        for (int y = 0; y < t.height; y++)
            for (int x = 0; x < t.width; x++)
            {
                Color32 c = baseC;
                if ((x * 7 + y * 13) % 11 == 0) c = light;
                if (x == 0 || y == 0) c = edge;
                t.SetPixel(x, y, c);
            }
    }
}
