using McKeyLib.Geometry;
using McKeyLib.Parser;
using McKeyLib.Parse;

namespace McKeyLib.Tests.TypeFirstParser;

/// <summary>
/// Type-first façade tests. Uses fully-qualified <see cref="McKeyLib.Parser.P"/> as <c>Pp</c>
/// when <c>McKeyLib.Parse</c> is also imported (name clash on <c>P</c>).
/// Day code should use only <c>using McKeyLib.Parser</c>.
/// </summary>
public class TypeFirstParserTests
{
    [Fact]
    public void Of_and_Int_synonym()
    {
        Assert.Equal(42, Parser.P.Of<int>().Parse(" 42 "));
        Assert.Equal(42, Parser.P.Int.Parse("42"));
        Assert.Equal(7L, Parser.P.Long.Parse("7"));
    }

    [Fact]
    public void Of_Pos_registered()
    {
        Assert.Equal(new Pos(1, 2), Parser.P.Pos.Parse("1,2"));
        Assert.Equal(new Pos(3, 4), Parser.P.Of<Pos>().Parse("(3;4)"));
    }

    [Fact]
    public void Register_custom_type()
    {
        Parser.P.Register(new Parser<Unit>(_ => Parsed<Unit>.Success(default)));
        Assert.Equal(default(Unit), Parser.P.Of<Unit>().Parse("anything"));
    }

    private readonly struct Unit;

    [Fact]
    public void Tup_and_Pair()
    {
        Assert.Equal((3, 7), Parser.P.Tup<int, int>(@"\|").Parse("3|7"));
        Assert.Equal((3, 7), Parser.P.Pair<int>(@"\|").Parse("3|7"));
        Assert.Equal((1, 2, 3), Parser.P.Triple<int>(",").Parse("1,2,3"));
    }

    [Fact]
    public void Seq_List_Set()
    {
        Assert.Equal(new[] { 1, 2, 3 }, Parser.P.Seq<int>(",").Parse("1,2,3"));
        Assert.IsType<List<int>>(Parser.P.List<int>(",").Parse("1,2,3"));
        Assert.Equal(2, Parser.P.Set<int>(",").Parse("1,2,1").Count);
    }

    [Fact]
    public void Match_and_Shape()
    {
        Assert.Equal((3, 7), Parser.P.Match<int, int>(@"^(-?\d+),(-?\d+)$").Parse("3,7"));
        Assert.Equal((3, 7), Parser.P.Shape<int, int>("{},{}").Parse("3,7"));
        Assert.Equal((3, 7), Parser.P.Shape<int, int>("{}|{}").Parse("3|7"));
    }

    [Fact]
    public void Shape_custom_hole_pattern()
    {
        var p = Parser.P.Shape<string, int>("{[^|]+}|{}");
        Assert.Equal(("ab", 9), p.Parse("ab|9"));
    }

    [Fact]
    public void Rec_record()
    {
        var p = Parser.P.Rec<Rule>(@"\|");
        Assert.Equal(new Rule(47, 53), p.Parse("47|53"));
    }

    private sealed record Rule(int Before, int After);

    [Fact]
    public void Blocks_day05_style()
    {
        var text = """
            47|53
            97|13

            75,47,61
            97,61,53
            """;

        // Prefer P.List / materialize helpers from Parser module only:
        var row = Parser.P.Tup<int, int>(@"\|");
        var p = Parser.P.Blocks(
            ParserOps.Map(Parser.P.Lines(row), xs => xs.ToHashSet()),
            Parser.P.Lines(Parser.P.List<int>(",")));

        var (rules, prints) = p.Parse(text);
        Assert.Equal(2, rules.Count);
        Assert.Contains((47, 53), rules);
        Assert.Equal(2, prints.Count);
        Assert.Equal([75, 47, 61], prints[0]);
    }

    [Fact]
    public void Parse_on_parser_throws_ParseException()
    {
        Assert.Throws<ParseException>(() => Parser.P.Int.Parse("oops"));
    }

    [Fact]
    public void TemplateToPattern_counts_holes()
    {
        Assert.Throws<FormatException>(() => Parser.P.TemplateToPattern("{}|{}", expectedHoles: 3));
        Assert.Equal(@"^(.+?)\|(.+?)$", Parser.P.TemplateToPattern("{}|{}", expectedHoles: 2));
    }
}
