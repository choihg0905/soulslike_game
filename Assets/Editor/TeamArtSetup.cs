using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Tools > Soulslike > Apply Team Art
///   팀원 그림(Assets/PlayerAssets, BossAssets, GameAssets)을 현재 씬에 한 번에 적용한다.
///   - 플레이어 / 보스: 4방향 애니메이션 (PlayerVisual / BossVisual), 그림 크기에 맞게 콜라이더 / 위치 보정
///   - 보스 단검 / 가시: 새 그림
///   - 아레나: 모래 원형 아레나 + 원형 벽 (예전 사각 아레나는 꺼짐)
///   - 카메라: 새 그림 기준(32픽셀 = 1칸)으로 픽셀 퍼펙트 설정
///   - 에스트 아이콘: 빨간 물약
///   게임 로직과 인스펙터 수치는 건드리지 않는다. 여러 번 눌러도 된다.
/// </summary>
public static class TeamArtSetup
{
    const string PlayerRoot = "Assets/PlayerAssets";
    const string BossRoot = "Assets/BossAssets";
    const string GameRoot = "Assets/GameAssets";
    const float PPU = 32f;
    static readonly Vector2 PlayerFeetPivot = new Vector2(0.5f, 10f / 48f);
    static readonly Vector2 BossFeetPivot = new Vector2(0.5f, 63f / 192f);
    static readonly string[] Dirs = { "down", "left", "right", "up" };

    // 모래 아레나 그림 확대 배율. 1이면 그림 원래 크기(바닥 지름 약 8칸), 2면 예전 아레나와 비슷한 크기
    const float ArenaScale = 2f;

    [MenuItem("Tools/Soulslike/Apply Team Art")]
    public static void Apply()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("팀원 그림 적용", "플레이 모드를 끄고 실행해 주세요.", "확인");
            return;
        }
        if (!AssetDatabase.IsValidFolder(PlayerRoot) || !AssetDatabase.IsValidFolder(BossRoot) || !AssetDatabase.IsValidFolder(GameRoot))
        {
            EditorUtility.DisplayDialog("팀원 그림 적용",
                "Assets 안에 PlayerAssets / BossAssets / GameAssets 폴더가 없습니다.\n팀원 그림 폴더를 먼저 넣어 주세요.", "확인");
            return;
        }

        var pc = UnityEngine.Object.FindFirstObjectByType<PlayerController>();
        var boss = UnityEngine.Object.FindFirstObjectByType<Boss>();
        if (pc == null)
        {
            EditorUtility.DisplayDialog("팀원 그림 적용", "씬에 플레이어가 없습니다. Assets/2_Scenes/SampleScene을 열고 실행하세요.", "확인");
            return;
        }
        if (boss == null)
        {
            EditorUtility.DisplayDialog("팀원 그림 적용", "씬에 보스가 없습니다. 먼저 Tools > Soulslike > Add Boss To Scene을 실행하세요.", "확인");
            return;
        }

        var log = new List<string>();
        ApplyPlayer(pc, log);
        ApplyBoss(boss, log);
        ApplyArena(log);
        ApplyCamera(log);
        ApplyEstus(log);

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Debug.Log("[TeamArtSetup] 팀원 그림 적용 완료\n- " + string.Join("\n- ", log));
        EditorUtility.DisplayDialog("팀원 그림 적용", "적용 완료!\n\n- " + string.Join("\n- ", log), "확인");
    }

    // ───────────────────────── 플레이어 ─────────────────────────

    static void ApplyPlayer(PlayerController pc, List<string> log)
    {
        var go = pc.gameObject;

        // 그림 발밑이 콜라이더 아래쪽에 오도록 자식 Body에 그린다 (원래 몸 그림은 끔)
        var bodyT = go.transform.Find("Body");
        SpriteRenderer body;
        if (bodyT == null)
        {
            var b = new GameObject("Body");
            b.transform.SetParent(go.transform, false);
            body = b.AddComponent<SpriteRenderer>();
        }
        else
        {
            body = bodyT.GetComponent<SpriteRenderer>();
            if (body == null) body = bodyT.gameObject.AddComponent<SpriteRenderer>();
        }
        body.transform.localPosition = new Vector3(0f, -0.2f, 0f);

        var rootSr = go.GetComponent<SpriteRenderer>();
        if (rootSr != null && rootSr != body) rootSr.enabled = false;
        pc.bodyRenderer = body;

        // 흰 베기 이펙트는 시인성을 위해 그대로 유지 (꺼져 있으면 다시 켬)
        var slashT = go.transform.Find("SlashFX");
        if (slashT != null)
        {
            slashT.gameObject.SetActive(true);
            if (pc.slashFx == null) pc.slashFx = slashT.GetComponent<SpriteRenderer>();
        }

        var col = go.GetComponent<CircleCollider2D>();
        if (col != null) col.radius = 0.25f;

        var ys = go.GetComponent<YSort>();
        if (ys != null)
        {
            ys.target = body;
            ys.yOffset = -0.2f;
        }

        var pv = go.GetComponent<PlayerVisual>();
        if (pv == null) pv = go.AddComponent<PlayerVisual>();
        pv.player = pc;
        pv.body = body;
        pv.idle = LoadSingle(d => $"{PlayerRoot}/Idle/player_idle_{d}.png", PlayerFeetPivot);
        pv.attack = LoadSeq((d, i) => $"{PlayerRoot}/Attack/player_attack_{d}_{i}.png", PlayerFeetPivot);
        pv.parry = LoadSeq((d, i) => $"{PlayerRoot}/Parry/player_parry_{d}_{i}.png", PlayerFeetPivot);

        var first = pv.idle.Frame(Vector2.down, 0f, 0f, false);
        if (first != null) body.sprite = first;

        EditorUtility.SetDirty(pc);
        EditorUtility.SetDirty(pv);
        log.Add("플레이어: 4방향 Idle / Attack / Parry 연결");
    }

    // ───────────────────────── 보스 ─────────────────────────

    static void ApplyBoss(Boss boss, List<string> log)
    {
        if (boss.body == null)
        {
            log.Add("보스: Body가 없어 건너뜀 (Add Boss To Scene을 다시 실행하세요)");
            return;
        }

        var bv = boss.GetComponent<BossVisual>();
        if (bv == null) bv = boss.gameObject.AddComponent<BossVisual>();
        bv.boss = boss;
        bv.body = boss.body;

        Func<string, string, DirectionalFrames> seq = (folder, key) =>
            LoadSeq((d, i) => $"{BossRoot}/{folder}/boss_{key}_{d}_{i}.png", BossFeetPivot);

        bv.idle = seq("Idle", "idle");
        bv.meleeWindup = seq("Melee", "melee_windup");
        bv.meleeCast = seq("Melee", "melee_cast");
        bv.comboWindup = seq("Combo3", "combo3_windup");
        bv.comboCast = seq("Combo3", "combo3_cast");
        bv.throwWindup = seq("DaggerThrow", "daggerthrow_windup");
        bv.throwCast = seq("DaggerThrow", "daggerthrow_cast");
        bv.radialWindup = seq("DaggerRadial", "daggerradial_windup");
        bv.radialCast = seq("DaggerRadial", "daggerradial_cast");
        bv.spikeWindup = seq("SpikeFloor", "spikefloor_windup");
        bv.spikeCast = seq("SpikeFloor", "spikefloor_cast");
        bv.dashWindup = seq("Dash", "dash_windup");
        bv.dashCast = seq("Dash", "dash_cast");

        // 그림 크기에 맞춘 위치 보정 (발밑이 콜라이더 아래쪽)
        boss.bodyOffset = new Vector2(0f, -0.35f);
        boss.body.transform.localScale = Vector3.one;
        boss.sortYOffset = -0.35f;
        boss.eyeOffset = new Vector2(0f, 1.1f);

        var first = bv.idle.Frame(Vector2.down, 0f, 0f, false);
        if (first != null) boss.body.sprite = first;

        // 단검: 새 그림은 색이 있어서 노랑/빨강을 살짝만 입힘
        var dagger = LoadSprite($"{GameRoot}/Projectiles/dagger_boss.png", Center);
        if (dagger != null)
        {
            boss.daggerSprite = dagger;
            boss.daggerTintStrength = 0.6f;
            boss.daggerRadius = 0.25f;
        }

        // 가시: 경고 표시 → 솟아오름 애니메이션 (그림이 커져서 판정 / 간격도 맞춤)
        boss.spikeWarningFrames = LoadNumbered(i => $"{GameRoot}/Effects/spike_warning_{i}.png", Center);
        boss.spikeRiseFrames = LoadNumbered(i => $"{GameRoot}/Effects/spike_rise_{i}.png", Center);
        if (boss.spikeRiseFrames.Length > 0)
        {
            boss.spikes.radius = 0.55f;
            boss.spikes.spacing = 1.1f;
        }

        EditorUtility.SetDirty(boss);
        EditorUtility.SetDirty(bv);
        log.Add("보스: 4방향 Idle + 패턴 6종 애니메이션, 단검 / 가시 그림 연결");
    }

    // ───────────────────────── 아레나 ─────────────────────────

    static void ApplyArena(List<string> log)
    {
        var sand = LoadSprite($"{GameRoot}/Field/arena_sand.png", Center);
        if (sand == null)
        {
            log.Add("아레나: arena_sand.png가 없어 건너뜀");
            return;
        }
        LoadSprite($"{GameRoot}/Field/arena_underground.png", Center); // 나중에 바꿔 쓸 수 있게 임포트만

        var oldRect = GameObject.Find("Arena");
        if (oldRect != null) oldRect.SetActive(false);

        var existing = GameObject.Find("ArenaSand");
        if (existing != null) UnityEngine.Object.DestroyImmediate(existing);

        var go = new GameObject("ArenaSand");
        go.transform.position = Vector3.zero;
        go.transform.localScale = Vector3.one * ArenaScale;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sand;
        sr.sortingOrder = -32000;

        var bounds = go.AddComponent<ArenaBounds>(); // EdgeCollider2D 자동 추가
        bounds.localRadius = 3.9f;
        bounds.BuildWall();

        log.Add($"아레나: 모래 원형 (배율 {ArenaScale}, 바닥 반지름 약 {3.9f * ArenaScale:0.#}칸) + 원형 벽, 예전 사각 아레나는 꺼둠");
    }

    // ───────────────────────── 카메라 ─────────────────────────

    static void ApplyCamera(List<string> log)
    {
        var cam = Camera.main;
        if (cam == null) return;

        var ppc = cam.GetComponent<PixelPerfectCamera>();
        if (ppc != null)
        {
            ppc.assetsPPU = (int)PPU;
            ppc.refResolutionX = 480;
            ppc.refResolutionY = 270;
            EditorUtility.SetDirty(ppc);
        }
        cam.orthographicSize = 270f / 2f / PPU;

        var follow = cam.GetComponent<CameraFollow>();
        if (follow != null)
        {
            float half = 5f * ArenaScale; // 아레나 그림 크기 (320px / 32 = 10칸)의 절반
            follow.useBounds = true;
            follow.boundsMin = new Vector2(-half, -half);
            follow.boundsMax = new Vector2(half, half);
            EditorUtility.SetDirty(follow);
        }
        log.Add("카메라: 32픽셀 = 1칸, 480x270 기준 (1920x1080에서 4배 선명하게)");
    }

    // ───────────────────────── 에스트 ─────────────────────────

    static void ApplyEstus(List<string> log)
    {
        var hud = UnityEngine.Object.FindFirstObjectByType<EstusHUD>();
        var potion = LoadSprite($"{GameRoot}/Items/potion_red.png", Center);
        LoadSprite($"{GameRoot}/Items/potion_blue.png", Center);
        LoadSprite($"{GameRoot}/Items/potion_green.png", Center);
        if (hud == null || hud.icon == null || potion == null) return;
        hud.icon.sprite = potion;
        hud.icon.preserveAspect = true;
        EditorUtility.SetDirty(hud.icon);
        log.Add("에스트: 빨간 물약 아이콘");
    }

    // ───────────────────────── 그림 불러오기 ─────────────────────────

    static readonly Vector2 Center = new Vector2(0.5f, 0.5f);

    static DirectionalFrames LoadSingle(Func<string, string> pathOf, Vector2 pivot)
    {
        var f = new DirectionalFrames();
        var arrays = new Sprite[4][];
        for (int k = 0; k < 4; k++)
        {
            var s = LoadSprite(pathOf(Dirs[k]), pivot);
            arrays[k] = s != null ? new[] { s } : new Sprite[0];
        }
        f.down = arrays[0]; f.left = arrays[1]; f.right = arrays[2]; f.up = arrays[3];
        return f;
    }

    static DirectionalFrames LoadSeq(Func<string, int, string> pathOf, Vector2 pivot)
    {
        var f = new DirectionalFrames();
        var arrays = new Sprite[4][];
        for (int k = 0; k < 4; k++)
        {
            string d = Dirs[k];
            arrays[k] = LoadNumbered(i => pathOf(d, i), pivot);
        }
        f.down = arrays[0]; f.left = arrays[1]; f.right = arrays[2]; f.up = arrays[3];
        return f;
    }

    static Sprite[] LoadNumbered(Func<int, string> pathOf, Vector2 pivot)
    {
        var list = new List<Sprite>();
        for (int i = 0; i < 64; i++)
        {
            string p = pathOf(i);
            if (!File.Exists(p)) break;
            var s = LoadSprite(p, pivot);
            if (s != null) list.Add(s);
        }
        return list.ToArray();
    }

    /// <summary>스프라이트로 설정돼 있지 않으면 팀원 PixelArtImporter와 같은 설정으로 맞춘 뒤 불러온다.</summary>
    static Sprite LoadSprite(string path, Vector2 pivot)
    {
        if (!File.Exists(path)) return null;
        var imp = AssetImporter.GetAtPath(path) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || Mathf.Abs(imp.spritePixelsPerUnit - PPU) > 0.01f))
        {
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PPU;
            imp.filterMode = FilterMode.Point;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            var s = new TextureImporterSettings();
            imp.ReadTextureSettings(s);
            s.spriteMeshType = SpriteMeshType.FullRect;
            bool center = pivot == Center;
            s.spriteAlignment = center ? (int)SpriteAlignment.Center : (int)SpriteAlignment.Custom;
            s.spritePivot = pivot;
            imp.SetTextureSettings(s);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
