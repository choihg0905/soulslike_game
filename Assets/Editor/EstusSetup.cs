using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Soulslike > Add Estus UI
///   현재 씬 왼쪽 아래에 에스트 UI(아이콘 + 남은 횟수)를 만든다. 다른 오브젝트는 건드리지 않는다.
///   임시 아이콘은 Assets/4_resourse/ui/estus.png 에 만들어지며, 이미 있으면 덮어쓰지 않는다.
/// </summary>
public static class EstusSetup
{
    const string UiArtDir = "Assets/4_resourse/ui";

    [MenuItem("Tools/Soulslike/Add Estus UI")]
    public static void AddEstusUI()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("에스트 UI 추가", "플레이 모드를 끄고 실행해 주세요.", "확인");
            return;
        }

        var old = GameObject.Find("EstusHUD");
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("에스트 UI 추가", "씬에 이미 EstusHUD가 있습니다. 지우고 새로 만들까요?", "새로 만들기", "취소"))
                return;
            Object.DestroyImmediate(old);
        }

        Directory.CreateDirectory(UiArtDir);
        Sprite flaskSpr = BossSetup.EnsureSprite(UiArtDir + "/estus.png", 12, 16, DrawFlask);

        // ── 캔버스 ──
        var canvasGo = new GameObject("EstusHUD", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        // ── 묶음 (왼쪽 아래) ──
        var group = new GameObject("Estus", typeof(RectTransform));
        group.transform.SetParent(canvasGo.transform, false);
        var groupRt = group.GetComponent<RectTransform>();
        groupRt.anchorMin = groupRt.anchorMax = Vector2.zero;
        groupRt.pivot = Vector2.zero;
        groupRt.anchoredPosition = new Vector2(50f, 50f);
        groupRt.sizeDelta = new Vector2(130f, 110f);

        // 아이콘
        var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGo.transform.SetParent(group.transform, false);
        var iconRt = iconGo.GetComponent<RectTransform>();
        iconRt.anchorMin = iconRt.anchorMax = Vector2.zero;
        iconRt.pivot = new Vector2(0.5f, 0.5f);
        iconRt.anchoredPosition = new Vector2(45f, 55f);
        iconRt.sizeDelta = new Vector2(80f, 100f);
        var icon = iconGo.GetComponent<Image>();
        icon.sprite = flaskSpr;
        icon.preserveAspect = true;

        // 남은 횟수 (아이콘 오른쪽 아래)
        var countGo = new GameObject("Count", typeof(RectTransform), typeof(Text), typeof(Shadow));
        countGo.transform.SetParent(group.transform, false);
        var countRt = countGo.GetComponent<RectTransform>();
        countRt.anchorMin = countRt.anchorMax = Vector2.zero;
        countRt.pivot = Vector2.zero;
        countRt.anchoredPosition = new Vector2(78f, 0f);
        countRt.sizeDelta = new Vector2(60f, 50f);
        var text = countGo.GetComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 40;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.LowerLeft;
        text.color = Color.white;
        text.text = "3";

        var hud = canvasGo.AddComponent<EstusHUD>();
        hud.stats = Object.FindFirstObjectByType<PlayerStats>();
        hud.icon = icon;
        hud.countText = text;

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = canvasGo;
        Debug.Log("[EstusSetup] 에스트 UI 추가 완료 (R키로 사용)");
    }

    // 임시 에스트 병: 주황색 액체가 든 둥근 병
    static void DrawFlask(Texture2D t)
    {
        var outline = new Color32(0x1a, 0x12, 0x10, 255);
        var cork = new Color32(0x8a, 0x5a, 0x32, 255);
        var glass = new Color32(0xb8, 0xc8, 0xd0, 255);
        var liquid = new Color32(0xf0, 0x90, 0x2a, 255);
        var shine = new Color32(0xff, 0xd8, 0x80, 255);

        BossSetup.Rect(t, 3, 12, 8, 15, outline);   // 코르크 테두리
        BossSetup.Rect(t, 4, 13, 7, 14, cork);
        BossSetup.Rect(t, 4, 9, 7, 12, outline);    // 병목
        BossSetup.Rect(t, 5, 10, 6, 12, glass);
        BossSetup.Disc(t, 6f, 5f, 5.6f, outline);   // 몸통
        BossSetup.Disc(t, 6f, 5f, 4.5f, liquid);
        BossSetup.Rect(t, 3, 5, 4, 7, shine);       // 반사광
    }
}
