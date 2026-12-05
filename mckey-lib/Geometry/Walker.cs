namespace McKeyLib.Geometry;

/// <summary>
/// Immutable agent state: position + facing.
/// For guard/robot simulations (e.g. 2024 day 6). Not for word-search rays
/// (<c>p + d * k</c>) or bulk BFS.
/// </summary>
/// <remarks>
/// Facing is always a real <see cref="Dir"/> (no standstill). Loop detection
/// typically uses <c>HashSet&lt;Walker&gt;</c> or <c>HashSet&lt;(Pos, Dir)&gt;</c>.
/// </remarks>
public readonly record struct Walker(Pos Pos, Dir Dir)
{
    /// <summary>One cell forward along <see cref="Dir"/>; facing unchanged.</summary>
    public Walker Step() => this with { Pos = Pos + Dir };

    /// <summary>Position one step ahead without moving (peek).</summary>
    public Pos Peek() => Pos + Dir;

    /// <summary>Jump <paramref name="n"/> cells forward (<c>n ≥ 0</c>); facing unchanged.</summary>
    /// <exception cref="ArgumentOutOfRangeException">When <paramref name="n"/> is negative.</exception>
    public Walker Fwd(int n)
    {
        if (n < 0)
            throw new ArgumentOutOfRangeException(nameof(n), n, "fwd count must be non-negative.");
        return this with { Pos = Pos + Dir.Offset() * n };
    }

    /// <summary>Turn 90° right (CW); position unchanged.</summary>
    public Walker TurnR() => this with { Dir = Dir.RotR() };

    /// <summary>Turn 90° left (CCW); position unchanged.</summary>
    public Walker TurnL() => this with { Dir = Dir.RotL() };

    /// <summary>Turn 180°; position unchanged.</summary>
    public Walker TurnAround() => this with { Dir = Dir.Flip() };

    /// <summary>
    /// Successful forward steps while <paramref name="pred"/> holds.
    /// Does <b>not</b> include this walker; first candidate is <see cref="Step"/>.
    /// </summary>
    public IEnumerable<Walker> WalkWhile(Func<Walker, bool> pred)
    {
        ArgumentNullException.ThrowIfNull(pred);
        var cur = Step();
        while (pred(cur))
        {
            yield return cur;
            cur = cur.Step();
        }
    }
}
