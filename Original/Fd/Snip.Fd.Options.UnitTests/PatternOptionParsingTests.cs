using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>
/// fd's <c>-s</c>, <c>-i</c>, <c>-g</c>, <c>--regex</c>, <c>-F</c>, <c>--exact</c>, <c>--and</c> and <c>-p</c>, with the error texts
/// measured from the pinned fd 10.5.2 binary.
/// </summary>
[TestClass]
public sealed class PatternOptionParsingTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    [TestMethod]
    public void Parse_NoPatternOption_GivesFdsDefaults()
    {
        FdOptions options = ParseOk();

        Assert.AreEqual(CaseMode.Smart, options.CaseMode);
        Assert.AreEqual(PatternSyntax.Regex, options.Syntax);
        Assert.IsFalse(options.FullPath);
        Assert.IsEmpty(options.Patterns);
    }

    [TestMethod]
    [DataRow(CaseMode.Sensitive, new[] { "-s" })]
    [DataRow(CaseMode.Sensitive, new[] { "--ignore-case", "--case-sensitive" })]
    [DataRow(CaseMode.Insensitive, new[] { "-i" })]
    [DataRow(CaseMode.Insensitive, new[] { "-si" })]
    [DataRow(CaseMode.Insensitive, new[] { "-i", "-i" })]
    public void Parse_CaseOptions_TheLastWins(CaseMode expected, string[] arguments) => Assert.AreEqual(expected, ParseOk(arguments).CaseMode);

    [TestMethod]
    [DataRow(PatternSyntax.Glob, new[] { "-g" })]
    [DataRow(PatternSyntax.Glob, new[] { "--regex", "--glob" })]
    [DataRow(PatternSyntax.Regex, new[] { "-g", "--regex" })]
    [DataRow(PatternSyntax.FixedString, new[] { "-F" })]
    [DataRow(PatternSyntax.FixedString, new[] { "--fixed-strings", "--regex" })]
    [DataRow(PatternSyntax.FixedString, new[] { "--literal", "-F" })]
    [DataRow(PatternSyntax.FixedString, new[] { "-F", "-g", "--regex" })]
    [DataRow(PatternSyntax.Exact, new[] { "--exact" })]
    [DataRow(PatternSyntax.Exact, new[] { "-g", "--regex", "--exact" })]
    public void Parse_SyntaxOptions_RegexUndoesOnlyGlob(PatternSyntax expected, string[] arguments) => Assert.AreEqual(expected, ParseOk(arguments).Syntax);

    [TestMethod]
    public void Parse_And_KeepsEveryValueBeforeThePattern()
    {
        FdOptions options = ParseOk("a", "--and", "b", "--and=", "--and", "-x", "--and", "--", "-p", "sub");

        CollectionAssert.AreEqual(new[] { "b", string.Empty, "-x", "--", "a" }, options.Patterns.ToArray());
        CollectionAssert.AreEqual(new[] { "sub" }, options.SearchPaths.ToArray());
        Assert.IsTrue(options.FullPath);
        CollectionAssert.AreEqual(new[] { "b" }, ParseOk("--and", "b").Patterns.ToArray());
    }

    [TestMethod]
    [DataRow("--fixed-strings", "--exact", "--fixed-strings <pattern>", new[] { "a", "-F", "--exact" })]
    [DataRow("--exact", "--fixed-strings", "--exact --regex <pattern>", new[] { "a", "--exact", "-F", "-g", "--regex" })]
    [DataRow("--glob", "--fixed-strings", "--glob <pattern>", new[] { "a", "--regex", "-g", "-F" })]
    [DataRow("--fixed-strings", "--glob", "--fixed-strings <pattern>", new[] { "a", "--regex", "-F", "-g" })]
    [DataRow("--fixed-strings", "--exact", "--regex --fixed-strings <pattern>", new[] { "a", "-g", "--regex", "-F", "--exact" })]
    [DataRow("--fixed-strings", "--glob", "--ignore-case --fixed-strings <pattern>", new[] { "a", "-s", "-i", "-F", "-g" })]
    [DataRow("--fixed-strings", "--glob", "--fixed-strings --case-sensitive <pattern>", new[] { "a", "-s", "-F", "-g", "-s" })]
    [DataRow("--fixed-strings", "--glob", "--and <pattern> --fixed-strings <pattern>", new[] { "a", "--and", "x", "-F", "-g", "--and", "y" })]
    [DataRow("--fixed-strings", "--glob", "--full-path --fixed-strings <pattern>", new[] { "a", "-p", "-F", "-g" })]
    [DataRow("--glob", "--fixed-strings", "--glob [pattern]", new[] { "-F", "-g", "-F" })]
    public void Parse_TwoSyntaxes_AreRefusedNamingTheFirst(string first, string other, string usage, string[] arguments) =>
        AssertError($"error: the argument '{first}' cannot be used with '{other}'\n\nUsage: fd {usage} [path]...{Footer}", arguments);

    [TestMethod]
    [DataRow("--fixed-strings", "--exact", "--glob", "--fixed-strings --hidden <pattern>", new[] { "a", "-F", "--exact", "-g", "-H" })]
    [DataRow("--glob", "--exact", "--fixed-strings", "--glob <pattern>", new[] { "a", "-g", "--exact", "-F" })]
    [DataRow("--fixed-strings", "--glob", "--exact", "--fixed-strings [pattern]", new[] { "--exact", "-F", "-g", "--exact" })]
    public void Parse_ThreeSyntaxes_ListsTheOtherTwo(string first, string second, string third, string usage, string[] arguments) =>
        AssertError($"error: the argument '{first}' cannot be used with:\n  {second}\n  {third}\n\nUsage: fd {usage} [path]...{Footer}", arguments);

    [TestMethod]
    [DataRow("--ful", "--full-path", "--full-path", new[] { "--ful" })]
    [DataRow("--literl", "--literal", "--fixed-strings", new[] { "--literl" })]
    [DataRow("--rege", "--regex", "--regex", new[] { "-g", "--rege" })]
    [DataRow("--ignore-cas", "--ignore-case", "--ignore-case", new[] { "-s", "--ignore-cas" })]
    [DataRow("--exclud", "--exclude", "--exclude <glob>", new[] { "--exclud" })]
    [DataRow("--max-result", "--max-results", "--max-results <count>", new[] { "--max-result" })]
    [DataRow("--an", "--and", "--and <pattern>", new[] { "--an" })]
    public void Parse_AnOptionSpeltAlmostRight_NamesItInTheTip(string given, string similar, string usage, string[] arguments) =>
        AssertError($"error: unexpected argument '{given}' found\n\n  tip: a similar argument exists: '{similar}'\n\nUsage: fd {usage} [pattern] [path]...{Footer}", arguments);

    [TestMethod]
    public void Parse_AndWithoutAValue_IsRefused() =>
        AssertError($"error: a value is required for '--and <pattern>' but none was supplied{Footer}", "a", "--and");

    private static FdOptions ParseOk(params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(string.Empty, result.ErrorText);
        return result.Options!;
    }

    private static void AssertError(string expected, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(expected, result.ErrorText);
        Assert.AreEqual(2, result.ExitCode);
        Assert.IsNull(result.Options);
    }
}
