using Snip.Fzf.Options;
using Snip.Fzf.Query;

namespace Snip.Fzf.Filter;

// Every expected output and exit code was measured with the pinned fzf 0.76.0 in --filter mode on 2026-12-21.
[TestClass]
public sealed class FzfFieldTemplateTests
{
    private const string Fields = "a:b:c\nd::f\ng\n";
    private const string HeaderAndCandidates = "h:1\nh:2\na:3\nb:4\n";

    [TestMethod]
    [DataRow("{n}", "0\n1\n2\n")]
    [DataRow("{n}:{1}-{2}-{3}", "0:a-b-c\n1:d--f\n2:g--\n")]
    [DataRow("{2}", "b\n\n\n")]
    [DataRow("{1}:", "a\nd\ng\n")]
    [DataRow("{-1}|{-2}", "c|b\nf|\ng|\n")]
    [DataRow("<{2..}><{..2}><{..}><{-2..-1}>", "<b:c><a:b><a:b:c><b:c>\n<:f><d:><d::f><:f>\n<><g><g><g>\n")]
    [DataRow("<{1,3}><{3,1}><{9}>", "<a:c><ca><>\n<d:f><fd><>\n<g><g><>\n")]
    [DataRow("{1}{q}{}{x}{+}{+1}{*1}", "a{q}{}{x}{+}{+1}{*1}\nd{q}{}{x}{+}{+1}{*1}\ng{q}{}{x}{+}{+1}{*1}\n")]
    [DataRow("{1} \\{2} {{3}} \\n \\\\{1}", "a \\b {c} \\n \\\\a\nd \\ {f} \\n \\\\d\ng \\ {} \\n \\\\g\n")]
    [DataRow("{0}{1}{1,}{,}{.}{-}{1..2..3}{1-2}", "a\nd\ng\n")]
    [DataRow("{01}{-0}{1....2}{1...2}{0..1}{1..0}", "a\nd\ng\n")]
    [DataRow("{2147483648}{-9999999999}{99999999999999999999}{1}", "a\nd\ng\n")]
    [DataRow("{n}<{-3..1}><{-1..-2}><{1..-1}>", "0<><><a:b:c>\n1<><><d::f>\n2<><><g>\n")]
    [DataRow("<{-2..}>", "<b:c>\n<:f>\n<g>\n")]
    [DataRow("{ 1}{1}{N}", "{ 1}a{N}\n{ 1}d{N}\n{ 1}g{N}\n")]
    public async Task RunAsync_AcceptNthTemplate_PrintsTheFilledTemplate(string template, string expected)
    {
        FzfFilterSettings settings = new() { AcceptNthTemplate = FzfFieldTemplate.Parse(template), Delimiter = FzfFieldDelimiter.FromOption(":") };

        (int _, string output) = await FzfFilterRun.RunAsync(Fields, string.Empty, settings);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow(null, "  a  b c  \n", "<{1}><{2}><{3}><{1..2}>", "<a><b><c><a  b>\n")]
    [DataRow(null, "a b\n", "{1}  ", "a\n")]
    [DataRow("::", "a::b::c\n", "<{1}><{2}><{3}><{..2}>", "<a><b><c><a::b>\n")]
    [DataRow("[0-9]+", "a1b22c\n", "<{1}><{2}><{3}><{..2}>", "<a><b><c><a1b>\n")]
    [DataRow("[0-9]+", "a1b22c\n", "{2}22", "b\n")]
    [DataRow("\\t", "a\tb\tc\n", "<{1}><{2}>", "<a><b>\n")]
    public async Task RunAsync_AcceptNthTemplateWithADelimiter_StripsItFromEachPlaceholderAndTheEnd(string? delimiter, string input, string template, string expected)
    {
        FzfFilterSettings settings = new() { AcceptNthTemplate = FzfFieldTemplate.Parse(template), Delimiter = FzfFieldDelimiter.FromOption(delimiter) };

        (int _, string output) = await FzfFilterRun.RunAsync(input, string.Empty, settings);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("", 1, null, "1h\n2a\n3b\n")]
    [DataRow("b", 1, null, "3b\n")]
    [DataRow("b", 0, 1, "3b\n")]
    [DataRow("", 0, 2, "2a\n3b\n")]
    public async Task RunAsync_RecordIndexPlaceholder_CountsHeaderLinesAndTheRecordsTailDrops(string query, int headerLines, int? tail, string expected)
    {
        FzfFilterSettings settings = new()
        {
            AcceptNthTemplate = FzfFieldTemplate.Parse("{n}{1}"),
            Delimiter = FzfFieldDelimiter.FromOption(":"),
            HeaderLines = headerLines,
            Tail = tail,
        };

        (int _, string output) = await FzfFilterRun.RunAsync(HeaderAndCandidates, query, settings);

        Assert.AreEqual(expected, output);
    }

    [TestMethod]
    [DataRow("{n}-{1}", "'0-a", "a:b:c\n")]
    [DataRow("{n}-{1}  ", "0-a$", "a:b:c\n")]
    [DataRow("{1}zz{2}", "zz", "d::f\ng\na:b:c\n")]
    [DataRow("<{1}><{2..}><{1,3}><{9}>", "^<a><b:c><a:c><>$", "a:b:c\n")]
    [DataRow("{1}:", "^a:$", "a:b:c\n")]
    [DataRow("{1}", "'b", "")]
    public async Task RunAsync_WithNthTemplate_MatchesTheFilledTemplateAndPrintsTheWholeLine(string template, string query, string expected)
    {
        FzfFilterSettings settings = new() { WithNthTemplate = FzfFieldTemplate.Parse(template), Delimiter = FzfFieldDelimiter.FromOption(":") };

        (int exitCode, string output) = await FzfFilterRun.RunAsync(Fields, query, settings);

        Assert.AreEqual(expected, output);
        Assert.AreEqual(expected.Length == 0 ? 1 : 0, exitCode);
    }

    [TestMethod]
    [DataRow("a:\u001b[44mb  \u001b[0m:c\n", "{2}x\u001b[44m  ", "'b\\ \\ x$", 0)]
    [DataRow("\u001b[44ma:b\n", "{2} ", "'b\\ $", 0)]
    [DataRow("a:b\n", "{2} ", "'b\\ $", 1)]
    [DataRow("a:b\n", "{2}\u001b[44m ", "'b\\ $", 0)]
    [DataRow("ab\n", "\u001b[44m{1} ", "'b\\ $", 0)]
    [DataRow("a:ab\n", "\u001b[44m{2} ", "'b\\ $", 1)]
    public async Task RunAsync_AnsiWithNthTemplate_CarriesColoursBetweenTheTemplateAndItsFields(string input, string template, string query, int expectedExitCode)
    {
        FzfFilterSettings settings = new() { Ansi = true, WithNthTemplate = FzfFieldTemplate.Parse(template), Delimiter = FzfFieldDelimiter.FromOption(":") };

        (int exitCode, string _) = await FzfFilterRun.RunAsync(input, query, settings);

        Assert.AreEqual(expectedExitCode, exitCode);
    }

    [TestMethod]
    public void FromSelection_AbsentOrRanges_IsNoTemplate()
    {
        Assert.IsNull(FzfFieldTemplate.FromSelection(null));
        Assert.IsNull(FzfFieldTemplate.FromSelection(new FzfFieldSelection("1", [new FzfFieldRange(1, 1)])));
    }

    [TestMethod]
    public async Task FromSelection_Template_FillsItsExpression()
    {
        FzfFilterSettings settings = new() { AcceptNthTemplate = FzfFieldTemplate.FromSelection(new FzfFieldSelection("{1}x", null)) };

        (int _, string output) = await FzfFilterRun.RunAsync("a b\n", string.Empty, settings);

        Assert.AreEqual("ax\n", output);
    }
}
