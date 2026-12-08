using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 플레이어가 죽으면 화면이 어두워지며 "GAME OVER"와 깜빡이는 "PRESS 'R'"이 나타난다.
/// R로 부활하면 바로 사라진다.
/// </summary>
public class GameOverUI : MonoBehaviour
{
    public PlayerController player;
    [Tooltip("화면 전체 묶음 (투명도로 나타났다 사라짐)")]
    public CanvasGroup group;
    public Text pressText;

    [Tooltip("죽고 나서 화면이 어두워지기 시작할 때까지")]
    public float fadeDelay = 0.6f;
    [Tooltip("완전히 나타나기까지 걸리는 시간")]
    public float fadeTime = 1.2f;
    [Tooltip("PRESS 'R' 깜빡이는 속도")]
    public float blinkSpeed = 3f;

    float deadTime;

    void Start()
    {
        if (group != null) group.alpha = 0f;
    }

    void Update()
    {
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (group == null) return;

        bool dead = player != null && player.CurrentState == PlayerController.State.Dead;
        if (!dead)
        {
            deadTime = 0f;
            group.alpha = 0f;
            return;
        }

        deadTime += Time.unscaledDeltaTime;
        group.alpha = Mathf.Clamp01((deadTime - fadeDelay) / Mathf.Max(0.01f, fadeTime));

        if (pressText != null)
        {
            var c = pressText.color;
            c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * blinkSpeed);
            pressText.color = c;
        }
    }
}
