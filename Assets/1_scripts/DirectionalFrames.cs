using UnityEngine;

/// <summary>상하좌우 4방향 프레임 묶음. 방향 벡터를 주면 가장 가까운 방향의 프레임을 돌려준다.</summary>
[System.Serializable]
public class DirectionalFrames
{
    public Sprite[] down;
    public Sprite[] left;
    public Sprite[] right;
    public Sprite[] up;

    public bool IsEmpty => Count(down) + Count(left) + Count(right) + Count(up) == 0;

    public Sprite[] Get(Vector2 dir)
    {
        Sprite[] f;
        if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)) f = dir.x >= 0f ? right : left;
        else f = dir.y >= 0f ? up : down;
        if (Count(f) > 0) return f;
        if (Count(down) > 0) return down;
        if (Count(right) > 0) return right;
        if (Count(left) > 0) return left;
        return up;
    }

    /// <summary>시간 t(초)에 맞는 프레임. loop가 false면 마지막 프레임에서 멈춤.</summary>
    public Sprite Frame(Vector2 dir, float t, float fps, bool loop)
    {
        var f = Get(dir);
        int n = Count(f);
        if (n == 0) return null;
        int i = Mathf.FloorToInt(Mathf.Max(0f, t) * fps);
        i = loop ? i % n : Mathf.Min(i, n - 1);
        return f[i];
    }

    /// <summary>진행도(0~1)에 맞는 프레임.</summary>
    public Sprite FrameAt(Vector2 dir, float progress)
    {
        var f = Get(dir);
        int n = Count(f);
        if (n == 0) return null;
        return f[Mathf.Clamp(Mathf.FloorToInt(progress * n), 0, n - 1)];
    }

    /// <summary>index번째 프레임 (범위를 넘으면 마지막).</summary>
    public Sprite FrameIndex(Vector2 dir, int index)
    {
        var f = Get(dir);
        int n = Count(f);
        if (n == 0) return null;
        return f[Mathf.Clamp(index, 0, n - 1)];
    }

    static int Count(Sprite[] a) => a == null ? 0 : a.Length;
}
