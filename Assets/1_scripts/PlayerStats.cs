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

    public float Health { get; private set; }
    public float Stamina { get; private set; }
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

    public void Revive()
    {
        Health = maxHealth;
        Stamina = maxStamina;
        regenTimer = 0f;
    }
}
