namespace McKeyLib.AocParse;

/// <summary>
/// Format template for product derivation (Layer 2).
/// Syntax: <c>{field}</c>, <c>{field:spec}</c> with named specs
/// <c>:hws</c>, <c>:line</c>, <c>:blocks</c>, <c>:glued</c>, or a literal.
/// <c>~</c> is optional horizontal whitespace; <c>~~</c> is a literal tilde.
/// </summary>
/// <example>
/// <code>
/// [Fmt("{cnt} {color}")]
/// public sealed record Cube(int Cnt, Word Color);
///
/// [Fmt("Game {id}: {rounds:; }")]
/// public sealed record Game(int Id, List&lt;Round&gt; Rounds);
///
/// [Fmt("Card ~{id}: {win:hws} | {you:hws}")]
/// public sealed record Card(int Id, List&lt;int&gt; Win, List&lt;int&gt; You);
/// </code>
/// </example>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
public sealed class FmtAttribute(string template) : Attribute
{
    public string Template { get; } = template;

    /// <summary>
    /// When <c>true</c>, <c>stripMargin</c> runs (Scala <c>@fmt(..., margin = true)</c>).
    /// At least one line must then have optional whitespace followed by <c>|</c>.
    /// </summary>
    public bool Margin { get; set; }
}

/// <summary>Literal token for an enum member. Without it, the member name is the token.</summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class LitAttribute(string value) : Attribute
{
    public string Value { get; } = value;
}
