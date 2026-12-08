using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Soulslike > Add Start Screen
///   게임 시작 화면(제목 + GAME START 버튼)을 만들고, 플레이어를 아레나 아래쪽(6시), 보스를 아레나 가운데에 배치한다.
///   여러 번 눌러도 된다 (기존 StartScreen을 지우고 다시 만듦).
/// </summary>
public static class StartScreenSetup
{
    [MenuItem("Tools/Soulslike/Add Start Screen")]
    public static void AddStartScreen()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Soulslike", "플레이 모드를 끄고 실행해 주세요.", "확인");
            return;
        }

        var player = Object.FindFirstObjectByType<PlayerController>();
        var boss = Object.FindFirstObjectByType<Boss>();
        if (player == null || boss == null)
        {
            EditorUtility.DisplayDialog("Soulslike", "씬에 Player 또는 Boss가 없습니다. Add Boss To Scene을 먼저 실행해 주세요.", "확인");
            return;
        }

        var old = GameObject.Find("StartScreen");
        if (old != null) Object.DestroyImmediate(old);

        // 배치: 보스 = 아레나 가운데, 플레이어 = 아레나 아래쪽(6시)
        var arena = Object.FindFirstObjectByType<ArenaBounds>();
        Vector2 center = arena != null ? arena.Center : Vector2.zero;
        float radius = arena != null ? arena.WorldRadius : 7f;
        Undo.RecordObject(boss.transform, "Start Screen");
        Undo.RecordObject(player.transform, "Start Screen");
        boss.transform.position = new Vector3(center.x, center.y, boss.transform.position.z);
        player.transform.position = new Vector3(center.x, center.y - (radius - 1.2f), player.transform.position.z);
        boss.aggroRange = 5f; // 부활했을 때 보스가 바로 달려들지 않게 조금 줄임
        EditorUtility.SetDirty(boss);

        var canvasGo = new GameObject("StartScreen", typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
        var canvas = canvasGo.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        var scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var title = MakeText(canvasGo.transform, "Title", "SOULSLIKE", font, 150, new Color(0.92f, 0.9f, 0.85f), new Vector2(0f, 300f), new Vector2(1600f, 220f));
        title.fontStyle = FontStyle.Bold;
        title.GetComponent<Shadow>().effectDistance = new Vector2(6f, -6f);

        // 버튼 (uGUI Button 대신 StartScreen이 직접 마우스를 검사 -> EventSystem 필요 없음)
        var btn = new GameObject("StartButton", typeof(RectTransform), typeof(Image));
        btn.transform.SetParent(canvasGo.transform, false);
        var brt = btn.GetComponent<RectTransform>();
        brt.anchorMin = brt.anchorMax = new Vector2(0.5f, 0.5f);
        brt.pivot = new Vector2(0.5f, 0.5f);
        brt.anchoredPosition = new Vector2(0f, -300f);
        brt.sizeDelta = new Vector2(520f, 120f);
        var bimg = btn.GetComponent<Image>();
        bimg.color = new Color(0f, 0f, 0f, 0.55f);

        var outline = btn.AddComponent<Outline>();
        outline.effectColor = new Color(1f, 1f, 1f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);

        var btxt = MakeText(btn.transform, "Label", "GAME START", font, 56, Color.white, Vector2.zero, new Vector2(520f, 120f));
        btxt.fontStyle = FontStyle.Bold;

        var ss = canvasGo.AddComponent<StartScreen>();
        ss.player = player;
        ss.boss = boss;
        ss.group = canvasGo.GetComponent<CanvasGroup>();
        ss.button = brt;
        ss.buttonImage = bimg;
        ss.buttonText = btxt;

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = canvasGo;
        Debug.Log("[StartScreenSetup] 시작 화면 추가 완료");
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
}
