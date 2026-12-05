using System.Diagnostics.CodeAnalysis;
using McKeyLib.AocParse;

namespace McKeyLib.Geometry;

/// <summary>
/// Unit compass direction on a grid (y increases downward).
/// </summary>
/// <remarks>
/// <para>
/// Enum (not a vector alias): exhaustive matching and safe facing.
/// No standstill — a direction always means a unit step.
/// </para>
/// <para>
/// Ring order (CW from North): N → NE → E → SE → S → SW → W → NW → (N).
/// <b>Do not reorder</b> variants without updating ring tables and tests.
/// </para>
/// </remarks>
[SelfDelimited]
public enum Dir : byte
{
    /// <summary>North / up: <c>(0, -1)</c>.</summary>
    N = 0,
    /// <summary>North-east: <c>(1, -1)</c>.</summary>
    NE = 1,
    /// <summary>East / right: <c>(1, 0)</c>.</summary>
    E = 2,
    /// <summary>South-east: <c>(1, 1)</c>.</summary>
    SE = 3,
    /// <summary>South / down: <c>(0, 1)</c>.</summary>
    S = 4,
    /// <summary>South-west: <c>(-1, 1)</c>.</summary>
    SW = 5,
    /// <summary>West / left: <c>(-1, 0)</c>.</summary>
    W = 6,
    /// <summary>North-west: <c>(-1, -1)</c>.</summary>
    NW = 7,
}

/// <summary>
/// Common direction groups for neighbor traversal.
/// </summary>
/// <remarks>
/// <see cref="Dir"/> arrays (not <see cref="ReadOnlySpan{T}"/>) so day code can use
/// LINQ (<c>Count</c>/<c>Where</c>/<c>Select</c>). Pass to <c>Grid.Near</c> as-is —
/// <c>Dir[]</c> converts to <c>ReadOnlySpan&lt;Dir&gt;</c> implicitly.
/// Do not mutate the arrays.
/// </remarks>
public static class Dirs
{
    /// <summary>Cardinal directions clockwise from north: N, E, S, W.</summary>
    public static readonly Dir[] Axis = [Dir.N, Dir.E, Dir.S, Dir.W];

    /// <summary>Diagonal directions clockwise from NE: NE, SE, SW, NW.</summary>
    public static readonly Dir[] Diag = [Dir.NE, Dir.SE, Dir.SW, Dir.NW];

    /// <summary>All eight directions in ring order (CW from N).</summary>
    public static readonly Dir[] All8 =
    [
        Dir.N, Dir.NE, Dir.E, Dir.SE, Dir.S, Dir.SW, Dir.W, Dir.NW,
    ];
}

/// <summary>Operations on <see cref="Dir"/>.</summary>
public static class DirExtensions
{
    private static readonly Pos[] Offsets =
    [
        new(0, -1),  // N
        new(1, -1),  // NE
        new(1, 0),   // E
        new(1, 1),   // SE
        new(0, 1),   // S
        new(-1, 1),  // SW
        new(-1, 0),  // W
        new(-1, -1), // NW
    ];

    private static readonly string[] Names =
        ["N", "NE", "E", "SE", "S", "SW", "W", "NW"];

    /// <summary>Unit step as a <see cref="Pos"/> vector (grid: y down).</summary>
    public static Pos Offset(this Dir d) => Offsets[(int)d];

    /// <summary>Index in the 8-ring (<c>0..7</c>).</summary>
    public static int Index(this Dir d) => (int)d;

    /// <summary>Direction from a ring index (<c>index</c> mod 8).</summary>
    public static Dir FromIndex(int index)
    {
        var i = index % 8;
        if (i < 0) i += 8;
        return (Dir)i;
    }

    /// <summary>Rotates <paramref name="steps"/> × 45° on the ring (positive = right/CW).</summary>
    public static Dir RotateSteps(this Dir d, int steps)
    {
        var i = ((int)d + steps) % 8;
        if (i < 0) i += 8;
        return (Dir)i;
    }

    /// <summary>45° right (CW) on the compass ring.</summary>
    public static Dir RotR45(this Dir d) => d.RotateSteps(1);

    /// <summary>45° left (CCW) on the compass ring.</summary>
    public static Dir RotL45(this Dir d) => d.RotateSteps(-1);

    /// <summary>90° right (CW): N→E→S→W→N (and diagonals similarly).</summary>
    public static Dir RotR(this Dir d) => d.RotateSteps(2);

    /// <summary>90° left (CCW): N→W→S→E→N.</summary>
    public static Dir RotL(this Dir d) => d.RotateSteps(-2);

    /// <summary>180° turn.</summary>
    public static Dir Flip(this Dir d) => d.RotateSteps(4);

    /// <summary>Applies <see cref="RotR(Dir)"/> <paramref name="n"/> times (<c>n</c> mod 4).</summary>
    public static Dir RotR(this Dir d, int n)
    {
        var k = n % 4;
        if (k < 0) k += 4;
        return d.RotateSteps(2 * k);
    }

    /// <summary>Applies <see cref="RotL(Dir)"/> <paramref name="n"/> times (<c>n</c> mod 4).</summary>
    public static Dir RotL(this Dir d, int n)
    {
        var k = n % 4;
        if (k < 0) k += 4;
        return d.RotateSteps(-2 * k);
    }

    /// <summary><c>true</c> for N/E/S/W.</summary>
    public static bool IsAxis(this Dir d) =>
        d is Dir.N or Dir.E or Dir.S or Dir.W;

    /// <summary><c>true</c> for NE/SE/SW/NW.</summary>
    public static bool IsDiag(this Dir d) =>
        d is Dir.NE or Dir.SE or Dir.SW or Dir.NW;

    /// <summary>
    /// Parses a cardinal (axis) direction from a character.
    /// Accepts: <c>^ v &lt; &gt;</c>, <c>U D L R</c>, <c>N S W E</c>.
    /// </summary>
    public static bool TryFromChar(char c, out Dir dir)
    {
        switch (c)
        {
            case '^' or 'U' or 'N':
                dir = Dir.N;
                return true;
            case '>' or 'R' or 'E':
                dir = Dir.E;
                return true;
            case 'v' or 'D' or 'S':
                dir = Dir.S;
                return true;
            case '<' or 'L' or 'W':
                dir = Dir.W;
                return true;
            default:
                dir = default;
                return false;
        }
    }

    /// <summary>Parses a single direction character (after trim).</summary>
    public static bool TryParse([NotNullWhen(true)] string? s, out Dir dir)
    {
        dir = default;
        if (string.IsNullOrWhiteSpace(s))
            return false;
        var span = s.AsSpan().Trim();
        if (span.Length != 1)
            return false;
        return TryFromChar(span[0], out dir);
    }

    /// <summary>
    /// Maps a delta to a unit 8-direction via per-axis signum.
    /// <c>(0,0)</c> → false. Non-unit magnitudes still map through sign
    /// (e.g. <c>(5,0)</c> → E, <c>(3,3)</c> → SE).
    /// </summary>
    public static bool TryFromDelta(Pos delta, out Dir dir)
    {
        switch (Math.Sign(delta.X), Math.Sign(delta.Y))
        {
            case (0, -1): dir = Dir.N; return true;
            case (1, -1): dir = Dir.NE; return true;
            case (1, 0): dir = Dir.E; return true;
            case (1, 1): dir = Dir.SE; return true;
            case (0, 1): dir = Dir.S; return true;
            case (-1, 1): dir = Dir.SW; return true;
            case (-1, 0): dir = Dir.W; return true;
            case (-1, -1): dir = Dir.NW; return true;
            default:
                dir = default;
                return false;
        }
    }

    /// <summary>Direction from <paramref name="from"/> toward <paramref name="to"/> (unit via sign of delta).</summary>
    public static bool TryBetween(Pos from, Pos to, out Dir dir) =>
        TryFromDelta(to - from, out dir);

    /// <summary>Arrow character for axis dirs (<c>^&gt;v&lt;</c>); null for diagonals.</summary>
    public static char? ToArrowChar(this Dir d) => d switch
    {
        Dir.N => '^',
        Dir.E => '>',
        Dir.S => 'v',
        Dir.W => '<',
        _ => null,
    };

    /// <summary>Short name: <c>N</c>, <c>NE</c>, …</summary>
    public static string ToShortString(this Dir d) => Names[(int)d];
}
