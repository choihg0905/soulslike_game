using UnityEngine;

/// <summary>공격 한 번에 대한 정보.</summary>
public struct DamageInfo
{
    public float amount;        // 피해량
    public Vector2 source;      // 공격이 시작된 월드 위치 (패링 방향 판정, 넉백 방향에 사용)
    public GameObject attacker; // 공격한 오브젝트 (패링 성공 시 IParryable 호출 대상)
    public float knockback;     // 넉백 세기

    public bool canParry;       // true = 노란 공격(패링 가능), false = 빨간 공격(회피만 가능)
    public bool isMelee;        // 근접 공격인지 (보스 그로기는 근접 패링만 쌓인다)
    // 부채꼴 공격(보스 베기)의 실제 공격 범위. fanRange가 0이면 부채꼴 아님 (원 모양 공격은 source + sourceRadius만 사용)
    public Vector2 fanDir;
    public float fanRange;
    public float fanArc;
    public float sourceRadius;  // 공격 몸(보스 몸 / 단검 크기) 반지름. 패링 범위에 몸이 닿기만 해도 패링되게 하는 데 사용
    public int groggyValue;     // 패링당했을 때 쌓이는 그로기 수치 (0이면 1로 취급)
}

/// <summary>TakeDamage 결과.</summary>
public enum DamageResult
{
    Hit,      // 피해가 들어감
    Dodged,   // 무적(대시/피격 후 무적)이라 통과함
    Parried,  // 패링당함
    Ignored   // 이미 죽었거나 맞을 수 없는 상태
}

/// <summary>피해를 받을 수 있는 대상 (플레이어, 허수아비, 보스).</summary>
public interface IDamageable
{
    DamageResult TakeDamage(DamageInfo info);
}

/// <summary>패링당할 수 있는 공격자 (보스 등).</summary>
public interface IParryable
{
    /// <param name="info">패링당한 공격의 정보 (근접 여부, 그로기 수치 등)</param>
    void OnParried(DamageInfo info);
}
