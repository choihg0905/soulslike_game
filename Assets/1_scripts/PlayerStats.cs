using UnityEngine;

/// <summary>플레이어의 체력 / 스테미나 / 공격력.</summary>
public class PlayerStats : MonoBehaviour
{
    [Header("Stats")]
    public float maxHealth = 100f;
    public float maxStamina = 100f;
    public float attackPower = 10f;

    [Header("Stamina Regen")]
    public float staminaRegenPerSecond = 35f;
    [Tooltip("스테미나를 소모한 뒤 회복이 시작되기까지의 대기 시간")]
    public float staminaRegenDelay = 0.7f;

    [Header("Estus (에스트)")]
    public int maxFlasks = 3;
    [Tooltip("한 번 마실 때 회복량")]
    public float healAmount = 40f;

    [Header("Ultimate (궁극기, Q)")]
    [Tooltip("게이지 최대치")]
    public float ultMax = 100f;
    [Tooltip("보스를 때릴 때마다 오르는 양")]
    public float ultGainHit = 8f;
    [Tooltip("패링 성공 때 오르는 양 (때리는 것보다 크게)")]
    public float ultGainParry = 25f;

    public float Ult { get; private set; }
    public bool UltReady => Ult >= ultMax;

    public float Health { get; private set; }
    public float Stamina { get; private set; }
    public int Flasks { get; private set; }
    public bool IsDead => Health <= 0f;

    float regenTimer;

    void Awake()
    {
        Revive();
    }

    void Update()
    {
        if (IsDead) return;

        if (regenTimer > 0f)
        {
            regenTimer -= Time.deltaTime;
            return;
        }
        Stamina = Mathf.Min(maxStamina, Stamina + staminaRegenPerSecond * Time.deltaTime);
    }

    /// <summary>소울라이크 방식: 스테미나가 조금이라도 남아 있으면 행동 가능.</summary>
    public bool CanSpendStamina => Stamina > 0f;

    public void SpendStamina(float amount)
    {
        Stamina = Mathf.Max(0f, Stamina - amount);
        regenTimer = staminaRegenDelay;
    }

    public void RestoreStamina(float amount)
    {
        Stamina = Mathf.Min(maxStamina, Stamina + amount);
    }

    public void TakeDamage(float amount)
    {
        Health = Mathf.Max(0f, Health - amount);
    }

    public bool UseFlask()
    {
        if (Flasks <= 0) return false;
        Flasks--;
        return true;
    }

    public void Heal(float amount)
    {
        if (IsDead) return;
        Health = Mathf.Min(maxHealth, Health + amount);
    }

    /// <summary>부활: 체력 / 스테미나 / 에스트 전부 채움.</summary>
    public void AddUlt(float amount)
    {
        if (IsDead) return;
        Ult = Mathf.Min(ultMax, Ult + amount);
    }

    public void ConsumeUlt()
    {
        Ult = 0f;
    }

    public void Revive()
    {
        Ult = 0f;
        Health = maxHealth;
        Stamina = maxStamina;
        Flasks = maxFlasks;
        regenTimer = 0f;
    }
}
