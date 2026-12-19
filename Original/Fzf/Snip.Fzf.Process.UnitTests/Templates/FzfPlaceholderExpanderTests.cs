using System.Text.RegularExpressions;
using Snip.Fzf.Process.Running;

namespace Snip.Fzf.Process.Templates;

/// <summary>
/// fzf 0.76.0's placeholder expansion, measured on 2026-12-18 with
/// <c>--multi --bind 'load:pos(N)+become(echo TEMPLATE)+abort'</c> over the four lines of
/// <see cref="FakePlaceholderState.Fixture"/>: the Linux binary in WSL under <c>script</c> with a logging
/// <c>$SHELL</c>, and the Windows <c>fzf.exe</c> with a logging <c>SHELL</c> program (an unrecognised name
/// for POSIX quoting, <c>cmdx.exe</c> for cmd, <c>pwshx.exe</c> for pwsh). Every POSIX expansion was the
/// same on both, temporary file paths aside. Where an expected value says "Source", it is read from
/// <c>replacePlaceholder</c> and <c>buildPlusList</c> because no terminal run reaches that state.
/// </summary>
[TestClass]
public sealed class FzfPlaceholderExpanderTests
{
    private static readonly FzfShell PosixShell = FzfShell.Choose(FzfPlatform.Unix, "/bin/sh", string.Empty);

    [TestMethod]
    [DataRow(0, "'  alpha  beta gamma  '")]
    [DataRow(1, "'one:two:three:'")]
    [DataRow(2, "'it'\\''s \"quoted\" $x \\back'")]
    [DataRow(3, "'x;y::z;'")]
    public void Expand_CurrentItem_InsertsItQuoted(int index, string expected)
    {
        Assert.AreEqual("echo " + expected, Expand("echo {}", FakePlaceholderState.At(index)));
    }

    [TestMethod]
    [DataRow("{+}", "'one:two:three:'")]
    [DataRow("{+s}", "'one:two:three:'")]
    [DataRow("{n}", "1")]
    [DataRow("{+n}", "1")]
    [DataRow("{r}", "one:two:three:")]
    [DataRow("{sr}", "one:two:three:")]
    [DataRow("{*}", "'  alpha  beta gamma  ' 'one:two:three:' 'it'\\''s \"quoted\" $x \\back' 'x;y::z;'")]
    [DataRow("{*n}", "0 1 2 3")]
    public void Expand_ItemFlagsWithNothingMarked_ReadTheCurrentOrEveryMatchingItem(string template, string expected)
    {
        Assert.AreEqual(expected, Expand(template, FakePlaceholderState.At(1)));
    }

    [TestMethod]
    public void Expand_RawItemWithSpaces_KeepsThemUnquoted()
    {
        Assert.AreEqual("  alpha  beta gamma  ", Expand("{r}", FakePlaceholderState.At(0)));
    }

    [TestMethod]
    public void Expand_MarkedItems_InsertThemInMarkingOrder()
    {
        // Measured: pos(3)+toggle+pos(1)+toggle+pos(2) then {+} {+n} {} {+1} {n} {*n}.
        FakePlaceholderState state = new()
        {
            CurrentItem = FakePlaceholderState.Fixture[1],
            SelectedItems = [FakePlaceholderState.Fixture[2], FakePlaceholderState.Fixture[0]],
        };

        string command = Expand("echo {+} {+n} {} {+1} {n} {*n}", state);

        Assert.AreEqual("echo 'it'\\''s \"quoted\" $x \\back' '  alpha  beta gamma  ' 2 0 'one:two:three:' 'it'\\''s' 'alpha' 1 0 1 2 3", command);
    }

    [TestMethod]
    public void Expand_ForcePlus_MakesEveryItemPlaceholderReadTheMarkedItems()
    {
        // Source: forcePlus selects the marked list for {} as the + flag does.
        FakePlaceholderState state = new() { CurrentItem = FakePlaceholderState.Fixture[1], SelectedItems = [FakePlaceholderState.Fixture[3], FakePlaceholderState.Fixture[0]] };

        using FzfExpandedCommand command = Expander(PosixShell).Expand("{} {1}", true, state);

        Assert.AreEqual("'x;y::z;' '  alpha  beta gamma  ' 'x;y::z;' 'alpha'", command.Command);
    }

    [TestMethod]
    [DataRow("{q}", "e", "'e'")]
    [DataRow("{fzf:query}", "e", "'e'")]
    [DataRow("{q:1}", "ab cd  ef", "'ab'")]
    [DataRow("{q:2..}", "ab cd  ef  ", "'cd  ef'")]
    [DataRow("{q:s2..}", "ab cd  ef  ", "'cd  ef  '")]
    [DataRow("{q:0}", "ab", "{q:0}")]
    [DataRow("{q:s0}", "ab", "{q:0}")]
    public void Expand_Query_InsertsItOrItsFields(string template, string query, string expected)
    {
        FakePlaceholderState state = new() { Query = query, CurrentItem = FakePlaceholderState.Fixture[0] };

        Assert.AreEqual(expected, Expand(template, state));
    }

    [TestMethod]
    public void Expand_FzfNames_InsertTheLastActionRawAndThePromptQuoted()
    {
        FakePlaceholderState state = new() { Prompt = "P> ", LastActionName = "position", CurrentItem = FakePlaceholderState.Fixture[0] };

        Assert.AreEqual("position 'P> '", Expand("{fzf:action} {fzf:prompt}", state));
    }

    [TestMethod]
    [DataRow(0, "{1}", "'alpha'")]
    [DataRow(1, "{1}", "'one:two:three:'")]
    [DataRow(2, "{1}", "'it'\\''s'")]
    [DataRow(0, "{-1}", "'gamma'")]
    [DataRow(2, "{-1}", "'\\back'")]
    [DataRow(0, "{2..3}", "'beta gamma'")]
    [DataRow(1, "{2..3}", "''")]
    [DataRow(2, "{2..3}", "'\"quoted\" $x'")]
    [DataRow(0, "{..2}", "'alpha  beta'")]
    [DataRow(2, "{..2}", "'it'\\''s \"quoted\"'")]
    [DataRow(0, "{2..}", "'beta gamma'")]
    [DataRow(2, "{2..}", "'\"quoted\" $x \\back'")]
    [DataRow(0, "{..}", "'alpha  beta gamma'")]
    [DataRow(0, "{1,3}", "'alpha  gamma'")]
    [DataRow(2, "{1,3}", "'it'\\''s $x'")]
    [DataRow(0, "{-2..-1}", "'beta gamma'")]
    [DataRow(2, "{-2..-1}", "'$x \\back'")]
    [DataRow(0, "{s1}", "'alpha  '")]
    [DataRow(2, "{s1}", "'it'\\''s '")]
    [DataRow(0, "{s..}", "'alpha  beta gamma  '")]
    [DataRow(0, "{r1}", "alpha")]
    [DataRow(2, "{r1}", "it's")]
    [DataRow(0, "{5}", "''")]
    public void Expand_FieldExpressionWithAwkFields_InsertsTheFieldsTrimmedAndQuoted(int index, string template, string expected)
    {
        Assert.AreEqual(expected, Expand(template, FakePlaceholderState.At(index)));
    }

    [TestMethod]
    [DataRow(1, "{2}", "'two'")]
    [DataRow(0, "{2}", "''")]
    [DataRow(1, "{2..}", "'two:three'")]
    [DataRow(3, "{2..}", "':z;'")]
    [DataRow(1, "{-1}", "''")]
    [DataRow(3, "{-1}", "'z;'")]
    [DataRow(1, "{s2..}", "'two:three'")]
    [DataRow(1, "{..}", "'one:two:three'")]
    [DataRow(0, "{..}", "'alpha  beta gamma'")]
    public void Expand_FieldExpressionWithLiteralDelimiter_DropsTheLastDelimiter(int index, string template, string expected)
    {
        // Measured with -d:.
        FzfPlaceholderExpander expander = new(new FzfPlaceholderSettings(PosixShell, FzfPlaceholderDelimiter.OfLiteral(":"), false, "\n"), new RecordingTemporaryFileStore());

        using FzfExpandedCommand command = expander.Expand(template, false, FakePlaceholderState.At(index));

        Assert.AreEqual(expected, command.Command);
    }

    [TestMethod]
    [DataRow(1, "{1..2}", "'one:two'")]
    [DataRow(3, "{1..2}", "'x;y'")]
    [DataRow(1, "{..}", "'one:two:three'")]
    [DataRow(3, "{..}", "'x;y::z'")]
    [DataRow(2, "{..}", "'it'\\''s \"quoted\" $x \\back'")]
    public void Expand_FieldExpressionWithPatternDelimiter_DropsTheLastMatchAtTheEnd(int index, string template, string expected)
    {
        // Measured with -d '[:;]+'.
        FzfPlaceholderExpander expander = new(new FzfPlaceholderSettings(PosixShell, FzfPlaceholderDelimiter.OfPattern(new Regex("[:;]+")), false, "\n"), new RecordingTemporaryFileStore());

        using FzfExpandedCommand command = expander.Expand(template, false, FakePlaceholderState.At(index));

        Assert.AreEqual(expected, command.Command);
    }

    [TestMethod]
    [DataRow("{0}", "{0}")]
    [DataRow("{1..0}", "{1..0}")]
    [DataRow("{.}", "{.}")]
    [DataRow("{1.}", "{1.}")]
    [DataRow("{1,}", "{1,}")]
    [DataRow("{-1..2}", "{-1..2}")]
    [DataRow("{+.}", "{.}")]
    [DataRow("{x}", "{x}")]
    [DataRow("{qq}", "{qq}")]
    [DataRow("{nn}", "{nn}")]
    [DataRow("{rn}", "{rn}")]
    public void Expand_UnknownOrInvalidPlaceholder_IsLeftAsWrittenWithoutItsFlags(string template, string expected)
    {
        Assert.AreEqual("echo " + expected, Expand("echo " + template, FakePlaceholderState.At(0)));
    }

    [TestMethod]
    [DataRow("\\{}", "{}")]
    [DataRow("\\\\{}", "\\{}")]
    [DataRow("\\{q}", "{q}")]
    public void Expand_EscapedPlaceholder_LosesOneBackslashAndStaysLiteral(string template, string expected)
    {
        Assert.AreEqual(expected, Expand(template, FakePlaceholderState.At(0)));
    }

    [TestMethod]
    public void Expand_NothingMatchesAndOnlyItemPlaceholders_IsNotRunnable()
    {
        // Measured: with --query=zzz, become(echo {}) and become(echo {+}) did not run.
        using FzfExpandedCommand command = Expander(PosixShell).Expand("echo {} {+}", false, FakePlaceholderState.NoMatch());

        Assert.IsFalse(command.IsRunnable);
        Assert.AreEqual("echo  ", command.Command);
    }

    [TestMethod]
    public void Expand_NothingMatchesWithQuery_InsertsEmptyItemsAndAQuotedPairForTheIndex()
    {
        // Measured: --query=zzz, echo {q} {} {n} {+} {1} {*}.
        using FzfExpandedCommand command = Expander(PosixShell).Expand("echo {q} {} {n} {+} {1} {*}", false, FakePlaceholderState.NoMatch());

        Assert.IsTrue(command.IsRunnable);
        Assert.AreEqual("echo 'zzz' '' '' '' '' ", command.Command);
    }

    [TestMethod]
    public void Expand_NothingMatchesWithMarkedItems_RunsWithTheMarkedItems()
    {
        // Source: buildPlusList is valid for {+} when items are marked, with an empty current item.
        FakePlaceholderState state = new() { Query = "zzz", MatchedItems = [], SelectedItems = [FakePlaceholderState.Fixture[2]] };

        using FzfExpandedCommand command = Expander(PosixShell).Expand("echo {+} {}", false, state);

        Assert.IsTrue(command.IsRunnable);
        Assert.AreEqual("echo 'it'\\''s \"quoted\" $x \\back' ''", command.Command);
    }

    [TestMethod]
    public void Expand_NothingMatchesAndNoPlaceholder_IsRunnable()
    {
        using FzfExpandedCommand command = Expander(PosixShell).Expand("echo hi", false, FakePlaceholderState.NoMatch());

        Assert.IsTrue(command.IsRunnable);
        Assert.AreEqual("echo hi", command.Command);
    }

    [TestMethod]
    public void ExpandWithoutItems_ItemPlaceholders_InsertNothing()
    {
        // Source: replacePlaceholderInInitialCommand passes no items at all.
        RecordingTemporaryFileStore store = new();
        FakePlaceholderState state = new() { Query = "q", CurrentItem = FakePlaceholderState.Fixture[0] };

        using FzfExpandedCommand command = Expander(PosixShell, store).ExpandWithoutItems("cmd {q} {} {n} {1} {+f}", state);

        Assert.IsTrue(command.IsRunnable);
        Assert.AreEqual("cmd 'q'    /tmp/fzf-temp-1", command.Command);
        Assert.AreEqual("\n", store.Files["/tmp/fzf-temp-1"]);
    }

    [TestMethod]
    public void Expand_AnsiItem_StripsEscapesOnlyWithAnsi()
    {
        // Measured with "\e[31mred\e[0m plain": {} {1} {r} and the {+f} file.
        FakePlaceholderItem item = new(0, "\u001b[31mred\u001b[0m plain", "red plain");
        FakePlaceholderState state = new() { CurrentItem = item };
        RecordingTemporaryFileStore plainStore = new();
        RecordingTemporaryFileStore ansiStore = new();

        using FzfExpandedCommand plain = new FzfPlaceholderExpander(new FzfPlaceholderSettings(PosixShell, FzfPlaceholderDelimiter.Awk, false, "\n"), plainStore).Expand("{} {1} {r} {+f}", false, state);
        using FzfExpandedCommand ansi = new FzfPlaceholderExpander(new FzfPlaceholderSettings(PosixShell, FzfPlaceholderDelimiter.Awk, true, "\n"), ansiStore).Expand("{} {1} {r} {+f}", false, state);

        Assert.AreEqual("'\u001b[31mred\u001b[0m plain' '\u001b[31mred\u001b[0m' \u001b[31mred\u001b[0m plain /tmp/fzf-temp-1", plain.Command);
        Assert.AreEqual("\u001b[31mred\u001b[0m plain\n", plainStore.Files["/tmp/fzf-temp-1"]);
        Assert.AreEqual("'red plain' 'red' red plain /tmp/fzf-temp-1", ansi.Command);
        Assert.AreEqual("red plain\n", ansiStore.Files["/tmp/fzf-temp-1"]);
    }

    [TestMethod]
    [DataRow("{f}", 1, "one:two:three:\n")]
    [DataRow("{+f}", 0, "  alpha  beta gamma  \n")]
    [DataRow("{nf}", 1, "1\n")]
    [DataRow("{fn}", 1, "1\n")]
    [DataRow("{+f1}", 0, "alpha\n")]
    [DataRow("{*f}", 0, "  alpha  beta gamma  \none:two:three:\nit's \"quoted\" $x \\back\nx;y::z;\n")]
    public void Expand_FileFlag_WritesTheValuesUnquotedOnePerLineAndInsertsThePathRaw(string template, int index, string expected)
    {
        RecordingTemporaryFileStore store = new();

        using FzfExpandedCommand command = Expander(PosixShell, store).Expand("cat " + template, false, FakePlaceholderState.At(index));

        Assert.AreEqual("cat /tmp/fzf-temp-1", command.Command);
        Assert.AreEqual(expected, store.Files["/tmp/fzf-temp-1"]);
        CollectionAssert.AreEqual(new[] { "/tmp/fzf-temp-1" }, command.TemporaryFiles.ToArray());
    }

    [TestMethod]
    public void Expand_FileFlagWithMarks_WritesEachMarkedItemOnItsOwnLine()
    {
        // Measured: pos(3)+toggle+pos(1)+toggle+pos(2) then od -c {+f}.
        RecordingTemporaryFileStore store = new();
        FakePlaceholderState state = new() { CurrentItem = FakePlaceholderState.Fixture[1], SelectedItems = [FakePlaceholderState.Fixture[2], FakePlaceholderState.Fixture[0]] };

        using FzfExpandedCommand command = Expander(PosixShell, store).Expand("od -c {+f}", false, state);

        Assert.AreEqual("it's \"quoted\" $x \\back\n  alpha  beta gamma  \n", store.Files["/tmp/fzf-temp-1"]);
    }

    [TestMethod]
    public void Expand_FileFlagWithPrintZero_EndsEachValueWithNul()
    {
        // Measured with --print0.
        RecordingTemporaryFileStore store = new();
        FzfPlaceholderExpander expander = new(new FzfPlaceholderSettings(PosixShell, FzfPlaceholderDelimiter.Awk, false, "\0"), store);

        using FzfExpandedCommand command = expander.Expand("{+f}", false, FakePlaceholderState.At(1));

        Assert.AreEqual("one:two:three:\0", store.Files["/tmp/fzf-temp-1"]);
    }

    [TestMethod]
    public void Expand_FileFlagWithNothingMatching_WritesAnEmptyItemOrAQuotedPair()
    {
        // Measured: --query=zzz, {q}{+f} held "\n" and {q}{nf} held "''\n".
        RecordingTemporaryFileStore store = new();

        using FzfExpandedCommand command = Expander(PosixShell, store).Expand("{q}{+f} {q}{nf}", false, FakePlaceholderState.NoMatch());

        Assert.AreEqual("'zzz'/tmp/fzf-temp-1 'zzz'/tmp/fzf-temp-2", command.Command);
        Assert.AreEqual("\n", store.Files["/tmp/fzf-temp-1"]);
        Assert.AreEqual("''\n", store.Files["/tmp/fzf-temp-2"]);
    }

    [TestMethod]
    public void Expand_TwoFilePlaceholders_WriteOneFileEach()
    {
        // Measured: echo {f}; od -c {f} named two different files.
        RecordingTemporaryFileStore store = new();

        using FzfExpandedCommand command = Expander(PosixShell, store).Expand("echo {f}; od -c {f}", false, FakePlaceholderState.At(0));

        Assert.AreEqual("echo /tmp/fzf-temp-1; od -c /tmp/fzf-temp-2", command.Command);
        Assert.HasCount(2, command.TemporaryFiles);
    }

    [TestMethod]
    public void Dispose_ExpandedCommand_DeletesItsTemporaryFiles()
    {
        // Measured: after execute(echo {+f} > path.txt; test -f {+f}) the file existed during the command and was gone after.
        RecordingTemporaryFileStore store = new();
        FzfExpandedCommand command = Expander(PosixShell, store).Expand("cat {+f} {nf}", false, FakePlaceholderState.At(0));
        Assert.HasCount(2, store.Files);

        command.Dispose();

        Assert.IsEmpty(store.Files);
        CollectionAssert.AreEqual(new[] { "/tmp/fzf-temp-1", "/tmp/fzf-temp-2" }, store.Deleted);
    }

    [TestMethod]
    public void Expand_FileCannotBeCreated_InsertsNothingAndDeletesNothing()
    {
        // Source: WriteTemporaryFile returns "" when os.CreateTemp fails.
        RecordingTemporaryFileStore store = new() { FailsToCreate = true };

        FzfExpandedCommand command = Expander(PosixShell, store).Expand("cat {+f}", false, FakePlaceholderState.At(0));
        command.Dispose();

        Assert.AreEqual("cat ", command.Command);
        Assert.IsEmpty(store.Deleted);
    }

    [TestMethod]
    public void Expand_CmdShell_QuotesWithCaretsAndKeepsTheBareIndexPair()
    {
        // Measured on Windows with SHELL=cmdx.exe at pos(3): {} {q} {n} {+n} {1} {r} {fzf:prompt} {fzf:action},
        // and with --query=zzz: {q} {} {n} {+} {1} {*}.
        FzfShell cmd = FzfShell.Choose(FzfPlatform.Windows, null, string.Empty);

        string current = Expand("echo {} {q} {n} {+n} {1} {r} {fzf:prompt} {fzf:action}", FakePlaceholderState.At(2), cmd);
        string none = Expand("echo {q} {} {n} {+} {1} {*}", FakePlaceholderState.NoMatch(), cmd);

        Assert.AreEqual("echo ^\"it's \\^\"quoted\\^\" $x \\back^\" ^\"^\" 2 2 ^\"it's^\" it's \"quoted\" $x \\back ^\"^> ^\" position", current);
        Assert.AreEqual("echo ^\"zzz^\" ^\"^\" '' ^\"^\" ^\"^\" ", none);
    }

    [TestMethod]
    public void Expand_PwshShell_DoublesSingleQuotes()
    {
        // Measured on Windows with SHELL=pwshx.exe at pos(3) (the command line showed Go's escaping on top).
        FzfShell pwsh = FzfShell.Choose(FzfPlatform.Windows, "pwsh", string.Empty);

        string command = Expand("echo {} {q} {n} {+n} {1} {r} {fzf:prompt} {fzf:action}", FakePlaceholderState.At(2), pwsh);

        Assert.AreEqual("echo 'it''s \\\"quoted\\\" $x \\back' '' 2 2 'it''s' it's \"quoted\" $x \\back '> ' position", command);
    }

    [TestMethod]
    public void Expand_NullArguments_Throw()
    {
        FzfPlaceholderExpander expander = Expander(PosixShell);

        Assert.ThrowsExactly<ArgumentNullException>(() => expander.Expand(null!, false, FakePlaceholderState.At(0)));
        Assert.ThrowsExactly<ArgumentNullException>(() => expander.Expand("{}", false, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => expander.ExpandWithoutItems(null!, FakePlaceholderState.At(0)));
        Assert.ThrowsExactly<ArgumentNullException>(() => expander.ExpandWithoutItems("{}", null!));
    }

    private static FzfPlaceholderExpander Expander(FzfShell shell, RecordingTemporaryFileStore? store = null) =>
        new(new FzfPlaceholderSettings(shell, FzfPlaceholderDelimiter.Awk, false, "\n"), store ?? new RecordingTemporaryFileStore());

    private static string Expand(string template, FakePlaceholderState state, FzfShell? shell = null)
    {
        using FzfExpandedCommand command = Expander(shell ?? PosixShell).Expand(template, false, state);
        return command.Command;
    }
}
