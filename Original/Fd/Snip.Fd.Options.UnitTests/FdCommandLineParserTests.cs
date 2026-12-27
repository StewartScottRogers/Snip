namespace Snip.Fd.Options;

[TestClass]
public sealed class FdCommandLineParserTests
{
    private const string Footer = "\n\nFor more information, try '--help'.\n";

    private static FdOptions ParseOk(params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.AreEqual(string.Empty, result.ErrorText);
        Assert.AreEqual(0, result.ExitCode);
        Assert.IsNotNull(result.Options);
        return result.Options;
    }

    private static void AssertError(string expected, int exitCode, params string[] arguments)
    {
        FdParseResult result = FdCommandLineParser.Parse(arguments, "fd", unix: true);
        Assert.IsNull(result.Options);
        Assert.AreEqual(exitCode, result.ExitCode);
        Assert.AreEqual(expected, result.ErrorText);
    }

    [TestMethod]
    public void Parse_NoArguments_GivesDefaults()
    {
        FdOptions options = FdCommandLineParser.Parse([], "fd").Options!;

        Assert.AreEqual(new FdOptions().Pattern, options.Pattern);
        Assert.IsEmpty(options.SearchPaths);
        Assert.IsFalse(options.Hidden || options.NoIgnore || options.Glob || options.AbsolutePath || options.NullSeparator);
        Assert.IsNull(options.MaxDepth);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FdCommandLineParser.Parse(null!, "fd"));
        Assert.ThrowsExactly<ArgumentNullException>(() => FdCommandLineParser.Parse([], null!));
    }

    [TestMethod]
    public void Parse_Positionals_FirstIsPatternRestArePaths()
    {
        FdOptions options = ParseOk("main", "src", "-", "docs");

        Assert.AreEqual("main", options.Pattern);
        CollectionAssert.AreEqual(new[] { "src", "-", "docs" }, options.SearchPaths.ToArray());
    }

    [TestMethod]
    public void Parse_DoubleDash_MakesEverythingAfterPositional()
    {
        FdOptions options = ParseOk("-H", "--", "-x", "--", "--nope");

        Assert.IsTrue(options.Hidden);
        Assert.AreEqual("-x", options.Pattern);
        CollectionAssert.AreEqual(new[] { "--", "--nope" }, options.SearchPaths.ToArray());
    }

    [TestMethod]
    [DataRow("zzz", "")]
    [DataRow("zzz", "src", "")]
    [DataRow("", "")]
    [DataRow("zzz", "--", "")]
    [DataRow("zzz", "", "-H")]
    [DataRow("zzz", "", "-Hz")]
    [DataRow("zzz", "", "-t")]
    [DataRow("zzz", "", "-t", "zz")]
    [DataRow("zzz", "", "-x", "a", "-X", "b")]
    public void Parse_EmptySearchPath_IsRefusedAsAMissingValue(params string[] arguments)
    {
        AssertError("error: a value is required for '[path]...' but none was supplied" + Footer, 2, arguments);
    }

    [TestMethod]
    public void Parse_UnknownOptionAfterAnEmptySearchPath_IsReportedFirst()
    {
        AssertError(
            "error: unexpected argument '--nope' found\n\n  tip: a similar argument exists: '--ignore'\n\nUsage: fd <pattern> <path>..." + Footer,
            2,
            "zzz",
            "",
            "--nope");
    }

    [TestMethod]
    public void Parse_EmptyPattern_IsAccepted()
    {
        FdOptions options = ParseOk(string.Empty, "src");

        Assert.AreEqual(string.Empty, options.Pattern);
        CollectionAssert.AreEqual(new[] { "src" }, options.SearchPaths.ToArray());
    }

    [TestMethod]
    public void Parse_CombinedShortFlags_SetsEach()
    {
        FdOptions options = ParseOk("-HIa0g", "a");

        Assert.IsTrue(options.Hidden && options.NoIgnore && options.AbsolutePath && options.NullSeparator && options.Glob);
        Assert.AreEqual("a", options.Pattern);
    }

    [TestMethod]
    public void Parse_LongFlags_SetEach()
    {
        FdOptions options = ParseOk("--hidden", "--no-ignore", "--absolute-path", "--print0", "--glob", "--hidden");

        Assert.IsTrue(options.Hidden && options.NoIgnore && options.AbsolutePath && options.NullSeparator && options.Glob);
    }

    [TestMethod]
    public void Parse_ValueForms_AllTakeTheValue()
    {
        FdOptions options = ParseOk("-e", "rs", "-emd", "-e=txt", "--extension=json", "--extension", "", "-d1", "--maxdepth", "7", "--max-depth=+3");

        CollectionAssert.AreEqual(new[] { "rs", "md", "txt", "json", "" }, options.Extensions.ToArray());
        Assert.AreEqual(3UL, options.MaxDepth);
    }

    [TestMethod]
    public void Parse_FlagThenValueInCluster_TakesRestAsValue()
    {
        FdOptions options = ParseOk("-Htf", "-Hd", "2", "-e", "-");

        Assert.IsTrue(options.Hidden);
        CollectionAssert.AreEqual(new[] { FdFileType.File }, options.FileTypes.ToArray());
        Assert.AreEqual(2UL, options.MaxDepth);
        CollectionAssert.AreEqual(new[] { "-" }, options.Extensions.ToArray());
    }

    [TestMethod]
    public void Parse_Types_AppendInOrder()
    {
        FdOptions options = ParseOk("-t", "f", "--type=dir", "-td", "--type", "executable");

        CollectionAssert.AreEqual(
            new[] { FdFileType.File, FdFileType.Directory, FdFileType.Directory, FdFileType.Executable },
            options.FileTypes.ToArray());
    }

    [TestMethod]
    public void Parse_Exec_TakesArgumentsUpToSemicolon()
    {
        FdOptions options = ParseOk("-x", "echo", "-H", "--", ";", "-e", "rs", "--exec", "cmd", "/c", "echo");

        Assert.HasCount(2, options.ExecCommands);
        CollectionAssert.AreEqual(new[] { "echo", "-H", "--" }, options.ExecCommands[0].ToArray());
        CollectionAssert.AreEqual(new[] { "cmd", "/c", "echo" }, options.ExecCommands[1].ToArray());
        CollectionAssert.AreEqual(new[] { "rs" }, options.Extensions.ToArray());
        Assert.IsFalse(options.Hidden);
    }

    [TestMethod]
    public void Parse_ExecWithAttachedValue_TakesOnlyThatValue()
    {
        FdOptions options = ParseOk("--exec=echo", "foo", "-Hxls", "bar");

        CollectionAssert.AreEqual(new[] { "echo" }, options.ExecCommands[0].ToArray());
        CollectionAssert.AreEqual(new[] { "ls" }, options.ExecCommands[1].ToArray());
        Assert.AreEqual("foo", options.Pattern);
        CollectionAssert.AreEqual(new[] { "bar" }, options.SearchPaths.ToArray());
    }

    [TestMethod]
    [DataRow(new[] { "-x" })]
    [DataRow(new[] { "--exec", ";" })]
    public void Parse_ExecWithoutCommand_GivesValueRequired(string[] arguments)
    {
        AssertError("error: a value is required for '--exec <cmd>...' but none was supplied" + Footer, 2, arguments);
    }

    [TestMethod]
    [DataRow("--max-depth <depth>", new[] { "-d" })]
    [DataRow("--max-depth <depth>", new[] { "-d", "-1" })]
    [DataRow("--max-depth <depth>", new[] { "-d", "--" })]
    [DataRow("--max-depth <depth>", new[] { "-Hd" })]
    [DataRow("--extension <ext>", new[] { "-e", "-H" })]
    [DataRow("--extension <ext>", new[] { "--extension" })]
    public void Parse_ValueMissing_GivesValueRequired(string usage, string[] arguments)
    {
        AssertError($"error: a value is required for '{usage}' but none was supplied" + Footer, 2, arguments);
    }

    [TestMethod]
    public void Parse_TypeMissing_GivesValueRequiredWithPossibleValues()
    {
        AssertError(
            "error: a value is required for '--type <filetype>' but none was supplied\n" +
            "  [possible values: file, directory, symlink, block-device, char-device, executable, empty, socket, pipe]" + Footer,
            2,
            "-t");
    }

    [TestMethod]
    [DataRow("q")]
    [DataRow("F")]
    public void Parse_UnknownType_GivesInvalidValue(string value)
    {
        AssertError(
            $"error: invalid value '{value}' for '--type <filetype>'\n" +
            "  [possible values: file, directory, symlink, block-device, char-device, executable, empty, socket, pipe]" + Footer,
            2,
            "--type", value);
    }

    [TestMethod]
    [DataRow("x", "invalid digit found in string", new[] { "-d", "x" })]
    [DataRow("rs", "invalid digit found in string", new[] { "-drs" })]
    [DataRow("-1", "invalid digit found in string", new[] { "-d=-1" })]
    [DataRow("", "cannot parse integer from empty string", new[] { "-d", "" })]
    [DataRow("", "cannot parse integer from empty string", new[] { "-d=" })]
    [DataRow("99999999999999999999", "number too large to fit in target type", new[] { "--max-depth", "99999999999999999999" })]
    public void Parse_BadDepth_GivesInvalidValue(string value, string problem, string[] arguments)
    {
        AssertError($"error: invalid value '{value}' for '--max-depth <depth>': {problem}" + Footer, 2, arguments);
    }

    [TestMethod]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd [OPTIONS] [pattern] [path]...", new[] { "--nope" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd [OPTIONS] [pattern] [path]...", new[] { "--nope=3" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd --hidden [pattern] [path]...", new[] { "-H", "--nope" })]
    [DataRow("--hid", "a similar argument exists: '--hidden'", "fd --hidden <pattern> [path]...", new[] { "foo", "--hid" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd <pattern> <path>...", new[] { "foo", "bar", "--nope" })]
    [DataRow("--extensio", "a similar argument exists: '--extension'", "fd --max-depth <depth> --hidden --extension <ext> [pattern] [path]...", new[] { "-d", "3", "-H", "--extensio", "x" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd --extension <ext> --hidden [pattern] [path]...", new[] { "-H", "-e", "rs", "-H", "--nope" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd --extension <ext> [pattern] [path]...", new[] { "-e", "rs", "-e", "md", "--nope" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd --absolute-path --exec <cmd>... [pattern] [path]...", new[] { "-a", "-x", "echo", ";", "--nope" })]
    [DataRow("--nope", "a similar argument exists: '--ignore'", "fd --print0 --glob --type <filetype> [pattern] [path]...", new[] { "-0", "-g", "-t", "f", "--nope" })]
    [DataRow("--max", "a similar argument exists: '--maxdepth'", "fd --max-depth <depth> [pattern] [path]...", new[] { "--max" })]
    [DataRow("--zzzzzzzzz", "to pass '--zzzzzzzzz' as a value, use '-- --zzzzzzzzz'", "fd [OPTIONS] [pattern] [path]...", new[] { "--zzzzzzzzz" })]
    [DataRow("-z", "to pass '-z' as a value, use '-- -z'", "fd [OPTIONS] [pattern] [path]...", new[] { "-H", "-z" })]
    [DataRow("-z", "to pass '-z' as a value, use '-- -z'", "fd [OPTIONS] [pattern] [path]...", new[] { "-Hz" })]
    [DataRow("-z", "to pass '-z' as a value, use '-- -z'", "fd [OPTIONS] [pattern] [path]...", new[] { "foo", "-z" })]
    [DataRow("--hid", "a similar argument exists: '--hidden'", "fd --hidden --extension <ext> [pattern] [path]...", new[] { "-H", "-e", "rs", "--hid" })]
    [DataRow("-=", "to pass '-=' as a value, use '-- -='", "fd [OPTIONS] [pattern] [path]...", new[] { "-H=1" })]
    public void Parse_UnknownArgument_GivesClapsErrorWithTipAndUsage(string shown, string tip, string usage, string[] arguments)
    {
        AssertError($"error: unexpected argument '{shown}' found\n\n  tip: {tip}\n\nUsage: {usage}" + Footer, 2, arguments);
    }

    [TestMethod]
    [DataRow(new[] { "--hidden=x" })]
    [DataRow(new[] { "foo", "-e", "rs", "--hidden=x" })]
    public void Parse_FlagWithValue_GivesUnexpectedValue(string[] arguments)
    {
        AssertError(
            "error: unexpected value 'x' for '--hidden' found; no more were expected\n\nUsage: fd --hidden [pattern] [path]..." + Footer,
            2,
            arguments);
    }

    [TestMethod]
    [DataRow("--list-details", new[] { "--list-details" })]
    [DataRow("--base-directory", new[] { "--base-directory", "x" })]
    [DataRow("-l", new[] { "-Hl" })]
    public void Parse_UnportedFdOption_ReportsNotYetPorted(string shown, string[] arguments)
    {
        AssertError($"snip find: option '{shown}' is not yet ported from fd.\n", 2, arguments);
    }

    [TestMethod]
    public void Parse_OwnerOnWindowsBuild_IsUnknownAsFdOnWindows()
    {
        FdParseResult longResult = FdCommandLineParser.Parse(["--owner"], "fd.exe", unix: false);
        FdParseResult shortResult = FdCommandLineParser.Parse(["-o"], "fd.exe", unix: false);

        StringAssert.StartsWith(longResult.ErrorText, "error: unexpected argument '--owner' found");
        StringAssert.StartsWith(shortResult.ErrorText, "error: unexpected argument '-o' found");
        Assert.AreEqual(2, shortResult.ExitCode);
    }

    [TestMethod]
    public void Parse_TimeOptionsAndTheirAliases_KeepEveryOccurrenceInOrder()
    {
        FdOptions options = ParseOk(
            "--changed-within", "1d", "--change-newer-than=2d", "--newer", "3d", "--changed-after", "nonsense",
            "--changed-before=2020-01-01", "--change-older-than", "1h", "--older", "@0");

        CollectionAssert.AreEqual(new[] { "1d", "2d", "3d", "nonsense" }, options.ChangedWithin.ToArray());
        CollectionAssert.AreEqual(new[] { "2020-01-01", "1h", "@0" }, options.ChangedBefore.ToArray());
    }

    [TestMethod]
    public void Parse_TimeOptionWithoutValue_FailsAsClapDoes()
    {
        AssertError("error: a value is required for '--changed-within <date|dur>' but none was supplied" + Footer, 2, "--changed-within");
        AssertError("error: a value is required for '--changed-before <date|dur>' but none was supplied" + Footer, 2, "--older");
    }
}
