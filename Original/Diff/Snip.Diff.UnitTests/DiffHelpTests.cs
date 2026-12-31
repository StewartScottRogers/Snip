namespace Snip.Diff;

[TestClass]
public sealed class DiffHelpTests
{
    private const string VersionLine = "snip diff, following GNU diff 3.12\n";

    [TestMethod]
    [DataRow("--help")]
    [DataRow("--hel", "a", "b")]
    [DataRow("a", "--help")]
    [DataRow("--help", "--nope")]
    [DataRow("--help", "--version")]
    [DataRow("--help", "-e", "-f")]
    [DataRow("-W", "99999999", "-y", "--help")]
    [DataRow("--from-file=a", "--to-file=b", "--help")]
    public void Help_EndsTheReadingAndIsWritten(params string[] arguments)
    {
        (int exitCode, string output, string error) = new DiffRun().Run(arguments);

        Assert.AreEqual((0, string.Empty), (exitCode, error));
        StringAssert.StartsWith(output, "Usage: snip diff [OPTION]... OLD NEW\n", StringComparison.Ordinal);
    }

    [TestMethod]
    [DataRow("-v")]
    [DataRow("--version")]
    [DataRow("--v", "a", "b")]
    [DataRow("-vQ")]
    [DataRow("-uv")]
    [DataRow("-5v")]
    [DataRow("-v", "--help")]
    public void Version_EndsTheReadingAndIsWritten(params string[] arguments) =>
        Assert.AreEqual((0, VersionLine, string.Empty), new DiffRun().Run(arguments));

    [TestMethod]
    [DataRow("diff: invalid option -- 'Q'", "-Qv")]
    [DataRow("diff: unrecognized option '--nope'", "--nope", "--help")]
    [DataRow("diff: option '--help' doesn't allow an argument", "--help=1")]
    [DataRow("diff: conflicting output style options", "-e", "-f", "--help")]
    [DataRow("diff: missing operand after '--help'", "--", "--help")]
    public void ARefusalBeforeThem_StillEndsWithTwo(string expected, params string[] arguments) =>
        Assert.AreEqual(
            (2, string.Empty, $"{expected}\ndiff: Try 'diff --help' for more information.\n"), new DiffRun().Run(arguments));

    // Every option SCOPE.md marks as taken.
    [TestMethod]
    [DataRow(
        "--normal", "-q, --brief", "-s, --report-identical-files", "-c, -C NUM, --context[=NUM]", "-u, -U NUM, --unified[=NUM]",
        "-e, --ed", "-f, --forward-ed", "-n, --rcs", "-y, --side-by-side", "-W NUM, --width=NUM", "--left-column",
        "--suppress-common-lines", "-p, --show-c-function", "-F RE, --show-function-line=RE", "-L LABEL, --label=LABEL",
        "-t, --expand-tabs", "-T, --initial-tab", "--tabsize=NUM", "--suppress-blank-empty")]
    [DataRow(
        "-r, --recursive", "-N, --new-file", "-P, --unidirectional-new-file", "--ignore-file-name-case", "--no-ignore-file-name-case",
        "-x PAT, --exclude=PAT", "-X FILE, --exclude-from=FILE", "-S FILE, --starting-file=FILE", "--from-file=FILE1", "--to-file=FILE2")]
    [DataRow(
        "-i, --ignore-case", "-E, --ignore-tab-expansion", "-Z, --ignore-trailing-space", "-b, --ignore-space-change",
        "-w, --ignore-all-space", "-B, --ignore-blank-lines", "-I RE, --ignore-matching-lines=RE", "-a, --text", "--strip-trailing-cr",
        "--binary")]
    [DataRow(
        "-D NAME, --ifdef=NAME", "--old-group-format=GFMT", "--new-group-format=GFMT", "--changed-group-format=GFMT",
        "--unchanged-group-format=GFMT", "--line-format=LFMT", "--old-line-format=LFMT", "--new-line-format=LFMT",
        "--unchanged-line-format=LFMT")]
    [DataRow("-d, --minimal", "--horizon-lines=NUM", "--color[=WHEN]", "--palette=PALETTE", "--help", "-v, --version", "-NUM", "--")]
    public void Help_NamesEveryOptionTaken(params string[] options)
    {
        string help = new DiffRun().Run("--help").Output;

        Assert.AreEqual(string.Empty, string.Join(" | ", options.Where(option => !help.Contains(option, StringComparison.Ordinal))));
    }
}
