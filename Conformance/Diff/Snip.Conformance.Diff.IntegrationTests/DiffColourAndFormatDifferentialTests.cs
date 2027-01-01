namespace Snip.Conformance.Diff;

/// <summary><c>--color</c>, <c>--palette</c>, <c>-D</c> and the group and line formats.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffColourAndFormatDifferentialTests : DiffDifferentialCases
{
    private static readonly string Old = Lines("a b c d e f . k");
    private static readonly string New = Lines("a B c e f g h . . k") + "tail";

    [TestMethod]
    [DataRow("--color=always")]
    [DataRow("--color=always", "-u")]
    [DataRow("--color=always", "-c")]
    [DataRow("--color=always", "-p", "-c")]
    [DataRow("--color=always", "-U1", "-F", "^")]
    [DataRow("--color=always", "-c", "--suppress-blank-empty")]
    [DataRow("--color=always", "-t", "-T")]
    [DataRow("--color=always", "-y", "-W", "30")]
    [DataRow("--color=always", "-y", "-W", "30", "--left-column")]
    [DataRow("--color=always", "-y", "-W", "30", "--suppress-common-lines")]
    [DataRow("--color=always", "-y", "-W", "30", "-B")]
    [DataRow("--color=always", "-e")]
    [DataRow("--color=always", "-f")]
    [DataRow("--color=always", "-n")]
    [DataRow("--color=always", "-q")]
    [DataRow("--color=always", "-u", "--label=A", "--label=B")]
    [DataRow("--color")]
    [DataRow("--color=auto", "-u")]
    [DataRow("--color=never")]
    [DataRow("--color=always", "--color=never")]
    [DataRow("--color=bogus")]
    [DataRow("--color=")]
    [DataRow("--color=ALWAYS", "-u")]
    [DataRow("--palette=zz")]
    public async Task Colour_MatchesDiff(params string[] options) => await BothWays(Old, New, options);

    [TestMethod]
    [DataRow("rs=7:hd=2:ad=3:de=4:ln=5")]
    [DataRow("ad=1;4;38;5;200::de=:")]
    [DataRow("lc=<:rc=>:ec=1")]
    [DataRow("ad=\\101x:de=\\x4G:ln=\\a\\b\\e\\f\\n\\r\\t\\v\\_\\?\\q\\:")]
    [DataRow("ad=^?^a^Z^[:de=\\1010:ln=1=2")]
    [DataRow("zz")]
    [DataRow("a=1")]
    [DataRow("ad")]
    [DataRow("adx=1")]
    [DataRow("xx=1")]
    [DataRow("ad=7:xx=1:de=5")]
    [DataRow("ad=^1")]
    [DataRow("ad=1\\")]
    [DataRow("")]
    public async Task Palettes_MatchDiff(string palette)
    {
        await BothWays(Old, New, ["--color=always", $"--palette={palette}", "-u"]);
        await BothWays(Old, New, ["--color=always", $"--palette={palette}", "-y", "-W", "20"]);
    }

    [TestMethod]
    [DataRow("-D", "NEW")]
    [DataRow("--ifdef=NEW")]
    [DataRow("-D", "%dn")]
    [DataRow("-D", "A", "-B")]
    [DataRow("-D", "A", "-w", "-s")]
    [DataRow("-D", "A", "-t")]
    [DataRow("-D", "A", "--color=always")]
    [DataRow("--old-group-format=[O%<]")]
    [DataRow("--new-group-format=[N%>]")]
    [DataRow("--old-group-format=[O%<]", "--new-group-format=[N%>]")]
    [DataRow("--changed-group-format=[C%<|%>|%=]", "--old-group-format=[O%<]")]
    [DataRow("--unchanged-group-format=(%=|%<|%>)", "--old-line-format=o%L", "--new-line-format=n%L", "--unchanged-line-format=u%L")]
    [DataRow("--unchanged-group-format=[%df,%dl,%dm,%de,%dn|%dF,%dL,%dM,%dE,%dN]", "--changed-group-format=(%df,%dl,%dm,%de,%dn|%dF,%dL,%dM,%dE,%dN)")]
    [DataRow("--changed-group-format=%(n=0?zero:nz)%(N=2?two:other)%(1=1?y:n)%(007=7?o)%(x=1?a:b)%(-1=1?a:b)")]
    [DataRow("--changed-group-format=%(e=m?%(N=1?A:B):%(M=0?C:D))%(n=0?a%:b)c:d)%(N=2?%%:%>):)")]
    [DataRow("--changed-group-format=%(n=2?a:b|%<")]
    [DataRow("--changed-group-format=%(99999999999999999999=1?a:b)%q%L%l%d%dq%")]
    [DataRow("--changed-group-format=%3.2df|%-4xE|%03on|%XN|%.da|%.0dn|%--3dn|%-03dn")]
    [DataRow("--line-format=%dn:%L")]
    [DataRow("--line-format=<%l>")]
    [DataRow("--line-format=%<%>%=%q%c%5%df%+dn%#xn%sn%*dn%(1=1?a:b)%ldn%in%%")]
    [DataRow("--old-line-format=<%3dn|%-3dn|%03dn|%.2dn|%5.3dn|%xn|%on|%Xn>")]
    [DataRow("--unchanged-line-format=", "--old-line-format=-%L", "--new-line-format=+%L")]
    [DataRow("--line-format=x %L", "--suppress-blank-empty", "-T")]
    [DataRow("--line-format=%L", "-t", "--tabsize=3")]
    [DataRow("--line-format=%L", "-B")]
    [DataRow("--changed-group-format=%<", "--line-format=x")]
    [DataRow("--line-format=%L", "--color=always", "--palette=zz")]
    [DataRow("-D", "A", "-q")]
    [DataRow("-D", "A", "-D", "B")]
    [DataRow("-D", "A", "--changed-group-format=x")]
    [DataRow("--unchanged-group-format=x", "-D", "A")]
    [DataRow("--new-group-format=x", "--ifdef=A")]
    [DataRow("--old-group-format=x", "--old-group-format=y")]
    [DataRow("--line-format=x", "--old-line-format=y")]
    [DataRow("--old-line-format=y", "--line-format=x")]
    [DataRow("--line-format=%L", "-u")]
    [DataRow("-D", "A", "-y")]
    public async Task Formats_MatchDiff(params string[] options) => await BothWays(Old, New, options);

    // The pinned Windows build writes some two thousand million blanks or noughts for these, so only Linux's answer is snip's.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    public async Task WidthsPastTheLargestInteger_MatchDiff() =>
        await BothWays(Old, New, ["--changed-group-format=%99999999999999999999dn|%2147483648dn|%.2147483648dn|"]);

    // The pinned Windows build takes quotes out of its command line, so no format that holds one can be given to it.
    [TestMethod]
    [OSCondition(ConditionMode.Exclude, OperatingSystems.Windows)]
    [DataRow("--changed-group-format=%c'x'%c':'%c'\\101'%c'\\0'%c'\\777'%c'\"'")]
    [DataRow("--line-format=%c'\\''%c'''%c'ab'%c'\\1234'%c'\\8'%c'%'%L")]
    [DataRow("--changed-group-format=%'dl|%0'-5df")]
    public async Task DirectivesWithQuotes_MatchDiff(string option) => await BothWays(Old, New, [option]);

    [TestMethod]
    public async Task EmptyAndSameFiles_MatchDiff()
    {
        foreach ((string old, string @new) in new[]
        {
            (string.Empty, "\n"), ("\n", string.Empty), (string.Empty, string.Empty), ("a\nb\n", "a\nb\n"), ("a\n\nb\n", "a\nb\n"),
            ("x\nb", "x\nc\n"), ("x\n\nk\ny\n", "x\nk\nY\n"),
        })
        {
            FixtureTreeBuilder files = Files(old, @new);
            await AssertMatchesDiffAsync(files, "-D", "A", "old", "new");
            await AssertMatchesDiffAsync(files, "-B", "--unchanged-group-format=(%df-%dl,%dF-%dL %=)", "-s", "old", "new");
            await AssertMatchesDiffAsync(files, "-D", "A", "-s", "old", "old");
            await AssertMatchesDiffAsync(files, "-y", "-W", "20", "-s", "old", "old");
            await AssertMatchesDiffAsync(files, "--line-format=%l|", "old", "new");
        }
    }

    [TestMethod]
    [DataRow("-D", "A")]
    [DataRow("--line-format=%L", "-q")]
    public async Task FormatsOnDirectories_MatchDiff(params string[] options)
    {
        FixtureTreeBuilder tree = new FixtureTreeBuilder().AddFile("d1/a", "1\n").AddFile("d2/a", "2\n");

        await AssertMatchesDiffAsync(tree, [.. options, "d1", "d2"]);
        await AssertMatchesDiffAsync(tree, [.. options, "d1", "d1"]);
        await AssertMatchesDiffAsync(tree, [.. options, "d1", "d2/a"]);
    }

    [TestMethod]
    public async Task ColourInDirectoriesAndOfBinaryFiles_MatchesDiff()
    {
        FixtureTreeBuilder tree = new FixtureTreeBuilder()
            .AddFile("d1/a", "1\n").AddFile("d2/a", "2\n").AddFile("d1/b", "1\n").AddFile("d2/b", "2\n")
            .AddFile("d1/only", "1\n").AddFile("d1/z", "\0").AddFile("d2/z", "\0\u0001");

        await AssertMatchesDiffAsync(tree, "-r", "--color=always", "d1", "d2");
        await AssertMatchesDiffAsync(tree, "-ru", "--color=always", "--palette=ad=7:xx=1", "d1", "d2");
    }

    private async Task BothWays(string old, string @new, string[] options)
    {
        await AssertMatchesDiffAsync(Files(old, @new), [.. options, "old", "new"]);
        await AssertMatchesDiffAsync(Files(old, @new), [.. options, "new", "old"]);
    }
}
