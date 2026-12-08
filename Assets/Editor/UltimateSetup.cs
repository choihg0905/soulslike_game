using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tools > Soulslike > Add Ultimate Gauge
///   에스트 아이콘 바로 위에 원형 궁극기 게이지를 만든다 (다 차면 가운데에 Q). 여러 번 눌러도 됨.
///   위치 / 크기는 하이어라키에서 EstusHUD > Estus > Ultimate 를 옮기면 된다.
/// </summary>
public static class UltimateSetup
{
    const string UiArtDir = "Assets/4_resourse/ui";

    [MenuItem("Tools/Soulslike/Add Ultimate Gauge")]
    public static void AddUltimateGauge()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Soulslike", "플레이 모드를 끄고 실행해 주세요.", "확인");
            return;
        }

        var hud = Object.FindFirstObjectByType<EstusHUD>();
        if (hud == null || hud.icon == null)
        {
            EditorUtility.DisplayDialog("Soulslike", "에스트 UI가 없습니다. Add Estus UI를 먼저 실행해 주세요.", "확인");
            return;
        }

        var old = Object.FindFirstObjectByType<UltimateHUD>();
        if (old != null) Object.DestroyImmediate(old.gameObject);

        System.IO.Directory.CreateDirectory(UiArtDir);
        Sprite ringSpr = BossSetup.EnsureSprite(UiArtDir + "/ult_ring.png", 64, 64, t => Ring(t, 64, 24f, 31.5f));
        Sprite discSpr = BossSetup.EnsureSprite(UiArtDir + "/ult_disc.png", 64, 64, t => Ring(t, 64, 0f, 24f));

        var iconRt = hud.icon.rectTransform;
        var parent = iconRt.parent;
        float size = Mathf.Clamp(iconRt.sizeDelta.x, 50f, 130f);

        var go = new GameObject("Ultimate", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = iconRt.anchorMin;
        rt.anchorMax = iconRt.anchorMax;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = iconRt.anchoredPosition + new Vector2(0f, iconRt.sizeDelta.y * 0.5f + size * 0.5f + 12f);
        rt.sizeDelta = new Vector2(size, size);

        var disc = MakeImage(go.transform, "Disc", discSpr, new Color(0f, 0f, 0f, 0.55f));
        var back = MakeImage(go.transform, "RingBack", ringSpr, new Color(0.15f, 0.15f, 0.15f, 0.9f));
        var fill = MakeImage(go.transform, "RingFill", ringSpr, new Color(1f, 0.6f, 0.15f, 1f));
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Radial360;
        fill.fillOrigin = (int)Image.Origin360.Top;
        fill.fillClockwise = true;
        fill.fillAmount = 0f;

        var qGo = new GameObject("QText", typeof(RectTransform), typeof(Text), typeof(Shadow));
        qGo.transform.SetParent(go.transform, false);
        var qrt = qGo.GetComponent<RectTransform>();
        qrt.anchorMin = Vector2.zero; qrt.anchorMax = Vector2.one;
        qrt.offsetMin = qrt.offsetMax = Vector2.zero;
        var q = qGo.GetComponent<Text>();
        q.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        q.fontSize = Mathf.RoundToInt(size * 0.55f);
        q.fontStyle = FontStyle.Bold;
        q.alignment = TextAnchor.MiddleCenter;
        q.color = Color.white;
        q.text = "Q";
        q.raycastTarget = false;
        q.enabled = false;

        var ui = go.AddComponent<UltimateHUD>();
        ui.stats = Object.FindFirstObjectByType<PlayerStats>();
        ui.fill = fill;
        ui.ringBack = back;
        ui.qText = q;

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = go;
        Debug.Log("[UltimateSetup] 궁극기 게이지 추가 완료 (Q키)");
    }

    static Image MakeImage(Transform parent, string name, Sprite spr, Color color)
    {
        var g = new GameObject(name, typeof(RectTransform), typeof(Image));
        g.transform.SetParent(parent, false);
        var r = g.GetComponent<RectTransform>();
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
        var img = g.GetComponent<Image>();
        img.sprite = spr;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    // 속이 빈 원(링). inner=0이면 꽉 찬 원
    static void Ring(Texture2D t, int n, float inner, float outer)
    {
        float c = (n - 1) * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                if (d >= inner && d <= outer) t.SetPixel(x, y, Color.white);
            }
    }
}
