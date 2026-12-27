using System.Text;

namespace Snip.Ripgrep;

/// <summary>
/// Arguments and lists that are not UTF-8 (ADR-0473). What <c>snip search</c> does with such names on disk is compared with rg on Linux by
/// RipgrepNameBytesDifferentialTests; the refusals here were measured on rg 16.0.0 there.
/// </summary>
[TestClass]
public sealed class RipgrepByteArgumentTests
{
    // PathBytes holds the byte FF, which is not UTF-8, as this.
    private const string ByteFf = "\uDCFF";

    [TestMethod]
    [DataRow(new[] { "" }, "rg: pattern given is not valid UTF-8")]
    [DataRow(new[] { "-e", "" }, "rg: error parsing flag -e: value is not valid UTF-8")]
    [DataRow(new[] { "-g", "", "x" }, "rg: error parsing flag -g: value is not valid UTF-8")]
    [DataRow(new[] { "-g=", "x" }, "rg: error parsing flag -g: value is not valid UTF-8")]
    [DataRow(new[] { "--glob=", "x" }, "rg: error parsing flag --glob: value is not valid UTF-8")]
    [DataRow(new[] { "--iglob", "", "x" }, "rg: error parsing flag --iglob: value is not valid UTF-8")]
    [DataRow(new[] { "-r", "", "x" }, "rg: error parsing flag -r: value is not valid UTF-8")]
    [DataRow(new[] { "--pre-glob", "", "x" }, "rg: error parsing flag --pre-glob: value is not valid UTF-8")]
    [DataRow(new[] { "--type-add", "x:", "x" }, "rg: error parsing flag --type-add: value is not valid UTF-8")]
    public void Run_TextValueNotUtf8_IsRefusedAsRgRefusesIt(string[] arguments, string expected)
    {
        using RipgrepFixture fixture = new();

        // A test's attribute cannot hold the byte, so it goes where each argument is empty, or ends in ':' or '='.
        RunResult result = Run(fixture, [.. arguments.Select(WithByte)]);

        Assert.AreEqual(2, result.ExitCode);
        Assert.AreEqual(expected + "\n", result.Error);
        Assert.AreEqual(string.Empty, result.Output);
    }

    [TestMethod]
    public void Run_PathNotUtf8_IsNotRefused()
    {
        using RipgrepFixture fixture = new();

        RunResult result = Run(fixture, ["hello", "no" + ByteFf]);

        Assert.AreEqual(2, result.ExitCode);
        StringAssert.StartsWith(result.Error, "rg: no\uFFFD: ");
    }

    [TestMethod]
    public void Run_ListOfPathsOnStandardInput_IsRead()
    {
        using RipgrepFixture fixture = new();

        RunResult result = fixture.Run(["hello", "--in", "-"], "docs/readme.md\n");

        Assert.AreEqual(0, result.ExitCode);
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void PathTextOf_BytesNotUtf8_KeepsThemOffWindowsOnly(bool isWindows) =>
        Assert.AreEqual(isWindows ? "a\uFFFD" : "a" + ByteFf, RipgrepPathFiles.PathTextOf([(byte)'a', 0xFF], isWindows));

    [TestMethod]
    public void PathTextOf_ByteOrderMark_ChoosesTheEncoding() =>
        Assert.AreEqual("a", RipgrepPathFiles.PathTextOf([0xFF, 0xFE, .. Encoding.Unicode.GetBytes("a")], isWindows: true));

    private static string WithByte(string argument) =>
        argument.Length == 0 || argument.EndsWith(':') || argument.EndsWith('=') ? argument.Replace("-g=", "-g", StringComparison.Ordinal) + ByteFf : argument;

    private static RunResult Run(RipgrepFixture fixture, string[] arguments)
    {
        fixture.Environment = fixture.Environment with { KeepArgumentBytes = _ => arguments };
        return fixture.Run(arguments);
    }
}
