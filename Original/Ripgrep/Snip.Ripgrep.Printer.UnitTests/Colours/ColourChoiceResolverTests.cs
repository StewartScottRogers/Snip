using Snip.Ripgrep.Printer.Colours;

namespace Snip.Ripgrep.Printer.UnitTests.Colours;

/// <summary>Tests <see cref="ColourChoiceResolver"/> against rg 16.0.0's --color rules, reading the environment through a seam.</summary>
[TestClass]
public sealed class ColourChoiceResolverTests
{
    [TestMethod]
    [DataRow(ColourChoice.Always, true)]
    [DataRow(ColourChoice.Ansi, true)]
    [DataRow(ColourChoice.Never, false)]
    public void UsesColour_ExplicitChoice_IgnoresTerminalAndNoColor(ColourChoice choice, bool expected)
    {
        TerminalEnvironment environment = Environment(false, false, ("NO_COLOR", "1"), ("TERM", "dumb"));
        Assert.AreEqual(expected, ColourChoiceResolver.UsesColour(choice, environment));
    }

    [TestMethod]
    public void UsesColour_AutoWhenStandardOutputIsNotATerminal_IsFalse() =>
        Assert.IsFalse(ColourChoiceResolver.UsesColour(ColourChoice.Auto, Environment(false, false, ("TERM", "xterm"))));

    [TestMethod]
    public void UsesColour_AutoOnATerminalWithTerm_IsTrue() =>
        Assert.IsTrue(ColourChoiceResolver.UsesColour(ColourChoice.Auto, Environment(true, false, ("TERM", "xterm-256color"))));

    [TestMethod]
    [DataRow("")]
    [DataRow("1")]
    public void UsesColour_AutoWithNoColorSet_IsFalse(string noColor) =>
        Assert.IsFalse(ColourChoiceResolver.UsesColour(ColourChoice.Auto, Environment(true, true, ("TERM", "xterm"), ("NO_COLOR", noColor))));

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public void UsesColour_AutoWithDumbTerm_IsFalse(bool isWindows) =>
        Assert.IsFalse(ColourChoiceResolver.UsesColour(ColourChoice.Auto, Environment(true, isWindows, ("TERM", "dumb"))));

    [TestMethod]
    [DataRow(true, true)]
    [DataRow(false, false)]
    public void UsesColour_AutoWithTermUnset_ColoursOnlyOnWindows(bool isWindows, bool expected) =>
        Assert.AreEqual(expected, ColourChoiceResolver.UsesColour(ColourChoice.Auto, Environment(true, isWindows)));

    private static TerminalEnvironment Environment(bool isTerminal, bool isWindows, params (string Name, string Value)[] variables)
    {
        Dictionary<string, string> values = variables.ToDictionary(variable => variable.Name, variable => variable.Value);
        return new TerminalEnvironment(isTerminal, name => values.GetValueOrDefault(name), isWindows);
    }
}
