using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 보스를 쓰러뜨리면(보스가 흔들리며 사라지는 동안 기다렸다가) 큰 "GAME CLEAR"가 뜨고, 그 밑에 "PRESS 'R' TO RESTART"가 뜬다.
/// - 화면은 어두워지지 않는다.
/// - GAME CLEAR는 몇 초 뒤 사라지고, PRESS 'R' TO RESTART는 계속 남아 깜빡인다.
/// - R을 누르면 씬을 처음부터 다시 시작한다.
/// </summary>
public class GameClearUI : MonoBehaviour
{
    public Boss boss;
    [Tooltip("화면 전체 묶음 (예전에 만든 화면이면 안의 Dim(검은 막)은 자동으로 꺼짐)")]
    public CanvasGroup group;
    [Tooltip("PRESS 'R' TO RESTART 글자")]
    public Text pressText;
    [Tooltip("GAME CLEAR 글자 (비워두면 Screen 아래 Title을 자동으로 찾음)")]
    public Text titleText;

    [Tooltip("보스가 쓰러지고 GAME CLEAR가 뜨기까지 (보스가 사라지는 시간)")]
    public float fadeDelay = 1.5f;
    [Tooltip("GAME CLEAR가 나타나는 시간")]
    public float fadeInTime = 0.4f;
    [Tooltip("GAME CLEAR가 떠 있는 시간. 이 뒤에 사라짐 (PRESS R은 계속 남음)")]
    public float titleShowTime = 5f;
    [Tooltip("GAME CLEAR가 사라지는 시간")]
    public float titleFadeOutTime = 0.8f;
    [Tooltip("PRESS 'R' 깜빡이는 속도")]
    public float blinkSpeed = 3f;
    [Tooltip("R을 누르면 처음부터 다시 시작")]
    public bool restartWithR = true;

    CanvasGroup titleGroup;
    float clearTime;

    void Start()
    {
        if (group != null)
        {
            group.alpha = 0f;
            // 예전 화면 어둡게 하던 막은 끈다
            var dim = group.transform.Find("Dim");
            if (dim != null) dim.gameObject.SetActive(false);
            if (titleText == null)
            {
                var t = group.transform.Find("Title");
                if (t != null) titleText = t.GetComponent<Text>();
            }
        }
        if (titleText != null)
        {
            titleGroup = titleText.GetComponent<CanvasGroup>();
            if (titleGroup == null) titleGroup = titleText.gameObject.AddComponent<CanvasGroup>();
        }
        if (pressText != null && pressText.text.Trim() == "PRESS 'R'")
            pressText.text = "PRESS 'R' TO RESTART";
    }

    void Update()
    {
        if (boss == null) boss = FindFirstObjectByType<Boss>();
        if (group == null) return;

        bool cleared = boss != null && boss.CurrentState == Boss.State.Dead;
        if (!cleared)
        {
            clearTime = 0f;
            group.alpha = 0f;
            return;
        }

        clearTime += Time.unscaledDeltaTime;
        float t = clearTime - fadeDelay;
        if (t < 0f) { group.alpha = 0f; return; }
        group.alpha = 1f;

        // GAME CLEAR: 나타났다가 일정 시간 뒤 사라짐 (살짝 커졌다가 제자리)
        if (titleGroup != null)
        {
            float a = Mathf.Clamp01(t / Mathf.Max(0.01f, fadeInTime));
            if (t > titleShowTime) a = Mathf.Min(a, 1f - Mathf.Clamp01((t - titleShowTime) / Mathf.Max(0.01f, titleFadeOutTime)));
            titleGroup.alpha = a;
            float pop = 1f + 0.25f * (1f - Mathf.Clamp01(t / 0.3f));
            titleGroup.transform.localScale = new Vector3(pop, pop, 1f);
        }

        // PRESS 'R' TO RESTART: 계속 깜빡임
        if (pressText != null)
        {
            var c = pressText.color;
            c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * blinkSpeed);
            pressText.color = c;
        }

        var kb = Keyboard.current;
        if (restartWithR && t >= fadeInTime && kb != null && kb.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);
        }
    }
}
