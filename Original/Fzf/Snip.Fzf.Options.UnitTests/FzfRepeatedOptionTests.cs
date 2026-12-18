using System.Collections.Generic;

namespace Snip.Fzf.Options;

/// <summary>
/// The options fzf 0.76.0 combines across occurrences keep every occurrence, in order, in
/// <see cref="FzfOptions.InteractiveOccurrences"/>. Measured on the pinned fzf 0.76.0: two <c>--bind</c>
/// options for different events both fire, a later <c>--bind</c> for the same event wins, a
/// <c>--bind</c> in <c>FZF_DEFAULT_OPTS</c> is overridden by one on the command line for the same event,
/// and <c>--preview-window=hidden --preview-window=up</c> stays hidden until <c>default</c> resets it.
/// </summary>
[TestClass]
public sealed class FzfRepeatedOptionTests
{
    private static FzfOptions ParseOptions(string? defaultOptions, params string[] arguments)
    {
        Dictionary<string, string> environment = defaultOptions is null ? [] : new() { [FzfOptionsParser.DefaultOptionsVariable] = defaultOptions };
        FzfOptionsParseResult result = FzfOptionsParser.Parse(
            arguments, name => environment.GetValueOrDefault(name), path => throw new AssertFailedException(path), _ => false);
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static string?[] OccurrencesOf(FzfOptions options, string name) => [.. options.InteractiveOccurrences[name]];

    [TestMethod]
    public void Default_HasNoOccurrences()
    {
        Assert.IsEmpty(FzfOptions.Default.InteractiveOccurrences);
        Assert.IsEmpty(ParseOptions(null).InteractiveOccurrences);
    }

    [TestMethod]
    [DataRow("bind", "ctrl-a:accept", "ctrl-b:abort")]
    [DataRow("color", "fg:1", "bg:2")]
    [DataRow("preview-window", "hidden", "up,50%")]
    [DataRow("expect", "ctrl-a", "ctrl-b,alt-c")]
    [DataRow("walker-skip", ".git", "node_modules,target")]
    public void Parse_TwoOccurrences_KeepsBothInOrder(string name, string first, string second)
    {
        FzfOptions options = ParseOptions(null, $"--{name}={first}", $"--{name}", second);

        CollectionAssert.AreEqual(new[] { first, second }, OccurrencesOf(options, name));
    }

    [TestMethod]
    [DataRow("bind", "ctrl-a:accept", "ctrl-b:abort")]
    [DataRow("color", "fg:1", "bg:2")]
    [DataRow("preview-window", "hidden", "up,50%")]
    [DataRow("expect", "ctrl-a", "ctrl-b,alt-c")]
    [DataRow("walker-skip", ".git", "node_modules,target")]
    public void Parse_DefaultOptionsAndCommandLine_PutTheDefaultOptionsFirst(string name, string fromDefaults, string fromCommandLine)
    {
        FzfOptions options = ParseOptions($"--{name}={fromDefaults}", $"--{name}={fromCommandLine}");

        CollectionAssert.AreEqual(new[] { fromDefaults, fromCommandLine }, OccurrencesOf(options, name));
    }

    [TestMethod]
    public void Parse_ColorWithoutValue_IsKeptAsANullOccurrenceThatResetsTheTheme()
    {
        FzfOptions options = ParseOptions(null, "--color=fg:1", "--color", "--color=bg:2");

        CollectionAssert.AreEqual(new[] { "fg:1", null, "bg:2" }, OccurrencesOf(options, "color"));
    }

    [TestMethod]
    public void Parse_NoExpect_ClearsTheExpectOccurrencesBeforeIt()
    {
        FzfOptions options = ParseOptions("--expect=ctrl-a", "--no-expect", "--expect=ctrl-b");
        FzfOptions withoutReset = ParseOptions("--expect=ctrl-a", "--expect=ctrl-b");

        CollectionAssert.AreEqual(new[] { "ctrl-a", "ctrl-b" }, OccurrencesOf(withoutReset, "expect"));

        CollectionAssert.AreEqual(new[] { "ctrl-b" }, OccurrencesOf(options, "expect"));
        CollectionAssert.AreEqual(new[] { "ctrl-b" }, options.Expect.ToArray());
    }

    [TestMethod]
    public void Parse_RepeatedExpect_AddsKeysAsFzfDoes()
    {
        FzfOptions options = ParseOptions(null, "--expect=ctrl-a,ctrl-b", "--expect=ctrl-b,alt-c");

        CollectionAssert.AreEqual(new[] { "ctrl-a", "ctrl-b", "alt-c" }, options.Expect.ToArray());
    }

    [TestMethod]
    public void Parse_RepeatedOption_StillKeepsTheLastValueInInteractiveSettings()
    {
        FzfOptions options = ParseOptions(null, "--bind=ctrl-a:accept", "--bind=ctrl-b:abort");

        Assert.AreEqual("ctrl-b:abort", options.InteractiveSettings["bind"]);
    }

    [TestMethod]
    [DataRow("prompt", "> ", "$ ")]
    [DataRow("header", "one", "two")]
    [DataRow("preview", "cat {}", "head {}")]
    public void Parse_ReplacingOption_HasNoOccurrences(string name, string first, string second)
    {
        FzfOptions options = ParseOptions(null, $"--{name}={first}", $"--{name}={second}");

        Assert.IsFalse(options.InteractiveOccurrences.ContainsKey(name));
        Assert.AreEqual(second, options.InteractiveSettings[name]);
    }
}
