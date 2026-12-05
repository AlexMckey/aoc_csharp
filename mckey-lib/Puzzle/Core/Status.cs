namespace McKeyLib.Puzzle;

public enum Status
{
    Verified,
    Failed,
    Unsolved,
    Error
}

public abstract record SolError
{
    public sealed record Timeout(long Ms) : SolError;
    public sealed record RuntimeError(Exception Exception) : SolError;
}
