namespace Snip.Miller;

/// <summary>Main flags the run does not yet honour answer not yet ported, exit 2, rather than run without them (ADR-0168).</summary>
[TestClass]
public sealed class MillerUnportedOptionsTests
{
    [TestMethod]
    [DataRow(new[] { "--zstdin", "cat" }, "--zstdin")]
    [DataRow(new[] { "--errors-json", "cat" }, "--errors-json")]
    public void Find_UnhonouredFlag_AnswersNotYetPorted(string[] arguments, string flag)
    {
        (int exitCode, string output, string error) = FakeMillerSystem.Run(arguments);

        Assert.AreEqual((2, string.Empty, $"snip data: {flag} is not yet ported from Miller.\n"), (exitCode, output, error));
    }

    [TestMethod]
    [DataRow("--zstdin")]
    [DataRow("--errors-json")]
    [DataRow("--ixtab", DisplayName = "unported input format")]
    [DataRow("--c2p", DisplayName = "unported output format")]
    public void IsUnportedFlag_FlagTheRunWouldRefuse_IsTrue(string flag) => Assert.IsTrue(MillerUnportedOptions.IsUnportedFlag(flag, ["xtab"], ["pprint"]));

    [TestMethod]
    [DataRow("--icsv")]
    [DataRow("--load")]
    [DataRow("--mload")]
    [DataRow("--nr-progress-mod")]
    [DataRow("--no-auto-unsparsify")]
    [DataRow("--time")]
    [DataRow("--p2c", DisplayName = "format unported for output only")]
    [DataRow("--oxtab", DisplayName = "format unported for input only")]
    [DataRow("-I")]
    [DataRow("--gzin")]
    [DataRow("--zin")]
    [DataRow("--bz2in")]
    [DataRow("--prepipe")]
    [DataRow("--prepipex")]
    [DataRow("--prepipe-gunzip")]
    [DataRow("--prepipe-zcat")]
    [DataRow("--prepipe-zstdcat")]
    [DataRow("--prepipe-bz2")]
    [DataRow("--infer-octal")]
    [DataRow("-S")]
    [DataRow("-A")]
    [DataRow("--files")]
    [DataRow("--mfrom")]
    [DataRow("--fixed")]
    [DataRow("--io")]
    [DataRow("--ofmt")]
    [DataRow("--ofmte")]
    [DataRow("-C")]
    [DataRow("--list-color-names")]
    [DataRow("nosuch")]
    [DataRow("")]
    public void IsUnportedFlag_FlagTheRunHonoursOrNoFlag_IsFalse(string flag) => Assert.IsFalse(MillerUnportedOptions.IsUnportedFlag(flag, ["xtab"], ["pprint"]));
}
