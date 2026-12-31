namespace Snip.Diff;

[TestClass]
public sealed class DiffOptionTests
{
    private const string Try = "diff: Try 'diff --help' for more information.\n";

    [TestMethod]
    [DataRow("diff: missing operand after 'diff'")]
    [DataRow("diff: missing operand after 'a'", "a")]
    [DataRow("diff: missing operand after '--'", "--")]
    [DataRow("diff: extra operand 'c'", "a", "b", "c")]
    [DataRow("diff: conflicting output style options", "-u", "--normal", "a", "b")]
    [DataRow("diff: conflicting output style options", "--normal", "-U1", "a", "b")]
    [DataRow("diff: invalid context length 'x'", "-U", "x", "a", "b")]
    [DataRow("diff: invalid context length '-1'", "-U-1", "a", "b")]
    [DataRow("diff: invalid context length '+'", "--unified=+", "a", "b")]
    [DataRow("diff: invalid option -- 'Q'", "-Q", "a", "b")]
    [DataRow("diff: unrecognized option '--nope'", "--nope", "a", "b")]
    [DataRow("diff: option '--uni' is ambiguous; possibilities: '--unidirectional-new-file' '--unified'", "--uni", "a", "b")]
    [DataRow("diff: option '--normal' doesn't allow an argument", "--normal=1", "a", "b")]
    [DataRow("diff: option requires an argument -- 'U'", "-U")]
    [DataRow("diff: option '--label' requires an argument", "--label")]
    public void RefusedCommandLine_EndsWithTwoInGnusWords(string expected, params string[] arguments) =>
        Assert.AreEqual((2, string.Empty, $"{expected}\n{Try}"), new DiffRun().Run(arguments));

    [TestMethod]
    [DataRow("diff: unknown option -- Q", "-Q")]
    [DataRow("diff: unknown option -- nope", "--nope")]
    [DataRow("diff: ambiguous option -- uni", "--uni")]
    [DataRow("diff: option doesn't take an argument -- normal", "--normal=1")]
    [DataRow("diff: option requires an argument -- U", "-U")]
    [DataRow("diff: option requires an argument -- label", "--label")]
    public void RefusedCommandLine_OnWindows_IsWordedAsTheWindowsBuildDoes(string expected, string argument) =>
        Assert.AreEqual((2, string.Empty, $"{expected}\n{Try}"), new DiffRun { Windows = true }.Run(argument));

    [TestMethod]
    [DataRow("-c", "-c")]
    [DataRow("-y", "-uy")]
    [DataRow("-5", "-5")]
    [DataRow("-C", "-C", "3")]
    [DataRow("-D", "-D", "x")]
    [DataRow("-I", "-Ix")]
    [DataRow("-S", "-Sx")]
    [DataRow("-W", "-W9")]
    [DataRow("--color", "--color")]
    [DataRow("--color", "--color=never")]
    [DataRow("-B", "-B")]
    [DataRow("--no-dereference", "--no-dereference")]
    [DataRow("--from-file", "--from-file=a")]
    [DataRow("--minimal", "--min")]
    [DataRow("--help", "--help")]
    [DataRow("--version", "--v")]
    public void OptionNotYetPorted_EndsWithTwoAndSaysSo(string named, params string[] arguments) =>
        Assert.AreEqual((2, string.Empty, $"snip diff: the option '{named}' is not yet ported from GNU diff.\n"), new DiffRun().Run([.. arguments, "a", "b"]));

    [TestMethod]
    [DataRow("a", "b", "--unified=1")]
    [DataRow("-u", "--", "a", "b")]
    [DataRow("--unif", "a", "b")]
    public void OptionsMayFollowOperandsAndBeCutShort(params string[] arguments) =>
        Assert.AreEqual(1, new DiffRun().With("a", "1\n").With("b", "2\n").Run(arguments).ExitCode);

    [TestMethod]
    public void AfterTwoDashes_ADashedNameIsAnOperand() =>
        Assert.AreEqual(1, new DiffRun().With("-u", "1\n").With("b", "2\n").Run("--", "-u", "b").ExitCode);

    [TestMethod]
    public void TheNormalFormatCanBeAskedFor() =>
        Assert.AreEqual("1c1\n< 1\n---\n> 2\n", new DiffRun().With("a", "1\n").With("b", "2\n").Run("--normal", "a", "b").Output);
}
