using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Soulslike > Add Estus Frame
///   지금 에스트 아이콘 / 숫자 위치에 맞춰 흰 테두리 박스를 씌운다. (이미 맞춰둔 위치/크기는 그대로)
///   아이콘이나 숫자를 옮긴 뒤 다시 누르면 테두리를 새 위치에 맞게 다시 만든다.
///
/// Tools > Soulslike > Add Game Over Screen
///   죽었을 때 나오는 GAME OVER / PRESS 'R' 화면을 만든다.
///
/// Tools > Soulslike > Add Game Clear Screen
///   보스를 쓰러뜨리면 나오는 GAME CLEAR / PRESS 'R' 화면을 만든다. (R = 처음부터 다시)
/// </summary>
public static class UIExtrasSetup
{
    const string UiArtDir = "Assets/4_resourse/ui";

    // ───────────────────────── 에스트 테두리 ─────────────────────────

    [MenuItem("Tools/Soulslike/Add Estus Frame")]
    public static void AddEstusFrame()
    {
        if (!CheckNotPlaying()) return;

        var hud = Object.FindFirstObjectByType<EstusHUD>();
        if (hud == null || hud.icon == null)
        {
            EditorUtility.DisplayDialog("에스트 테두리", "씬에 에스트 UI가 없습니다. 먼저 Tools > Soulslike > Add Estus UI를 실행하세요.", "확인");
            return;
        }

        var group = hud.icon.rectTransform.parent as RectTransform;
        if (group == null) return;

        var old = group.Find("Frame");
        if (old != null) Object.DestroyImmediate(old.gameObject);

        // 아이콘 + 숫자를 감싸는 영역 계산 (group 기준 좌표)
        Vector2 min = new Vector2(float.MaxValue, float.MaxValue);
        Vector2 max = new Vector2(float.MinValue, float.MinValue);
        Encapsulate(group, hud.icon.rectTransform, ref min, ref max);
        if (hud.countText != null) Encapsulate(group, hud.countText.rectTransform, ref min, ref max);
        const float pad = 12f;
        min -= new Vector2(pad, pad);
        max += new Vector2(pad, pad);

        var frameGo = new GameObject("Frame", typeof(RectTransform));
        frameGo.transform.SetParent(group, false);
        frameGo.transform.SetAsFirstSibling(); // 아이콘 / 숫자 뒤에 그려지게
        var frameRt = frameGo.GetComponent<RectTransform>();
        frameRt.anchorMin = frameRt.anchorMax = new Vector2(0.5f, 0.5f);
        frameRt.pivot = new Vector2(0.5f, 0.5f);
        frameRt.sizeDelta = max - min;
        frameRt.localPosition = (Vector3)((min + max) * 0.5f);

        // 안쪽 반투명 배경
        var bg = new GameObject("Background", typeof(RectTransform), typeof(Image));
        bg.transform.SetParent(frameGo.transform, false);
        Stretch(bg.GetComponent<RectTransform>());
        var bgImg = bg.GetComponent<Image>();
        bgImg.color = new Color(0f, 0f, 0f, 0.45f);
        bgImg.raycastTarget = false;

        // 흰 테두리
        var border = new GameObject("Border", typeof(RectTransform), typeof(Image));
        border.transform.SetParent(frameGo.transform, false);
        Stretch(border.GetComponent<RectTransform>());
        var borderImg = border.GetComponent<Image>();
        borderImg.sprite = EnsureFrameSprite();
        borderImg.type = Image.Type.Sliced;
        borderImg.fillCenter = false;
        borderImg.pixelsPerUnitMultiplier = 2f; // 숫자가 작을수록 테두리가 두꺼워짐
        borderImg.color = Color.white;
        borderImg.raycastTarget = false;

        hud.frame = borderImg;
        EditorUtility.SetDirty(hud);
        SaveScene();
        Selection.activeGameObject = frameGo;
        Debug.Log("[UIExtrasSetup] 에스트 테두리 추가 완료");
    }

    static void Encapsulate(RectTransform space, RectTransform target, ref Vector2 min, ref Vector2 max)
    {
        var corners = new Vector3[4];
        target.GetWorldCorners(corners);
        foreach (var c in corners)
        {
            Vector2 p = space.InverseTransformPoint(c);
            min = Vector2.Min(min, p);
            max = Vector2.Max(max, p);
        }
    }

    /// <summary>모서리가 살짝 깎인 2픽셀 흰 테두리 (9-슬라이스).</summary>
    static Sprite EnsureFrameSprite()
    {
        Directory.CreateDirectory(UiArtDir);
        string path = UiArtDir + "/frame.png";
        BossSetup.EnsureSprite(path, 16, 16, t =>
        {
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    bool edge = x < 2 || y < 2 || x > 13 || y > 13;
                    bool corner = (x == 0 || x == 15) && (y == 0 || y == 15);
                    if (edge && !corner) t.SetPixel(x, y, Color.white);
                }
        });

        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.spriteBorder = new Vector4(4f, 4f, 4f, 4f);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    // ───────────────────────── 게임 오버 ─────────────────────────

    [MenuItem("Tools/Soulslike/Add Game Over Screen")]
    public static void AddGameOver()
    {
        if (!CheckNotPlaying()) return;

        var old = GameObject.Find("GameOverUI");
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("게임 오버 화면", "씬에 이미 GameOverUI가 있습니다. 지우고 새로 만들까요?", "새로 만들기", "취소"))
                return;
            Object.DestroyImmediate(old);
        }

        var canvasGo = new GameObject("GameOverUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10; // 다른 UI보다 위
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var screen = new GameObject("Screen", typeof(RectTransform), typeof(CanvasGroup));
        screen.transform.SetParent(canvasGo.transform, false);
        Stretch(screen.GetComponent<RectTransform>());
        var group = screen.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var dim = new GameObject("Dim", typeof(RectTransform), typeof(Image));
        dim.transform.SetParent(screen.transform, false);
        Stretch(dim.GetComponent<RectTransform>());
        dim.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.6f);

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var title = MakeText(screen.transform, "Title", "GAME OVER", font, 130, new Color(0.75f, 0.1f, 0.1f), new Vector2(0f, 40f), new Vector2(1400f, 180f));
        title.fontStyle = FontStyle.Bold;

        var press = MakeText(screen.transform, "PressR", "PRESS 'R'", font, 40, new Color(0.9f, 0.9f, 0.9f), new Vector2(0f, -90f), new Vector2(800f, 70f));

        var ui = canvasGo.AddComponent<GameOverUI>();
        ui.player = Object.FindFirstObjectByType<PlayerController>();
        ui.group = group;
        ui.pressText = press;

        SaveScene();
        Selection.activeGameObject = canvasGo;
        Debug.Log("[UIExtrasSetup] 게임 오버 화면 추가 완료");
    }

    // ───────────────────────── 게임 클리어 ─────────────────────────

    [MenuItem("Tools/Soulslike/Add Game Clear Screen")]
    public static void AddGameClear()
    {
        if (!CheckNotPlaying()) return;

        var old = GameObject.Find("GameClearUI");
        if (old != null)
        {
            if (!EditorUtility.DisplayDialog("게임 클리어 화면", "씬에 이미 GameClearUI가 있습니다. 지우고 새로 만들까요?", "새로 만들기", "취소"))
                return;
            Object.DestroyImmediate(old);
        }

        var canvasGo = new GameObject("GameClearUI", typeof(Canvas), typeof(CanvasScaler));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var screen = new GameObject("Screen", typeof(RectTransform), typeof(CanvasGroup));
        screen.transform.SetParent(canvasGo.transform, false);
        Stretch(screen.GetComponent<RectTransform>());
        var group = screen.GetComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var title = MakeText(screen.transform, "Title", "GAME CLEAR", font, 180, new Color(0.95f, 0.8f, 0.35f), new Vector2(0f, 60f), new Vector2(1600f, 240f));
        title.fontStyle = FontStyle.Bold;

        var press = MakeText(screen.transform, "PressR", "PRESS 'R' TO RESTART", font, 44, new Color(0.9f, 0.9f, 0.9f), new Vector2(0f, -110f), new Vector2(1000f, 80f));

        var ui = canvasGo.AddComponent<GameClearUI>();
        ui.boss = Object.FindFirstObjectByType<Boss>();
        ui.group = group;
        ui.pressText = press;
        ui.titleText = title;

        SaveScene();
        Selection.activeGameObject = canvasGo;
        Debug.Log("[UIExtrasSetup] 게임 클리어 화면 추가 완료");
    }

    static Text MakeText(Transform parent, string name, string content, Font font, int size, Color color, Vector2 pos, Vector2 boxSize)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = boxSize;
        var t = go.GetComponent<Text>();
        t.font = font;
        t.fontSize = size;
        t.alignment = TextAnchor.MiddleCenter;
        t.color = color;
        t.text = content;
        t.raycastTarget = false;
        return t;
    }

    // ───────────────────────── 공통 ─────────────────────────

    static bool CheckNotPlaying()
    {
        if (!EditorApplication.isPlaying) return true;
        EditorUtility.DisplayDialog("Soulslike", "플레이 모드를 끄고 실행해 주세요.", "확인");
        return false;
    }

    static void Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SaveScene()
    {
        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
    }
}
