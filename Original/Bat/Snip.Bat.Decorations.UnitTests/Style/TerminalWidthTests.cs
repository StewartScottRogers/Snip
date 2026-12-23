using Snip.Bat.Decorations.Style;

namespace Snip.Bat.Decorations.Tests.Style;

/// <summary>Pins TerminalWidth to bat 0.27.0's measured --terminal-width handling.</summary>
[TestClass]
public sealed class TerminalWidthTests
{
    [TestMethod]
    [DataRow("30", null)]
    [DataRow("007", null)]
    [DataRow("+0", null)]
    [DataRow("-80", null)]
    [DataRow("0", "terminal width cannot be zero")]
    [DataRow("abc", "must be an offset or number")]
    [DataRow(" 5", "must be an offset or number")]
    [DataRow("5x", "must be an offset or number")]
    [DataRow("+-3", "must be an offset or number")]
    [DataRow("99999999999999999999", "must be an offset or number")]
    public void Validate_Value_MatchesBat(string value, string? expected)
    {
        Assert.AreEqual(expected, TerminalWidth.Validate(value));
    }

    [TestMethod]
    [DataRow(null, 80, 80)]
    [DataRow("007", 80, 7)]
    [DataRow("+2", 80, 82)]
    [DataRow("-2", 80, 78)]
    [DataRow("+0", 79, 79)]
    [DataRow("-80", 79, 79)]
    [DataRow("-81", 79, 79)]
    [DataRow("+40000", 79, 79)]
    public void Resolve_ValueAndConsole_MatchesBat(string? value, int consoleWidth, int expected)
    {
        Assert.AreEqual(expected, TerminalWidth.Resolve(value, consoleWidth));
    }

    [TestMethod]
    [DataRow(true, 79)]
    [DataRow(false, 80)]
    public void WithoutConsole_Platform_IsWhatBatsConsoleLibraryReports(bool windows, int expected)
    {
        Assert.AreEqual(expected, TerminalWidth.WithoutConsole(windows));
    }

    [TestMethod]
    public void Validate_Null_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => TerminalWidth.Validate(null!));
    }
}
