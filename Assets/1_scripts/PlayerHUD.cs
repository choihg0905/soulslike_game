using UnityEngine;

/// <summary>체력 / 스테미나 바. Fill은 pivot.x = 0 인 RectTransform이며 localScale.x로 비율을 표현한다.</summary>
public class PlayerHUD : MonoBehaviour
{
    public PlayerStats stats;
    public RectTransform healthFill;
    public RectTransform staminaFill;

    void Update()
    {
        if (stats == null) return;
        SetRatio(healthFill, stats.maxHealth > 0f ? stats.Health / stats.maxHealth : 0f);
        SetRatio(staminaFill, stats.maxStamina > 0f ? stats.Stamina / stats.maxStamina : 0f);
    }

    static void SetRatio(RectTransform fill, float ratio)
    {
        if (fill == null) return;
        fill.localScale = new Vector3(Mathf.Clamp01(ratio), 1f, 1f);
    }
}
