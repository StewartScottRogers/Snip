namespace Snip.Miller;

/// <summary>Main flags the run does not yet honour answer not yet ported, exit 2, rather than run without them (ADR-0168).</summary>
[TestClass]
public sealed class MillerUnportedOptionsTests
{
    [TestMethod]
    [DataRow(new[] { "-I", "cat", "in.csv" }, "-I")]
    [DataRow(new[] { "--prepipe", "cat", "cat" }, "--prepipe")]
    [DataRow(new[] { "--prepipex", "cat", "cat" }, "--prepipex")]
    [DataRow(new[] { "--gzin", "cat" }, "--gzin, --bz2in, --zin and --zstdin")]
    [DataRow(new[] { "-S", "cat" }, "-S and -A")]
    [DataRow(new[] { "-A", "cat" }, "-S and -A")]
    [DataRow(new[] { "--load", "x.mlr", "cat" }, "--load and --mload")]
    [DataRow(new[] { "--nr-progress-mod", "10", "cat" }, "--nr-progress-mod")]
    [DataRow(new[] { "-C", "cat" }, "-C")]
    [DataRow(new[] { "--ofmt", "%.3f", "cat" }, "--ofmt")]
    [DataRow(new[] { "--no-auto-unsparsify", "cat" }, "--no-auto-unsparsify")]
    [DataRow(new[] { "--errors-json", "cat" }, "--errors-json")]
    [DataRow(new[] { "--time", "cat" }, "--time")]
    public void Find_UnhonouredFlag_AnswersNotYetPorted(string[] arguments, string flag)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, $"snip data: {flag} is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("--prepipe-zcat")]
    [DataRow("--bz2in")]
    [DataRow("--infer-none")]
    [DataRow("-S")]
    [DataRow("--mload")]
    [DataRow("--nr-progress-mod")]
    [DataRow("--ofmte")]
    [DataRow("-C")]
    [DataRow("--ixtab", DisplayName = "unported input format")]
    [DataRow("--c2p", DisplayName = "unported output format")]
    public void IsUnportedFlag_FlagTheRunWouldRefuse_IsTrue(string flag) => Assert.IsTrue(MillerUnportedOptions.IsUnportedFlag(flag, ["xtab"], ["pprint"]));

    [TestMethod]
    [DataRow("--icsv")]
    [DataRow("--p2c", DisplayName = "format unported for output only")]
    [DataRow("--oxtab", DisplayName = "format unported for input only")]
    [DataRow("--infer-octal")]
    [DataRow("--files")]
    [DataRow("--mfrom")]
    [DataRow("--fixed")]
    [DataRow("--io")]
    [DataRow("--list-color-names")]
    [DataRow("nosuch")]
    [DataRow("")]
    public void IsUnportedFlag_FlagTheRunHonoursOrNoFlag_IsFalse(string flag) => Assert.IsFalse(MillerUnportedOptions.IsUnportedFlag(flag, ["xtab"], ["pprint"]));
}
