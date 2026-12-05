using McKeyLib.AocParse;
using McKeyLib.Geometry;

namespace McKeyLib.Tests.AocParse;

public class FmtAlignTests
{
    [Fmt("{flag},{n}")]
    public sealed record BoolEntry(bool Flag, int N);

    [Fact]
    public void Boolean_before_punctuation_isolates_to_literal()
    {
        Assert.Equal(new BoolEntry(true, 1), "true,1".Parse<BoolEntry>());
        Assert.Equal(new BoolEntry(false, 0), "false,0".Parse<BoolEntry>());
    }

    public enum Color { Red, Green, Blue }

    [Fmt("{color},{n}")]
    public sealed record Colored(Color Color, int N);

    [Fact]
    public void Derived_enum_before_punctuation_isolates_to_literal() =>
        Assert.Equal(new Colored(Color.Red, 1), "Red,1".Parse<Colored>());

    public readonly record struct Id(string Value);

    [Fact]
    public void Word_wrapper_is_not_self_delimited()
    {
        AoCParser.Register(AoCParser.Word.Map(w => new Id(w.Value)));
        Assert.Equal(new Entry(new Id("abc"), 42), "abc:42".Parse<Entry>());
    }

    [Fmt("{id}:{n}")]
    public sealed record Entry(Id Id, int N);

    [Fmt("{vals:comma}")]
    public sealed record CommaVals(List<int> Vals);

    [Fact]
    public void Comma_named_spec_pads_optional_spaces() =>
        Assert.Equal([1, 2, 3], "1, 2, 3".Parse<CommaVals>().Vals);

    [Fmt("{xs:'}'}")]
    public sealed record Closed(List<int> Xs);

    [Fmt("{xs:'{'}")]
    public sealed record Opened(List<int> Xs);

    [Fact]
    public void Quoted_brace_separator_is_field_closer_not_template_closer()
    {
        Assert.Equal([1, 2, 3], "1}2}3".Parse<Closed>().Xs);
        Assert.Equal([1, 2, 3], "1{2{3".Parse<Opened>().Xs);
    }

    [Fmt("{dir}{count}")]
    public sealed record Segment(Dir Dir, int Count);

    [Fact]
    public void Dir_next_to_int_is_not_a_conflicting_numeric_pair() =>
        Assert.Equal(new Segment(Dir.E, 8), "R8".Parse<Segment>());

    [Fmt("{a}{b}")]
    public sealed record IntPair(int A, int B);

    [Fact]
    public void Adjacent_int_fields_are_greedy_not_split()
    {
        Assert.True("12".ParseOrError<IntPair>().IsErr);
        Assert.True("1 2".ParseOrError<IntPair>().IsErr);
    }

    [Fmt("""{xs:","}""")]
    public sealed record Dq(List<int> Xs);

    [Fact]
    public void Double_quoted_separator_spec_is_accepted() =>
        Assert.Equal([1, 2, 3], "1,2,3".Parse<Dq>().Xs);

    [SelfDelimited]
    public readonly record struct HexId(string Value);

    [Fact]
    public void Custom_self_delimited_leaf_in_fmt()
    {
        AoCParser.Register(
            AoCParser.Regex("[0-9a-fA-F]+", "hex id").Map(s => new HexId(s)));
        SelfDelimited.Register<HexId>();
        Assert.Equal(new HexNode(new HexId("dead"), 3), "dead 3".Parse<HexNode>());
    }

    [Fmt("{id} {n}")]
    public sealed record HexNode(HexId Id, int N);

    public abstract record Payload;

    [Fmt("{xs:,}")]
    public sealed record Nums(List<int> Xs) : Payload;

    [Fmt("none")]
    public sealed record None : Payload;

    [Fact]
    public void Malformed_collection_inside_sum_is_committed_for_public_or()
    {
        var inner = "1,2,x".ParseOrError<Payload>().ErrorOrNull();
        Assert.NotNull(inner);
        Assert.Contains("Int", inner!.Message);
        Assert.Equal(5, inner.Col);
        Assert.True(inner.Committed);
        var c = new Cursor("1,2,x");
        var recovered = AoCParser.Either(AoCParser.Of<Payload>(), AoCParser.Pure<Payload>(new None()));
        Assert.True(recovered.ParseFrom(c).IsErr);
        Assert.Equal(0, c.AbsolutePos);
        var viaAttempt = AoCParser.Either(
            AoCParser.Of<Payload>().Attempt(),
            AoCParser.Pure<Payload>(new None()));
        Assert.Equal(new None(), viaAttempt.ParseFrom(new Cursor("1,2,x")).GetOrThrow());
    }

    [Fact]
    public void SelfDelimited_is_present_for_numeric_leaves_dir_and_pos()
    {
        Assert.True(SelfDelimited.Is(typeof(int)));
        Assert.True(SelfDelimited.Is(typeof(Dir)));
        Assert.True(SelfDelimited.Is(typeof(Pos)));
        Assert.False(SelfDelimited.Is(typeof(bool)));
        Assert.False(SelfDelimited.Is(typeof(Word)));
    }
}
