using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 에스트 UI (화면 왼쪽 아래). 아이콘 + 남은 횟수 + 테두리.
/// 다 쓰면 아이콘이 흑백이 되고 숫자/테두리가 어두워진다. 횟수가 바뀔 때 아이콘이 살짝 튀어오른다.
/// 아이콘 그림은 Assets/4_resourse/ui/estus.png 를 덮어쓰면 바뀐다.
/// </summary>
public class EstusHUD : MonoBehaviour
{
    public PlayerStats stats;
    public Image icon;
    public Text countText;
    [Tooltip("테두리 (Tools > Soulslike > Add Estus Frame 이 연결)")]
    public Graphic frame;
    [Tooltip("다 썼을 때 숫자 / 테두리 색")]
    public Color emptyColor = new Color(0.4f, 0.4f, 0.4f, 0.9f);

    static Material grayMaterial;
    Color frameColor = Color.white;
    int lastCount = -1;
    float pop;

    void Start()
    {
        if (frame != null) frameColor = frame.color;
    }

    void Update()
    {
        if (stats == null)
        {
            stats = FindFirstObjectByType<PlayerStats>();
            if (stats == null) return;
        }

        int n = stats.Flasks;
        bool empty = n <= 0;
        if (lastCount >= 0 && n != lastCount) pop = 0.25f;
        lastCount = n;
        pop -= Time.unscaledDeltaTime;

        if (countText != null)
        {
            countText.text = n.ToString();
            countText.color = empty ? emptyColor : Color.white;
        }

        if (frame != null) frame.color = empty ? emptyColor : frameColor;

        if (icon != null)
        {
            var gray = empty ? GetGrayMaterial() : null;
            icon.material = gray; // null이면 기본(컬러)으로 돌아감
            icon.color = empty && gray == null ? emptyColor : Color.white; // 셰이더가 없을 때만 어둡게 칠하기
            float s = 1f + Mathf.Max(0f, pop) * 0.8f;
            icon.rectTransform.localScale = new Vector3(s, s, 1f);
        }
    }

    static Material GetGrayMaterial()
    {
        if (grayMaterial == null)
        {
            var shader = Resources.Load<Shader>("UI-Grayscale");
            if (shader != null) grayMaterial = new Material(shader);
        }
        return grayMaterial;
    }
}
