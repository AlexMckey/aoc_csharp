using McKeyLib.AocParse;

namespace McKeyLib.Tests.AocParse;

public class NamedSepTests
{
    [Fact]
    public void Space_after_colon_is_the_separator()
    {
        var items = Template.Parse("{win: }");
        var field = Assert.IsType<TItem.Field>(Assert.Single(items));
        Assert.Equal("win", field.Name);
        Assert.Equal(" ", field.Spec);
    }

    [Fact]
    public void Named_hws_spec()
    {
        var items = Template.Parse("{win:hws}");
        var field = Assert.IsType<TItem.Field>(Assert.Single(items));
        Assert.Equal("hws", field.Spec);
    }

    [Fact]
    public void Quoted_sep()
    {
        var items = Template.Parse("{vals:', '}");
        var field = Assert.IsType<TItem.Field>(Assert.Single(items));
        Assert.Equal("', '", field.Spec);
    }

    [Fact]
    public void Rejects_legacy_named_specs()
    {
        Assert.Throws<TemplateException>(() => Template.Parse("{xs:nl}"));
        Assert.Throws<TemplateException>(() => Template.Parse("{xs:ws}"));
        Assert.Throws<TemplateException>(() => Template.Parse("{xs:}"));
        Assert.Throws<TemplateException>(() => Template.Parse("{n?}"));
        Assert.Throws<TemplateException>(() => Template.Parse("{_}"));
    }

    [Fact]
    public void Literal_tilde_is_written_double()
    {
        var items = Template.Parse("x~~{n}");
        Assert.Equal(2, items.Count);
        var lit = Assert.IsType<TItem.Lit>(items[0]);
        Assert.Equal("x~", lit.Text);
    }

    [Fact]
    public void Card_hws_sep_like_scala()
    {
        var card = "41 48 83 | 1  2".Parse<SpaceCard>();
        Assert.Equal([41, 48, 83], card.Win);
        Assert.Equal([1, 2], card.You);
    }

    [Fact]
    public void Crlf_blank_line_matches_blocks_literal()
    {
        var input = "47|53\r\n97|13\r\n\r\n75,47,61";
        var parsed = input.Parse<QueueSample>();
        Assert.Equal(2, parsed.Rules.Count);
        Assert.Equal([75, 47, 61], parsed.Prints[0]);
    }

    [Fmt("{win:hws} | {you:hws}")]
    public sealed record SpaceCard(List<int> Win, List<int> You);

    [Fmt("{before}|{after}")]
    public readonly record struct Rule(int Before, int After);

    [Fmt("{rules:line}\n\n{prints:line}")]
    public sealed record QueueSample(HashSet<Rule> Rules, List<List<int>> Prints);
}
