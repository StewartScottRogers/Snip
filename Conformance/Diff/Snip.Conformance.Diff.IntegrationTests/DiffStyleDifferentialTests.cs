namespace Snip.Conformance.Diff;

/// <summary>The context format, the editor scripts, the headings and the way lines are written.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffStyleDifferentialTests : DiffDifferentialCases
{
    private const string Code =
        "int main(int argc, char **argv) /* a comment that goes on */   \n{\n  a;\n  b;\n  c;\n  d;\n  e;\n}\n_x\n  1\n  2\n"
        + "  3\n  4\n  5\n  6\n$y\t\n  1\n  2\n  3\n  4\n\t  indented {\n\n  7\n  8\n  9\n  10\n";

    private static readonly string Changed = Code
        .Replace("  d;", "  D;", StringComparison.Ordinal)
        .Replace("  5\n", "  V\n", StringComparison.Ordinal)
        .Replace("  3\n  4\n\t", "  3\n  IV\n\t", StringComparison.Ordinal)
        .Replace("  9\n", "  IX\n", StringComparison.Ordinal);

    [TestMethod]
    [DataRow("-c")]
    [DataRow("-C0")]
    [DataRow("-C1")]
    [DataRow("-C", " +2")]
    [DataRow("--context")]
    [DataRow("--context=")]
    [DataRow("--context=9")]
    [DataRow("--unified=")]
    [DataRow("-C1", "-c")]
    [DataRow("-c", "-C0")]
    [DataRow("-2")]
    [DataRow("-c", "-2")]
    [DataRow("-u", "-0")]
    [DataRow("-U4", "-2")]
    [DataRow("-C1", "-5")]
    [DataRow("-1", "-c", "-2")]
    [DataRow("-u12")]
    [DataRow("-p")]
    [DataRow("-p", "-u")]
    [DataRow("-p", "-U0")]
    [DataRow("-p", "-C1")]
    [DataRow("-p", "--normal")]
    [DataRow("-p", "-2")]
    [DataRow("-F", "^")]
    [DataRow("-F", "{", "-u")]
    [DataRow("-F", "{", "-p", "-C1")]
    [DataRow("-F", "^$", "-U0")]
    [DataRow("-F", "^ *$", "-c")]
    [DataRow("-F", "(", "-u")]
    [DataRow("-F", "indented\\|x\\b", "-U1")]
    [DataRow("--show-function-line=\\(in\\)\\1*t", "-U0")]
    [DataRow("--show-function-line=\\<a\\>", "-U0")]
    public async Task ContextAndHeadings_MatchDiff(params string[] options) => await BothWays(Code, Changed, options);

    // The ends of the two files differ in whether they have a newline, and one is empty.
    [TestMethod]
    [DataRow("-c")]
    [DataRow("-C0")]
    [DataRow("-e")]
    [DataRow("-f")]
    [DataRow("-n")]
    public async Task EmptyAndIncompleteFiles_MatchDiff(string option)
    {
        foreach ((string old, string @new) in new[]
        {
            ("a\nb\n", "x\na\nb"), ("a\nb\n", string.Empty), (string.Empty, "a\nb\n"), ("x\nnonl", "y\nnonl"),
            ("x\nnonl", "x\nnonl\n"), ("a\nb\nc", "a\nb\nc\nd\n"), ("x\nnonl", "x\nnonl"), ("a\n", "a\n"), ("q", "a\nq"),
        })
        {
            await AssertMatchesDiffAsync(Files(old, @new), option, "old", "new");
            await AssertMatchesDiffAsync(Files(old, @new), option, "-s", "old", "new");
        }
    }

    [TestMethod]
    [DataRow("-e")]
    [DataRow("--ed")]
    [DataRow("-f")]
    [DataRow("-n")]
    [DataRow("--rcs", "-p")]
    public async Task Scripts_MatchDiff(params string[] options)
    {
        await BothWays("a\nb\nc\nd\ne\nf\n", "a\n.\nc\ne\nf\n.\n..\ng\n", options);
        await BothWays("a\n.\n.\nb\n", "x\n", options);
        await BothWays(Code, Changed, options);
    }

    [TestMethod]
    [DataRow("-e", "-f")]
    [DataRow("-n", "--normal")]
    [DataRow("-c", "-u")]
    [DataRow("-C", "x")]
    [DataRow("--horizon-lines=x")]
    [DataRow("--tabsize=0")]
    [DataRow("--tabsize=99999999999999999999")]
    [DataRow("--tabsize=4", "--tabsize=5")]
    [DataRow("-S", "a", "-S", "b")]
    [DataRow("--from-file=old", "--from-file=new")]
    [DataRow("--from-file=old", "--to-file=new")]
    [DataRow("-F", "\\(")]
    [DataRow("-F", "[")]
    [DataRow("-I", "a\\{")]
    [DataRow("-I", "a\\{x\\}")]
    [DataRow("-I", "a\\{2,1\\}")]
    [DataRow("-I", "a\\{40000\\}")]
    [DataRow("-I", "a\\")]
    [DataRow("-I", "[z-a]")]
    [DataRow("-I", "[[:foo:]]")]
    [DataRow("-I", "[[:alpha:]")]
    [DataRow("-I", "\\(a\\)\\2")]
    [DataRow("-I", "a\\)")]
    public async Task Refusals_MatchDiff(params string[] options) =>
        await AssertMatchesDiffAsync(Files("1\n", "2\n"), [.. options, "old", "new"]);

    [TestMethod]
    [DataRow("-t")]
    [DataRow("-T")]
    [DataRow("-tT")]
    [DataRow("--suppress-blank-empty")]
    [DataRow("--suppress-blank-empty", "-T")]
    [DataRow("-t", "--tabsize=3")]
    [DataRow("-T", "--tabsize=4")]
    [DataRow("-t", "--tabsize", "5000")]
    public async Task WrittenLines_MatchDiff(params string[] options)
    {
        const string Old = "a\n\n\tb\tcd\te\n  x\ty\nab\bc\td\r\te\nf\f\tg\v\th\n\u007f\t\u0001\tx\n";
        const string New = "a\n\n\tb\tCD\te\n  x\ty\n\n\tz\n";

        foreach (string format in new[] { "--normal", "-c", "-u", "-e", "-n" })
        {
            await AssertMatchesDiffAsync(Files(Old, New), [.. options, format, "old", "new"]);
        }
    }

    // What takes a column differs between the pinned builds and between the locales.
    [TestMethod]
    [DataRow("C")]
    [DataRow("C.UTF-8")]
    public async Task ExpandedTabsBeyondAscii_MatchDiff(string locale)
    {
        DiffRunCase run = new(Files("\u00e9\tz\n\u65e5\tz\ne\u0301\tz\n\ud83d\ude00\tz\n", "q\n"), Locale: locale);

        await AssertMatchesDiffAsync(run, "-t", "old", "new");
    }

    [TestMethod]
    [DataRow("--horizon-lines=0")]
    [DataRow("--horizon-lines=3")]
    [DataRow("--horizon-lines", "100")]
    [DataRow("-d")]
    [DataRow("--minimal", "-u")]
    [DataRow("--binary", "-u")]
    public async Task HowLinesAreChosen_MatchesDiff(params string[] options)
    {
        foreach ((int seed, int lines, int letters) in new[] { (31, 60, 3), (32, 400, 8), (33, 3000, 12), (34, 20000, 30) })
        {
            Random random = new(seed);
            string old = string.Concat(Enumerable.Range(0, lines).Select(_ => $"{random.Next(letters)}\n"));
            string @new = string.Concat(Enumerable.Range(0, lines).Select(_ => $"{random.Next(letters)}\n"));
            await AssertMatchesDiffAsync(Files(old, @new), [.. options, "old", "new"]);
            await AssertMatchesDiffAsync(Files(old, old.Replace("1\n", "x\n", StringComparison.Ordinal)), [.. options, "old", "new"]);
        }
    }

    // Small files on which -d and --horizon-lines each write other bytes than diff does without them.
    [TestMethod]
    [DataRow("-d", "b a a c", "d a")]
    [DataRow("--horizon-lines=100", "c a", "b c a a")]
    public async Task OptionsThatChangeWhichLinesAreShown_MatchDiff(string option, string old, string @new) =>
        await AssertMatchesDiffAsync(Files(Lines(old), Lines(@new)), option, "old", "new");

    // --binary changes what the Windows build compares: here the files differ in the last newline alone.
    [TestMethod]
    [DataRow("-e")]
    [DataRow("-f")]
    public async Task Binary_MatchesDiff(string script) =>
        await AssertMatchesDiffAsync(Files("x", "x\n"), script, "-q", "--binary", "old", "new");

    private async Task BothWays(string old, string @new, string[] options)
    {
        await AssertMatchesDiffAsync(Files(old, @new), [.. options, "old", "new"]);
        await AssertMatchesDiffAsync(Files(old, @new), [.. options, "new", "old"]);
    }
}
