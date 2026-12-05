using System.Text.RegularExpressions;
using McKeyLib.AocParse;
using McKeyLib.Geometry;

namespace McKeyLib.Tests.AocParse;

public class ProtocolTests
{
    [Fact]
    public void ParseExact_is_leftover_on_normalized_window()
    {
        Assert.Equal(42, AoCParser.Int.RunExact("42"));
        Assert.True(AoCParser.Int.ParseExact("42\n").IsErr);
        Assert.Equal([42], "42\n".Parse<List<int>>());
        Assert.True("42\n".ParseOrError<int>().IsOk);
        Assert.Equal([42], AoCParser.Int.Lines().RunExact("42\n"));
    }

    [Fact]
    public void Malformed_collection_is_committed_attempt_restores()
    {
        var list = AoCParser.Int.SepBy(",");
        var c = new Cursor("1,x");
        Assert.True(list.ParseFrom(c).IsErr);
        Assert.Equal(0, c.AbsolutePos);
        Assert.True(list.Opt().ParseFrom(new Cursor("1,x")).IsErr);
        Assert.True(AoCParser.Either(list, AoCParser.Pure(new List<int> { 0 })).Parse("1,x").IsErr);
        Assert.Null(list.Attempt().Opt().ParseFrom(new Cursor("1,x")).GetOrThrow());
        Assert.Equal(
            [0],
            AoCParser.Either(list.Attempt(), AoCParser.Pure(new List<int> { 0 }))
                .ParseFrom(new Cursor("1,x"))
                .GetOrThrow());

        var overflow = "1,2147483648";
        Assert.True(list.Opt().Parse(overflow).IsErr);
        Assert.Null(list.Attempt().Opt().ParseFrom(new Cursor(overflow)).GetOrThrow());
    }

    [Fact]
    public void Cut_makes_even_empty_failure_committed()
    {
        var p = AoCParser.Either(AoCParser.Lit("foo").Cut(), AoCParser.Lit("bar"));
        Assert.True(p.Parse("bar").IsErr);
        Assert.True(AoCParser.Either(AoCParser.Lit("foo"), AoCParser.Lit("bar")).Parse("bar").IsOk);
    }

    [Fact]
    public void Zip_thenKeep_keepThen_between()
    {
        var pair = AoCParser.Int.KeepThen(AoCParser.Lit(",")).Zip(AoCParser.Int);
        Assert.Equal((3, 4), pair.Run("3,4"));
        Assert.Equal(7, AoCParser.Int.KeepThen(AoCParser.Lit("x")).Run("7x"));
        Assert.Equal(9, AoCParser.Lit("x").ThenKeep(AoCParser.Int).Run("x9"));
        Assert.Equal(8, AoCParser.Int.Between(AoCParser.Lit("("), AoCParser.Lit(")")).Run("(8)"));
        Assert.True(AoCParser.Int.Between(AoCParser.Lit("("), AoCParser.Lit(")")).Parse("8").IsErr);
        Assert.True(pair.Opt().ParseFrom(new Cursor("3,x")).IsErr);
    }

    [Fact]
    public void Int_overflow_is_committed()
    {
        const string overflow = "2147483648";
        Assert.True(AoCParser.Int.Parse(overflow).IsErr);
        Assert.True(AoCParser.Int.Opt().ParseFrom(new Cursor(overflow)).IsErr);
        Assert.True(AoCParser.Either(AoCParser.Int, AoCParser.Word.Map(_ => 0)).Parse(overflow).IsErr);
        var c = new Cursor(overflow);
        Assert.True(AoCParser.Int.ParseFrom(c).IsErr);
        Assert.Equal(overflow.Length, c.AbsolutePos);
    }

    [Fact]
    public void Boolean_unknown_word_is_committed()
    {
        Assert.True(AoCParser.Boolean.Opt().ParseFrom(new Cursor("truth")).IsErr);
        Assert.True(AoCParser.Either(AoCParser.Boolean, AoCParser.Pure(false)).Parse("truth").IsErr);
        Assert.True(AoCParser.Boolean.Opt().Parse("").IsOk);
    }

    [Fact]
    public void ParseError_path_joins_index_without_dot()
    {
        var err = new ParseError("bad").InField("cnt").InField("[2]").InField("rounds");
        Assert.Equal("rounds[2].cnt", err.Path);
    }

    [Fact]
    public void Detached_ParseError_has_no_fake_position()
    {
        Assert.Equal("parse error: bad value", new ParseError("bad value").ToString());
        Assert.Equal("parse error (n): bad value", new ParseError("bad value").InField("n").ToString());
        var empty = new Cursor("").Error("expected Int");
        Assert.Contains("1:1", empty.ToString());
        Assert.Contains("expected Int", empty.ToString());
    }

    [Fact]
    public void Cursor_restore_cannot_move_left_of_base()
    {
        var sub = new Cursor("abcdef").Window(2, 6);
        Assert.Throws<ArgumentOutOfRangeException>(() => sub.Restore(0));
        sub.Restore(2);
        Assert.Equal(2, sub.AbsolutePos);
    }

    [Fact]
    public void Empty_takeUntil_stop_is_rejected()
    {
        Assert.True(new Cursor("abc").TakeUntilWindow("").IsErr);
        Assert.True(AoCParser.ValueUntil("", AoCParser.Int).Parse("42").IsErr);
    }

    [Fact]
    public void Empty_typed_separator_is_rejected()
    {
        var err = AoCParser.Int.SepBy(new Sep.Exact("")).Parse("123").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("empty separator", err!.Message);
    }

    [Fact]
    public void SepBy1_lines1_blocks1_on_empty_are_empty_failures()
    {
        var one = AoCParser.Either(AoCParser.Int.SepBy1(","), AoCParser.Pure(new List<int> { 0 }));
        Assert.Equal([0], one.Run(""));
        var lines = AoCParser.Either(AoCParser.Int.Lines1(), AoCParser.Pure(new List<int> { -1 }));
        Assert.Equal([-1], lines.Run(""));
        var blocks = AoCParser.Either(AoCParser.Int.Blocks1(), AoCParser.Pure(new List<int> { -2 }));
        Assert.Equal([-2], blocks.Run(""));
        Assert.Equal([1, 2], AoCParser.Int.SepBy1(",").Run("1,2"));
    }

    [Fact]
    public void Char_always_consumes_one_character()
    {
        Assert.True(AoCParser.Char.Opt().Parse("").IsOk);
        Assert.Equal('x', AoCParser.Char.Opt().Parse("x").GetOrThrow());
        var onlyA = AoCParser.From<char>(c =>
            AoCParser.Char.ParseFrom(c).FlatMap(ch =>
                ch == 'a'
                    ? Parsed<char>.Success(ch)
                    : Parsed<char>.Fail(c.Error($"expected 'a', got '{ch}'"))));
        Assert.True(onlyA.Opt().ParseFrom(new Cursor("b")).IsErr);
        Assert.True(onlyA.Opt().Parse("").IsOk);
    }

    [Fact]
    public void Cursor_preview_escapes_control_characters()
    {
        Assert.Equal("\"a\\nb\"", Cursor.Preview("a\nb"));
        Assert.Equal("\"a\\t\\\"\\\\\"", Cursor.Preview("a\t\"\\"));
        Assert.Contains("\\u0001", Cursor.Preview("\u0001"));
    }

    [Fact]
    public void Cursor_charAt_stays_inside_window()
    {
        var sub = new Cursor("abcdef").Window(2, 6);
        Assert.Equal('c', sub.CharAt(0));
        Assert.Equal('f', sub.CharAt(sub.Remaining - 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => sub.CharAt(sub.Remaining));
        Assert.Throws<ArgumentOutOfRangeException>(() => sub.CharAt(-1));
    }

    [Fact]
    public void Cursor_peek_does_not_overflow_advance_is_strict()
    {
        var c = new Cursor("abc");
        c.Advance(1);
        Assert.Equal("bc", c.Peek(int.MaxValue));
        Assert.Equal("", c.Peek(-3));
        Assert.Throws<ArgumentOutOfRangeException>(() => c.Advance(c.Remaining + 1));
        c.Advance(c.Remaining);
        Assert.True(c.IsEmpty);
    }

    [Fact]
    public void Cursor_constructor_rejects_invalid_window() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Cursor("ab", 5, 1));

    [Fact]
    public void Regex_is_anchored_at_current_position()
    {
        var hex = AoCParser.Regex("[0-9a-fA-F]+", "hex");
        Assert.Equal("dead", hex.Run("dead"));
        Assert.True(hex.ParseFrom(new Cursor("zzdead")).IsErr);
        Assert.Equal(["dead"], AoCParser.Extract(new Regex("[0-9a-fA-F]+"), AoCParser.Rest).Run("zzdead").Select(r => r.Value));
        Assert.Equal("ff", AoCParser.Lit("0x").ThenKeep(hex).Run("0xff"));
        var asStar = AoCParser.Regex("a*", "as");
        Assert.True(asStar.ParseFrom(new Cursor("bbb")).IsErr);
        Assert.Null(asStar.Opt().ParseFrom(new Cursor("bbb")).GetOrThrow());
    }

    [Fact]
    public void Extract_rejects_zero_width_match()
    {
        var err = AoCParser.Extract(new Regex(@"\d*"), AoCParser.Int).Parse("a1").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Contains("empty string", err!.Message);
        var c = new Cursor("a1");
        Assert.True(AoCParser.Extract(new Regex(@"\d*"), AoCParser.Int).ParseFrom(c).IsErr);
        Assert.Equal(0, c.AbsolutePos);
    }

    [Fact]
    public void ValueUntil_consumes_stop_even_on_fragment_failure()
    {
        var c = new Cursor("xx|rest");
        Assert.True(AoCParser.ValueUntil("|", AoCParser.Int).ParseFrom(c).IsErr);
        Assert.Equal(3, c.AbsolutePos);
        Assert.Equal("rest", c.Rest);
    }

    [Fact]
    public void Validate_attaches_semantic_error_to_token_start()
    {
        var turn = AoCParser.Regex(@"[LR]\d+", "turn").Validate(s =>
        {
            if (s.Length < 2 || !int.TryParse(s[1..], out var n))
                return Result<int>.Fail("invalid turn");
            return Result<int>.Success(s[0] == 'L' ? -n : n);
        });
        Assert.Equal(-12, turn.Run("L12"));
        Assert.Equal(4, turn.Run("R4"));
        var positive = AoCParser.Int.Validate(n =>
            n > 0 ? Result<int>.Success(n) : Result<int>.Fail("must be positive"));
        var err = positive.Parse("-4").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Equal("must be positive", err!.Message);
        Assert.Equal(1, err.Col);
        Assert.NotNull(err.Source);
    }

    [Fact]
    public void Emap_positions_detached_error_at_token_start()
    {
        var parser = AoCParser.Regex(@"\d+", "number").EMap(_ =>
            Parsed<int>.Fail(new ParseError("semantic failure")));
        var c = new Cursor("xx42yy");
        c.Advance(2);
        var err = parser.ParseFrom(c).ErrorOrNull();
        Assert.NotNull(err);
        Assert.Equal(c.Origin, err!.Source);
        Assert.Equal(2, err.Offset);
        Assert.Equal(3, err.Col);
        Assert.Equal(4, c.AbsolutePos);
    }

    [Fact]
    public void Either_flattens_nested_expected_one_of()
    {
        var a = AoCParser.From<int>(c => Parsed<int>.Fail(c.Error("expected A")));
        var b = AoCParser.From<int>(c => Parsed<int>.Fail(c.Error("expected B")));
        var c0 = AoCParser.From<int>(c => Parsed<int>.Fail(c.Error("expected C")));
        var err = AoCParser.Either(AoCParser.Either(a, b), c0).Parse("x").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Equal("expected one of: A | B | C", err!.Message);
        Assert.DoesNotContain("one of: one of:", err.Message);
    }

    [Fact]
    public void Either_does_not_merge_semantic_error_into_expected_one_of()
    {
        var expected = AoCParser.From<int>(c => Parsed<int>.Fail(c.Error("expected identifier")));
        var semantic = AoCParser.From<int>(c => Parsed<int>.Fail(c.Error("invalid Int: 999999999999")));
        var err = AoCParser.Either(expected, semantic).Parse("x").ErrorOrNull();
        Assert.NotNull(err);
        Assert.Equal("invalid Int: 999999999999", err!.Message);
        Assert.DoesNotContain("one of", err.Message);
    }

    [Fact]
    public void Incomplete_double_exponent_is_not_consumed()
    {
        var c = new Cursor("1e+");
        Assert.Equal(1.0, AoCParser.Double.ParseFrom(c).GetOrThrow());
        Assert.Equal("e+", c.Rest);
    }

    [Fact]
    public void Words_and_csv_short_names()
    {
        Assert.Equal([1, 2, 3], AoCParser.Int.Words().Run("1  2  3"));
        Assert.Equal([1, 2, 3], AoCParser.Int.Csv().Run("1, 2, 3"));
        Assert.Equal(
            [[1, 2], [3, 4]],
            AoCParser.Int.Words().Lines().Run("1 2\n3 4"));
        Assert.Equal([Dir.N, Dir.E, Dir.S, Dir.W], AoCParser.Dir.Glued().Run("^>v<"));
    }

    [Fact]
    public void Blank_extra_LFs_are_one_separator()
    {
        const string text = "a\n\n\n\nb";
        var blank = Sep.SplitRanges(text, 0, text.Length, new Sep.Blank(false));
        Assert.Equal([(0, 1), (5, 6)], blank);
        var exact = Sep.SplitRanges(text, 0, text.Length, new Sep.Exact("\n\n"));
        Assert.Equal([(0, 1), (3, 3), (5, 6)], exact);
    }
}
