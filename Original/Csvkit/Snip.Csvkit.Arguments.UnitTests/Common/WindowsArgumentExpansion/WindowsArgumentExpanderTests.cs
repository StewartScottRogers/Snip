using Snip.Csvkit.Arguments.Common.WindowsArgumentExpansion;

namespace Snip.Csvkit.Arguments.UnitTests.Common.WindowsArgumentExpansion;

/// <summary>Pins csvkit 2.2.0's <c>_expand_args</c> (<c>csvkit/cli.py</c> lines 83-84 and 593-611).</summary>
[TestClass]
public sealed class WindowsArgumentExpanderTests
{
    private static readonly FakeArgumentFileSystem FileSystem = new(@"C:\Users\ann\a.csv", @"C:\Users\ann\b.csv");

    private static readonly WindowsArgumentExpander Expander = new(
        name => name switch
        {
            "USERPROFILE" => @"C:\Users\ann",
            "ext" => "csv",
            _ => null,
        },
        FileSystem);

    [TestMethod]
    public void Expand_OnWindows_ReplacesEachArgumentWithItsMatches()
    {
        IReadOnlyList<string> expanded = Expander.Expand(["-c", "1", @"~\*.%ext%", "last"], isWindows: true);

        CollectionAssert.AreEqual(new[] { "-c", "1", @"C:\Users\ann\a.csv", @"C:\Users\ann\b.csv", "last" }, expanded.ToArray());
    }

    [TestMethod]
    public void Expand_NoMatch_KeepsTheArgumentWithTildeAndVariablesExpanded()
    {
        IReadOnlyList<string> expanded = Expander.Expand([@"~\*.$ext.gz", ""], isWindows: true);

        CollectionAssert.AreEqual(new[] { @"C:\Users\ann\*.csv.gz", "" }, expanded.ToArray());
    }

    [TestMethod]
    public void Expand_NotOnWindows_ReturnsTheArgumentsUntouched()
    {
        string[] arguments = [@"~\*.%ext%", "$ext"];

        Assert.AreSame(arguments, Expander.Expand(arguments, isWindows: false));
    }

    [TestMethod]
    public void Members_NullArguments_Throw()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsArgumentExpander(null!, FileSystem));
        Assert.ThrowsExactly<ArgumentNullException>(() => new WindowsArgumentExpander(_ => null, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => Expander.Expand(null!, isWindows: true));
    }
}
