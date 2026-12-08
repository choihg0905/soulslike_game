using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 궁극기 게이지 (에스트 위). 원형 게이지가 차오르고, 다 차면 가운데에 Q가 뜬다.
/// 게이지가 차는 양은 Player의 PlayerStats (Ultimate 항목).
/// </summary>
public class UltimateHUD : MonoBehaviour
{
    public PlayerStats stats;
    [Tooltip("원형 게이지 (Image Type = Filled / Radial 360)")]
    public Image fill;
    public Image ringBack;
    public Text qText;

    public Color chargingColor = new Color(1f, 0.6f, 0.15f, 1f);
    public Color readyColor = new Color(1f, 0.9f, 0.4f, 1f);
    public Color lockedBackColor = new Color(0.15f, 0.15f, 0.15f, 0.9f);

    float shown;

    void Update()
    {
        if (stats == null)
        {
            stats = FindFirstObjectByType<PlayerStats>();
            if (stats == null) return;
        }

        float target = stats.ultMax > 0f ? stats.Ult / stats.ultMax : 0f;
        shown = Mathf.MoveTowards(shown, target, 3f * Time.unscaledDeltaTime);
        bool ready = stats.UltReady;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 8f);

        if (fill != null)
        {
            fill.fillAmount = ready ? 1f : shown;
            fill.color = ready ? Color.Lerp(chargingColor, readyColor, pulse) : chargingColor;
        }
        if (ringBack != null) ringBack.color = lockedBackColor;
        if (qText != null)
        {
            qText.enabled = ready;
            qText.color = Color.Lerp(Color.white, readyColor, pulse);
        }
    }
}
