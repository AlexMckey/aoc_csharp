namespace McKeyLib.Parse;

/// <summary>Parse failure with optional nested path (e.g. <c>Line[2].y</c>).</summary>
public readonly record struct ParserError(string Message, string Path = "")
{
    public ParserError Prepend(string section) =>
        new(Message, string.IsNullOrEmpty(Path) ? section : $"{section}.{Path}");

    public override string ToString() =>
        string.IsNullOrEmpty(Path) ? $"Error: {Message}" : $"Error at {Path}: {Message}";
}
