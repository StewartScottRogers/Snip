using System.Text;

namespace Snip.Conformance.Diff;

/// <summary>Contents, operands, options and messages.</summary>
[TestClass]
[TestCategory("Integration")]
public sealed class DiffDifferentialTests : DiffDifferentialCases
{
    [TestMethod]
    [DataRow("a\nb\n", "a\nb\n")]
    [DataRow("a\nb", "a\nb\n")]
    [DataRow("a\nb\nc", "x\nb\nc")]
    [DataRow("a\r\nb\r\n", "a\nb\r\n")]
    [DataRow("", "\n")]
    [DataRow("caf\u00e9\n", "cafe\n")]
    public async Task Contents_MatchDiff(string old, string @new)
    {
        await AssertMatchesDiffAsync(Files(old, @new), "old", "new");
        await AssertMatchesDiffAsync(Files(old, @new), "-u", "old", "new");
    }

    [TestMethod]
    public async Task BytesThatAreNotUtf8_MatchDiff()
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder().AddFile("old", [0xFF, 0xFE, 0x0A]).AddFile("new", [0xFF, 0x80, 0x0A]);

        await AssertMatchesDiffAsync(fixture, "-u", "old", "new");
    }

    [TestMethod]
    [DataRow("a\0b\n", "a\0b\n")]
    [DataRow("a\0b\n", "a\0c\n")]
    [DataRow("a\0b\n", "text\n")]
    [DataRow("text\n", "a\0b\n")]
    public async Task BinaryFiles_MatchDiff(string old, string @new) => await AssertMatchesDiffAsync(Files(old, @new), "-u", "old", "new");

    [TestMethod]
    [DataRow(4095)]
    [DataRow(4096)]
    [DataRow(65535)]
    [DataRow(65536)]
    public async Task NulFarIn_MatchesDiff(int before) =>
        await AssertMatchesDiffAsync(Files(new string('x', before) + "\0\n", "y\n"), "old", "new");

    [TestMethod]
    [DataRow("-U", "0")]
    [DataRow("-U1", "-u")]
    [DataRow("-U5", "-U1")]
    [DataRow("-U", " +2")]
    [DataRow("-U", "99999999999999999999")]
    [DataRow("--unified", "--")]
    [DataRow("--unified=1", "-u")]
    [DataRow("--unif", "--")]
    [DataRow("--normal", "--")]
    public async Task ContextOptions_MatchDiff(string first, string second)
    {
        string old = string.Concat(Enumerable.Range(1, 30).Select(number => $"{number}\n"));
        string @new = old.Replace("\n10\n", "\nten\n", StringComparison.Ordinal).Replace("\n17\n", "\nx\n", StringComparison.Ordinal);

        await AssertMatchesDiffAsync(Files(old, @new), first, second, "old", "new");
    }

    [TestMethod]
    [DataRow("C", "a b")]
    [DataRow("C", "it's a")]
    [DataRow("C", "caf\u00e9")]
    [DataRow("C.UTF-8", "caf\u00e9")]
    [DataRow("C.UTF-8", "a $b")]
    public async Task Names_InHeadersAndMessages_MatchDiff(string locale, string name)
    {
        FixtureTreeBuilder fixture = new FixtureTreeBuilder().AddFile("old", "1\n").AddFile(name, "2\n").AddFile("bin", "\0");

        await AssertMatchesDiffAsync(new DiffRunCase(fixture, Locale: locale), "-u", "old", name);
        await AssertMatchesDiffAsync(new DiffRunCase(fixture, Locale: locale), "bin", name);
        await AssertMatchesDiffAsync(new DiffRunCase(fixture, Locale: locale), "old", "no " + name);
    }

    [TestMethod]
    [DataRow]
    [DataRow("old")]
    [DataRow("old", "new", "old")]
    [DataRow("nofile", "nofile2")]
    [DataRow("nofile", "nofile")]
    [DataRow("old", "old")]
    [DataRow("dir", "old")]
    [DataRow("old", "dir")]
    [DataRow("dir/", "old")]
    [DataRow("dir", "new")]
    [DataRow("dir", "-")]
    [DataRow("dir", "nofile")]
    [DataRow("-Q", "old", "new")]
    [DataRow("--nope", "old", "new")]
    [DataRow("--uni", "old", "new")]
    [DataRow("--normal=1", "old", "new")]
    [DataRow("-U")]
    [DataRow("-U", "x", "old", "new")]
    [DataRow("-u", "--normal", "old", "new")]
    [DataRow("-Qv")]
    [DataRow("--nope", "--help")]
    [DataRow("--help=1")]
    [DataRow("--version=1")]
    [DataRow("-e", "-f", "--help")]
    [DataRow("--", "--help")]
    public async Task OperandsAndRefusals_MatchDiff(params string[] arguments)
    {
        FixtureTreeBuilder fixture = Files("1\n", "2\n").AddFile("dir/old", "3\n");

        await AssertMatchesDiffAsync(fixture, arguments);
    }

    [TestMethod]
    [DataRow("--help")]
    [DataRow("-v")]
    [DataRow("--version")]
    [DataRow("--help", "--nope")]
    [DataRow("-vQ")]
    public async Task HelpAndVersion_EndAsDiffDoes(params string[] arguments) =>
        await AssertEndsQuietlyAsDiffDoesAsync(Files("1\n", "2\n"), arguments);

    [TestMethod]
    [DataRow("-", "old")]
    [DataRow("old", "-")]
    [DataRow("-", "-")]
    public async Task StandardInput_MatchesDiff(string old, string @new) =>
        await AssertMatchesDiffAsync(new DiffRunCase(Files("1\n", "2\n"), "3\n"), old, @new);

    [TestMethod]
    public async Task LargeBinaryFilesThatDifferAtTheEnd_MatchDiff()
    {
        byte[] content = Encoding.ASCII.GetBytes("\0" + new string('x', 3_000_000));
        byte[] other = [.. content[..^1], (byte)'y'];
        FixtureTreeBuilder fixture = new FixtureTreeBuilder().AddFile("old", content).AddFile("new", other);

        await AssertMatchesDiffAsync(fixture, "old", "new");
    }
}
