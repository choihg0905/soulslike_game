using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 게임 시작 화면.
/// 스테이지 아래쪽(6시 방향)에 플레이어가 서 있고 GAME START 버튼이 떠 있다.
/// 버튼(또는 Enter / Space)을 누르면 화면이 사라지고 플레이어를 직접 조작할 수 있다.
/// 맵 가운데 서 있는 보스에게 다가가 보스 범위(Aggro Range)에 들어오면 전투가 시작된다.
/// 이 컴포넌트를 끄면(체크 해제) 시작 화면 없이 바로 게임이 시작된다.
/// </summary>
public class StartScreen : MonoBehaviour
{
    public PlayerController player;
    public Boss boss;
    [Tooltip("버튼 / 제목 묶음 (걷기 시작하면 서서히 사라짐)")]
    public CanvasGroup group;
    public RectTransform button;
    public Image buttonImage;
    public Text buttonText;

    [Header("연출")]
    [Tooltip("제목 / 버튼이 사라지는 시간")]
    public float fadeTime = 0.4f;
    public Color buttonNormal = new Color(0f, 0f, 0f, 0.55f);
    public Color buttonHover = new Color(0.85f, 0.15f, 0.12f, 0.85f);

    enum Phase { Title, Fading, Done }
    Phase phase = Phase.Title;
    float timer;
    Canvas[] hiddenCanvases;

    void Awake()
    {
        Debug.Log("[StartScreen] 버전 3 (자동 걷기 없음)");
        if (player == null) player = FindFirstObjectByType<PlayerController>();
        if (boss == null) boss = FindFirstObjectByType<Boss>();

        if (player != null)
        {
            player.inputLocked = true;
            player.scriptedMove = Vector2.zero;
            player.scriptedAim = Vector2.up; // 위(보스 쪽)를 바라봄
        }
        if (boss != null) boss.holdSleep = true;

        // 체력바 / 에스트 UI는 전투가 시작될 때까지 숨김
        var list = new System.Collections.Generic.List<Canvas>();
        AddCanvas(list, FindFirstObjectByType<PlayerHUD>());
        AddCanvas(list, FindFirstObjectByType<EstusHUD>());
        AddCanvas(list, FindFirstObjectByType<BossHUD>());
        hiddenCanvases = list.ToArray();
        foreach (var c in hiddenCanvases) c.enabled = false;
    }

    static void AddCanvas(System.Collections.Generic.List<Canvas> list, Component c)
    {
        if (c == null) return;
        var canvas = c.GetComponentInParent<Canvas>();
        if (canvas != null && !list.Contains(canvas)) list.Add(canvas);
    }

    void OnDisable()
    {
        // 컴포넌트를 껐을 때 (테스트용 건너뛰기) 잠금을 풀어준다
        if (phase == Phase.Title) Finish();
    }

    void Update()
    {
        if (player == null || boss == null) { if (phase == Phase.Title) Finish(); return; }

        switch (phase)
        {
            case Phase.Title: UpdateTitle(); break;
            case Phase.Fading: UpdateFading(); break;
        }
    }

    void UpdateTitle()
    {
        bool hover = false;
        bool click = false;
        var mouse = Mouse.current;
        if (mouse != null && button != null)
        {
            hover = RectTransformUtility.RectangleContainsScreenPoint(button, mouse.position.ReadValue(), null);
            click = hover && mouse.leftButton.wasPressedThisFrame;
        }
        var kb = Keyboard.current;
        if (kb != null && (kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame)) click = true;

        if (buttonImage != null) buttonImage.color = hover ? buttonHover : buttonNormal;
        if (button != null) button.localScale = Vector3.one * (hover ? 1.06f : 1f);

        if (click) StartGame();
    }

    // 시작 버튼: 바로 조작 가능, HUD 표시. 보스는 범위에 들어올 때 깨어남(Boss의 Aggro Range)
    // 시작 버튼을 누른 그 프레임에는 플레이어 입력을 계속 막는다.
    // (같은 클릭 / Space가 공격 / 대시로 들어가서 앞으로 나가는 것 방지) 다음 프레임부터 조작 가능.
    int startFrame;
    bool unlocked;

    void StartGame()
    {
        phase = Phase.Fading;
        timer = 0f;
        startFrame = Time.frameCount;
        unlocked = false;
        if (hiddenCanvases != null)
            foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        if (button != null) button.localScale = Vector3.one;
    }

    void Unlock()
    {
        unlocked = true;
        if (player != null) player.inputLocked = false;
        if (boss != null) boss.holdSleep = false;
    }

    void UpdateFading()
    {
        if (!unlocked && Time.frameCount > startFrame + 1) Unlock();
        timer += Time.deltaTime;
        if (group != null) group.alpha = Mathf.Clamp01(1f - timer / Mathf.Max(0.01f, fadeTime));
        if (timer >= fadeTime && unlocked)
        {
            phase = Phase.Done;
            if (group != null) group.gameObject.SetActive(false);
        }
    }

    void Finish()
    {
        phase = Phase.Done;
        if (player != null) { player.inputLocked = false; player.scriptedMove = Vector2.zero; }
        if (boss != null) boss.holdSleep = false;
        if (hiddenCanvases != null)
            foreach (var c in hiddenCanvases) if (c != null) c.enabled = true;
        if (group != null) group.gameObject.SetActive(false);
    }
}
