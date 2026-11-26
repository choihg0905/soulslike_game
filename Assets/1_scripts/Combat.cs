using UnityEngine;

/// <summary>공격 한 번에 대한 정보.</summary>
public struct DamageInfo
{
    public float amount;        // 피해량
    public Vector2 source;      // 공격이 시작된 월드 위치 (패링 방향 판정, 넉백 방향에 사용)
    public GameObject attacker; // 공격한 오브젝트 (패링 성공 시 IParryable 호출 대상)
    public float knockback;     // 넉백 세기
}

/// <summary>피해를 받을 수 있는 대상 (플레이어, 허수아비, 나중에 보스).</summary>
public interface IDamageable
{
    /// <returns>실제로 피해가 들어갔으면 true, 회피/패링되면 false</returns>
    bool TakeDamage(DamageInfo info);
}

/// <summary>패링당할 수 있는 공격자 (보스 등).</summary>
public interface IParryable
{
    void OnParried();
}
