namespace Snip.Ripgrep;

[TestClass]
public sealed class RipgrepUnportedOptionsTests : IDisposable
{
    private readonly RipgrepFixture fixture = new();

    public void Dispose() => fixture.Dispose();

    [TestMethod]
    [DataRow("--debug", "--debug")]
    [DataRow("--trace", "--trace")]
    [DataRow("--color always", "colour (--color=always, --color=ansi, --pretty)")]
    [DataRow("--color ansi", "colour (--color=always, --color=ansi, --pretty)")]
    [DataRow("--pretty", "colour (--color=always, --color=ansi, --pretty)")]
    [DataRow("--colors path:none", "--colors")]
    [DataRow("--hyperlink-format vscode", "--hyperlink-format")]
    [DataRow("--hostname-bin x", "--hostname-bin")]
    [DataRow("--multiline", "--multiline (-U)")]
    [DataRow("--null-data", "--null-data")]
    [DataRow("--regex-size-limit 1M", "--regex-size-limit")]
    [DataRow("-r $1", "--replace (-r) with a capture group other than $0")]
    public void Refuse_OptionWhosePartIsNotPorted_IsNamedAndExits2(string option, string name) =>
        Assert.AreEqual(new RunResult(2, string.Empty, $"snip search: {name} is not yet ported from ripgrep.\n"), fixture.Run(option + " hello"));

    [TestMethod]
    [DataRow("--color never")]
    [DataRow("--color auto")]
    [DataRow("-r $0")]
    public void Refuse_PortedOption_IsNotRefused(string option) => Assert.AreEqual(0, fixture.Run(option + " hello").ExitCode);

    [TestMethod]
    [DataRow("--multiline")]
    [DataRow("-r $1")]
    public void Refuse_SearchOptionWithFiles_ChangesNothing(string option) => Assert.AreEqual(0, fixture.Run(option + " --files").ExitCode);
}
