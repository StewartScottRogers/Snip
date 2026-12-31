namespace Snip.Diff;

[TestClass]
public sealed class DiffColourTests
{
    private const string Cyan = "\e[36m";
    private const string Red = "\e[31m";
    private const string Green = "\e[32m";
    private const string Bold = "\e[1m";
    private const string Off = "\e[0m";

    private static DiffRun Files() => new DiffRun().With("a", "k\nb\n").With("b", "k\nc\n");

    [TestMethod]
    public void TheNormalFormat_IsColoured() => Assert.AreEqual(
        $"{Cyan}2c2{Off}\n{Red}< b{Off}\n---\n{Green}> c{Off}\n",
        Files().Run("--color=always", "a", "b").Output);

    [TestMethod]
    public void TheUnifiedFormat_ColoursHeadersNumbersAndChangedLines() => Assert.AreEqual(
        $"{Bold}--- A{Off}\n{Bold}+++ B{Off}\n{Cyan}@@ -1,2 +1,2 @@{Off}\n k\n{Red}-b{Off}\n{Green}+c{Off}\n",
        Files().Run("--color=always", "-u", "--label=A", "--label=B", "a", "b").Output);

    [TestMethod]
    public void TheContextFormat_ColoursEveryLineOfAHunk() => Assert.AreEqual(
        $"{Bold}*** A{Off}\n{Bold}--- B{Off}\n***************\n{Cyan}*** 1,2 ****{Off}\n{Red}  k{Off}\n{Red}! b{Off}\n"
            + $"{Cyan}--- 1,2 ----{Off}\n{Green}  k{Off}\n{Green}! c{Off}\n",
        Files().Run("--color=always", "-c", "--label=A", "--label=B", "a", "b").Output);

    [TestMethod]
    public void SideBySide_EndsTheColourAfterTheNewline() => Assert.AreEqual(
        $"a\ta\n{Green}      >\tb\n{Off}",
        new DiffRun().With("a", "a\n").With("b", "a\nb\n").Run("--color=always", "-y", "-W", "14", "a", "b").Output);

    [TestMethod]
    public void AnIncompleteLine_EndsItsColourBeforeTheNewline() => Assert.AreEqual(
        $"{Cyan}1c1{Off}\n{Red}< a{Off}\n\\ No newline at end of file\n---\n{Green}> b{Off}\n",
        new DiffRun().With("a", "a").With("b", "b\n").Run("--color=always", "a", "b").Output);

    [TestMethod]
    [DataRow("--color=never")]
    [DataRow("--color")]
    [DataRow("--color=auto")]
    public void WithoutATerminal_OnlyAlwaysColours(string option) =>
        Assert.AreEqual("2c2\n< b\n---\n> c\n", Files().Run(option, "a", "b").Output);

    [TestMethod]
    [DataRow("xterm", true)]
    [DataRow(null, true)]
    [DataRow("dumb", false)]
    public void OnATerminal_AutoColoursUnlessTermIsDumb(string? term, bool coloured)
    {
        DiffRun run = Files();
        run.Terminal = true;
        if (term is not null)
        {
            run.Variables["TERM"] = term;
        }

        Assert.AreEqual(coloured, run.Run("--color", "a", "b").Output.Contains(Cyan, StringComparison.Ordinal));
    }

    [TestMethod]
    public void AWriterThatIsNotTheConsole_IsNotColouredForAuto()
    {
        DiffRun files = Files();
        using StringReader input = new(string.Empty);
        using StringWriter output = new();
        using StringWriter error = new();

        new DiffCommand(files).Run(
            new Command.Abstractions.SnipInvocation(["--color", "a", "b"], input, output, error, CancellationToken.None));

        Assert.AreEqual("2c2\n< b\n---\n> c\n", output.ToString());
    }

    [TestMethod]
    public void TheConsolesOwnOutput_IsATerminalUnlessRedirected()
    {
        using StringWriter console = new();
        using StringWriter other = new();

        Assert.IsTrue(DiffCommand.IsConsoleTerminal(console, console, consoleIsRedirected: false));
        Assert.IsFalse(DiffCommand.IsConsoleTerminal(console, console, consoleIsRedirected: true));
        Assert.IsFalse(DiffCommand.IsConsoleTerminal(other, console, consoleIsRedirected: false));
    }

    [TestMethod]
    [DataRow("ad=7", "\e[7m")]
    [DataRow("ad=", "\e[m")]
    [DataRow("::ad=1;4:de=:", "\e[1;4m")]
    [DataRow("lc=<:rc=>:ec=9", "<32>")]
    [DataRow(@"ad=\101\x42\X4a\18", "\e[ABJ\u00018m")]
    [DataRow(@"ad=\a\b\e\f\n\r\t\v\?\_\q", "\e[\a\b\e\f\n\r\t\v\u007f qm")]
    [DataRow("ad=^?^a^[", "\e[\u007f?\u0001\em")]
    [DataRow(@"ad=\1010", "\e[\bm")]
    [DataRow("ad=1=2", "\e[1=2m")]
    public void APalette_ChangesTheColours(string palette, string added) =>
        Assert.Contains(added, Files().Run("--color=always", $"--palette={palette}", "a", "b").Output);

    [TestMethod]
    [DataRow("zz", "")]
    [DataRow("a", "")]
    [DataRow("a=1", "")]
    [DataRow("adx=1", "")]
    [DataRow("xx=1", "diff: unrecognized prefix: xx\n")]
    [DataRow(@"ad=1\", "diff: unrecognized prefix: ad\n")]
    [DataRow("ad=^", "diff: unrecognized prefix: ad\n")]
    [DataRow("ad=^1", "diff: unrecognized prefix: ad\n")]
    public void APaletteThatCannotBeRead_IsComplainedOfAndColoursNothing(string palette, string before) => Assert.AreEqual(
        (1, "2c2\n< b\n---\n> c\n", before + "diff: unparsable value for --palette\n"),
        Files().Run("--color=always", $"--palette={palette}", "a", "b"));

    [TestMethod]
    public void AfterTheFirstDifference_WhatWasReadOfAPaletteColoursTheRest()
    {
        (int exitCode, string output, string error) = Files()
            .Run("--color=always", "--palette=ln=7:zz", "--from-file=a", "b", "b");

        Assert.AreEqual(1, exitCode);
        Assert.AreEqual($"2c2\n< b\n---\n> c\n\e[7m2c2{Off}\n{Red}< b{Off}\n---\n{Green}> c{Off}\n", output);
        Assert.AreEqual("diff: unparsable value for --palette\n", error);
    }

    [TestMethod]
    public void APaletteWithoutColour_IsNotRead() =>
        Assert.AreEqual((1, "2c2\n< b\n---\n> c\n", string.Empty), Files().Run("--palette=zz", "a", "b"));

    [TestMethod]
    public void ALongPalette_IsRefusedOnlyWhenItWouldColour()
    {
        string palette = "--palette=ad=" + new string('1', 4100);

        Assert.AreEqual(
            (2, string.Empty, "snip diff: a palette over 4096 characters is not coloured with.\n"),
            Files().Run("--color=always", palette, "a", "b"));
        Assert.AreEqual(1, Files().Run(palette, "a", "b").ExitCode);
    }

    [TestMethod]
    [DataRow("C", "diff: invalid color 'a\\t\\'\\\\\\303\\251'")]
    [DataRow("C.UTF-8", "diff: invalid color ‘a\\t'\\\\é’")]
    public void ARefusedColour_IsQuotedForTheLocale(string locale, string expected)
    {
        DiffRun run = Files();
        run.Variables["LC_ALL"] = locale;

        Assert.StartsWith(expected, run.Run("--color=a\t'\\é", "a", "b").Error);
    }
}
