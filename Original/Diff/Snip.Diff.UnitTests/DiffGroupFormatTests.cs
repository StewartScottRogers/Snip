namespace Snip.Diff;

[TestClass]
public sealed class DiffGroupFormatTests
{
    private static DiffRun Files() => new DiffRun().With("a", "k\nb\nk\nd\nk\n").With("b", "k\nB\nk\nk\ng\n");

    private static string Output(params string[] options) => Files().Run([.. options, "a", "b"]).Output;

    [TestMethod]
    public void Ifdef_MergesBothFiles() => Assert.AreEqual(
        "k\n#ifndef N\nb\n#else /* N */\nB\n#endif /* N */\nk\n#ifndef N\nd\n#endif /* ! N */\nk\n#ifdef N\ng\n#endif /* N */\n",
        Output("-D", "N"));

    [TestMethod]
    public void AChangedGroupFormat_IsAlsoTheOldAndNewOnes() =>
        Assert.AreEqual("k\n[b\n|B\n]k\n[d\n|]k\n[|g\n]", Output("--changed-group-format=[%<|%>]"));

    [TestMethod]
    public void AChangedGroupNotGiven_IsTheOldAndThenTheNew() =>
        Assert.AreEqual("k\nOb\nNB\nk\nOd\nk\nNg\n", Output("--old-group-format=O%<", "--new-group-format=N%>"));

    [TestMethod]
    public void LineFormats_WriteNumbersAndContents() => Assert.AreEqual(
        "1:k\n-2:b;+2:B;3:k\n-4:d;5:k\n+5:g;",
        Output("--unchanged-line-format=%dn:%L", "--old-line-format=-%dn:%l;", "--new-line-format=+%dn:%l;"));

    [TestMethod]
    public void AGroupsLetters_AreItsLineNumbers() => Assert.AreEqual(
        "(1,2,2,3,1|1,2,2,3,1)(3,4,4,5,1|3,4,3,4,0)(5,6,5,6,0|4,5,5,6,1)",
        Output("--unchanged-group-format=", "--changed-group-format=(%de,%df,%dl,%dm,%dn|%dE,%dF,%dL,%dM,%dN)"));

    [TestMethod]
    [DataRow("%(n=0?none:some)", "somesomenone")]
    [DataRow("%(N=0?none:%(n=N?same:other))", "samenoneother")]
    [DataRow("%(007=7?y:n)%(1=2?y:n)", "ynynyn")]
    [DataRow("%(1=1?y)z", "y)zy)zy)z")]
    [DataRow("%(n=0?a%:b)c", "bcbca%c")]
    [DataRow("%", "%%%")]
    [DataRow("%(", "%(%(%(")]
    [DataRow("%(x=1?a)", "%(x=1?a)%(x=1?a)%(x=1?a)")]
    [DataRow("%(99999999999999999999=1?a)", "%(99999999999999999999=1?a)%(99999999999999999999=1?a)%(99999999999999999999=1?a)")]
    [DataRow("%(1=99999999999999999999?a)", "%(1=99999999999999999999?a)%(1=99999999999999999999?a)%(1=99999999999999999999?a)")]
    public void AConditional_ChoosesBetweenTwoFormats(string format, string expected) =>
        Assert.AreEqual(expected, Output("--unchanged-group-format=", $"--changed-group-format={format}"));

    [TestMethod]
    [DataRow("%c':'%c'\\101'%%%c'\"'", ":A%\"")]
    [DataRow("%c'ab'%c''%c'\\8'", "%c'ab'%c''%c'\\8'")]
    [DataRow("%c'é'%q%", "%c'é'%q%")]
    [DataRow("é%3dn|%-3dn|%03dn|%.3dn|%5.2dn|%xn|%on|%Xn|%'-0dn", "é  1|1  |001|001|   01|1|1|1|1")]
    [DataRow("%99999999999999999999dn|%.2147483648dn|%.0dn|%-.dn%dz%sn", "||1|1%dz%sn")]
    public void DirectivesOfALine(string format, string expected) => Assert.AreEqual(
        expected,
        new DiffRun().With("a", "x\n").With("b", "y\n").Run($"--old-line-format={format}", "--new-line-format=", "a", "b").Output);

    [TestMethod]
    public void NoDigitsOfAPrecisionOfZero_AreWrittenForZero() => Assert.AreEqual(
        "[]",
        new DiffRun().With("a", string.Empty).With("b", "y\n").Run("--new-group-format=[%.0dn]", "a", "b").Output);

    [TestMethod]
    public void OtherBases_AreWritten() => Assert.AreEqual(
        "12 14 c C",
        new DiffRun().With("a", string.Empty).With("b", new string('\n', 12))
            .Run("--new-group-format=%dN %oN %xN %XN", "a", "b").Output);

    [TestMethod]
    public void UnchangedGroups_WriteTheFirstFilesLines() => Assert.AreEqual(
        "(A\n|A\n|a\n)",
        new DiffRun().With("a", "A\n").With("b", "a\n").Run("-i", "--unchanged-group-format=(%=|%<|%>)", "a", "b").Output);

    [TestMethod]
    public void AnIgnoredChange_IsPartOfTheCommonLines() => Assert.AreEqual(
        (0, "1-1:0,1;", string.Empty),
        new DiffRun().With("a", string.Empty).With("b", "\n").Run("-B", "--unchanged-group-format=%df-%dF:%dn,%dN;", "a", "b"));

    [TestMethod]
    public void FilesThatAreTheSame_AreWrittenWhole()
    {
        DiffRun run = new DiffRun().With("a", "1\n").With("b", "1\n");

        Assert.AreEqual((0, "1\nFiles a and b are identical\n", string.Empty), run.Run("-s", "-D", "N", "a", "b"));
        Assert.AreEqual((0, "1\nFiles a and a are identical\n", string.Empty), run.Run("-s", "-D", "N", "a", "a"));
        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-q", "-D", "N", "a", "a"));
    }

    [TestMethod]
    public void AFileComparedWithItselfSideBySide_IsWritten()
    {
        DiffRun run = new DiffRun().With("a", "1\n").With("z", "\0");

        Assert.AreEqual((0, "1\t1\n", string.Empty), run.Run("-y", "-W", "14", "a", "a"));
        Assert.AreEqual((0, "1\t1\n", string.Empty), run.RunWithInput("1\n", "-y", "-W", "14", "-", "-"));
        Assert.AreEqual((0, string.Empty, string.Empty), run.Run("-y", "z", "z"));
        Assert.AreEqual((0, "\0\n", string.Empty), run.Run("-a", "-D", "N", "z", "z"));
    }

    [TestMethod]
    public void AFileComparedWithItselfThatCannotBeRead_IsComplainedOf()
    {
        DiffRun run = new DiffRun().With("a", "1\n");
        run.Failures["locked"] = new UnauthorizedAccessException();
        DiffRun small = new() { Limits = (1, 1) };
        small.With("a", "12\n");

        Assert.AreEqual((2, string.Empty, "diff: locked: Permission denied\n"), run.Run("-D", "N", "locked", "locked"));
        Assert.AreEqual(2, small.Run("-a", "-D", "N", "a", "a").ExitCode);
    }

    [TestMethod]
    [DataRow("d", "e")]
    [DataRow("d", "d")]
    [DataRow("d", "missing")]
    public void Directories_AreRefused(string old, string @new) => Assert.AreEqual(
        (2, string.Empty, "diff: -D option not supported with directories\n"),
        new DiffRun().Folder("d", "e").Run("-N", "-D", "N", old, @new));

    [TestMethod]
    [DataRow("diff: conflicting --old-group-format option value 'y'", "--old-group-format=x", "--old-group-format=y")]
    [DataRow("diff: conflicting --line-format option value 'x'", "--old-line-format=y", "--line-format=x")]
    [DataRow("diff: conflicting -D option value '%='", "--unchanged-group-format=x", "-D", "A")]
    [DataRow("diff: conflicting -D option value '#ifndef B\\n%<#endif /* ! B */\\n'", "--ifdef=A", "--ifdef=B")]
    [DataRow("diff: conflicting output style options", "-D", "A", "-u")]
    public void ConflictingFormats_AreRefused(string expected, params string[] options) => Assert.AreEqual(
        (2, string.Empty, $"{expected}\ndiff: Try 'diff --help' for more information.\n"),
        Files().Run([.. options, "a", "b"]));

    [TestMethod]
    public void TheSameFormatTwice_IsAccepted() =>
        Assert.AreEqual(1, Files().Run("--line-format=%L", "--line-format=%L", "-D", "N", "-D", "N", "a", "b").ExitCode);

    [TestMethod]
    [DataRow("--line-format=%1000001dn")]
    [DataRow("--changed-group-format=%600000dn%.600000dn")]
    [DataRow("--old-group-format=%2147483647dn%2147483647dn")]
    public void AFormatThatPadsTooFar_IsRefused(string option) => Assert.AreEqual(
        (2, string.Empty, "snip diff: a format that pads to more than 1000000 columns is not written.\n"),
        Files().Run(option, "a", "b"));

    [TestMethod]
    public void ARunThatPadsTooMuchToBeHeld_Ends()
    {
        DiffRun run = Files();
        run.MostPaddingHeld = 25;

        (int exitCode, string output, string error) = run.Run("--line-format=%10dn", "a", "b");

        Assert.AreEqual((2, 20), (exitCode, output.Length));
        Assert.AreEqual("snip diff: the formats pad to more than 25 columns in all, which is not held in memory.\n", error);
    }

    [TestMethod]
    public void ARunWrittenToAStream_PadsWithoutThatBound()
    {
        DiffRun run = Files();
        run.MostPaddingHeld = 25;
        using MemoryStream bytes = new();
        using StreamWriter output = new(bytes);
        using StringWriter error = new();
        using StringReader input = new(string.Empty);

        int exitCode = run.Command().Run(
            new Command.Abstractions.SnipInvocation(["--line-format=%10dn", "a", "b"], input, output, error, CancellationToken.None));

        Assert.AreEqual((1, 70L), (exitCode, bytes.Length));
    }

    [TestMethod]
    public void ConditionsNestedTooDeep_AreRefused()
    {
        string deepest = string.Concat(Enumerable.Repeat("%(1=1?", 100));

        Assert.AreEqual(1, Files().Run($"--changed-group-format={deepest}", "a", "b").ExitCode);
        Assert.AreEqual(
            (2, string.Empty, "snip diff: conditions more than 100 deep are not read.\n"),
            Files().Run($"--changed-group-format={string.Concat(Enumerable.Repeat("%(1=1?", 50_000))}", "a", "b"));
    }

    [TestMethod]
    public void ACancelledRun_StopsWritingItsGroups()
    {
        using CancellationTokenSource cancelled = new();
        cancelled.Cancel();
        using StringReader input = new(string.Empty);

        Assert.ThrowsExactly<OperationCanceledException>(() => Files().RunOn(input, cancelled.Token, "-D", "N", "a", "b"));
    }
}
