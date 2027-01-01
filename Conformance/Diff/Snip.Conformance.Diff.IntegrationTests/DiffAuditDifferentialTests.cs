using System.Text;

namespace Snip.Conformance.Diff;

/// <summary>What the audit of <c>snip diff</c> found (BL-1041).</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffAuditDifferentialTests : DiffDifferentialCases
{
    private static FixtureTreeBuilder Tree() => new FixtureTreeBuilder()
        .AddFile("D/b.txt", "1\n").AddFile("E/b.txt", "2\n")
        .AddFile("D/B.other", "1\n").AddFile("D/C", "1\n").AddFile("E/C", "2\n")
        .AddFile("pats", "B.TXT\n")
        .AddFile("a", "1\n").AddFile("b", "2\n").AddFile("sp ace", "1\n")
        .AddFile("F/a/k", string.Empty).AddFile("F/sp ace/k", string.Empty)
        .AddFile("P/m", "1").AddFile("Q/m", "1\n").AddFile("P/n", "1").AddFile("Q/n", "1\n");

    [TestMethod]
    [DataRow("-x", "B.TXT", "--ignore-file-name-case")]
    [DataRow("--ignore-file-name-case", "-x", "B.TXT")]
    [DataRow("--ignore-file-name-case", "-x", "B.TXT", "--no-ignore-file-name-case")]
    [DataRow("--no-ignore-file-name-case", "-x", "B.TXT", "--ignore-file-name-case")]
    [DataRow("-x", "B.TXT", "--ignore-file-name-case", "-x", "c")]
    [DataRow("-X", "pats", "--ignore-file-name-case")]
    [DataRow("--ignore-file-name-case", "-X", "pats", "--no-ignore-file-name-case")]
    public async Task ExclusionsAndTheCaseRule_MatchDiff(params string[] options) =>
        await AssertMatchesDiffAsync(Tree(), [.. options, "D", "E"]);

    [TestMethod]
    [DataRow("--from-file=-", "a", "b")]
    [DataRow("--from-file=-", "b", "a", "b")]
    [DataRow("-s", "--from-file=-", "a", "a")]
    [DataRow("--to-file=-", "a", "b")]
    [DataRow("--to-file=-", "a", "a")]
    [DataRow("-s", "--to-file=-", "a", "b")]
    [DataRow("-s", "--from-file=a", "-", "-")]
    [DataRow("-y", "--to-file=-", "a", "b")]
    public async Task StandardInputForSeveralOperands_MatchesDiff(params string[] arguments) =>
        await AssertMatchesDiffAsync(new DiffRunCase(Tree(), StandardInput: "1\n"), arguments);

    [TestMethod]
    [DataRow("a", "F")]
    [DataRow("F", "a")]
    [DataRow("sp ace", "F")]
    [DataRow("a/x", "b")]
    [DataRow("b", "a/x")]
    [DataRow("a/", "b")]
    [DataRow("a/x/y", "b")]
    [DataRow("-r", "-e", "--label", "L", "P", "Q")]
    [DataRow("-r", "-f", "--label", "L", "P", "Q")]
    [DataRow("--new-group-format=y", "--unchanged-group-format=x", "-D", "N", "a", "b")]
    [DataRow("--old-group-format=y", "--unchanged-group-format=x", "-D", "N", "a", "b")]
    [DataRow("--old-group-format=y", "--new-group-format=x", "-D", "N", "a", "b")]
    [DataRow("-W", "a\\b", "a", "b")]
    public async Task Complaints_MatchDiff(params string[] arguments) => await AssertMatchesDiffAsync(Tree(), arguments);

    [TestMethod]
    [DataRow("a")]
    [DataRow("a", "b", "b")]
    [DataRow("-U", "x", "a", "b")]
    [DataRow("-W", "0", "a", "b")]
    [DataRow("--tabsize=0", "a", "b")]
    [DataRow("--horizon-lines=z", "a", "b")]
    public async Task UsageErrorsInAUtf8Locale_MatchDiff(params string[] arguments) =>
        await AssertMatchesDiffAsync(new DiffRunCase(Tree(), Locale: "C.UTF-8"), arguments);

    [TestMethod]
    public async Task EveryByteAboveAscii_TakesTheColumnsItTakesInDiff()
    {
        List<byte> lines = [];
        for (int value = 0x80; value <= 0xFF; value++)
        {
            lines.AddRange(Encoding.ASCII.GetBytes("123456789012"));
            lines.Add((byte)value);
            lines.AddRange(Encoding.ASCII.GetBytes("345\n"));
        }

        FixtureTreeBuilder fixture = new FixtureTreeBuilder().AddFile("c", [.. lines]).AddFile("e", [.. lines]);

        await AssertMatchesDiffAsync(fixture, "-y", "-t", "-W", "30", "c", "e");
    }
}
