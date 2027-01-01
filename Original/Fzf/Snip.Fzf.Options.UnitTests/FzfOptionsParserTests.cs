using System.Collections.Generic;

namespace Snip.Fzf.Options;

[TestClass]
public sealed class FzfOptionsParserTests
{
    private static FzfOptionsParseResult Parse(params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, _ => null, path => throw new AssertFailedException(path), path => path is "a" or "b");

    private static FzfOptions ParseOptions(params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);
        Assert.IsNull(result.ErrorMessage);
        return result.Options!;
    }

    private static FzfOptionsParseResult ParseWithEnvironment(Dictionary<string, string> environment, Dictionary<string, FzfDefaultOptionsFile> files, params string[] arguments) =>
        FzfOptionsParser.Parse(arguments, name => environment.GetValueOrDefault(name), path => files[path]);

    [TestMethod]
    public void Parse_NoArguments_GivesFzfDefaults()
    {
        FzfOptions options = ParseOptions();

        Assert.AreEqual(FzfOptions.Default, options);
        Assert.IsTrue(options.Extended);
        Assert.IsTrue(options.Sort);
        Assert.AreEqual(FzfCaseMode.Smart, options.CaseMode);
        CollectionAssert.AreEqual(new[] { FzfTiebreak.Length }, options.Tiebreak.ToArray());
        Assert.IsNull(options.Multi);
        Assert.AreEqual(2, FzfOptionsParseResult.ErrorExitCode);
    }

    [TestMethod]
    [DataRow("unknown option: --nope", "--nope")]
    [DataRow("unknown option: --nope", "--nope=1")]
    [DataRow("unknown option: -xf", "-xf", "a")]
    [DataRow("unknown option: -", "-")]
    [DataRow("unknown option: extra", "-f", "a", "extra")]
    [DataRow("unknown option: x", "-m", "x")]
    [DataRow("unknown option: xx", "--gap", "xx")]
    [DataRow("unknown option: --no-disabled", "--no-disabled")]
    [DataRow("unknown option: --no-version", "--no-version")]
    [DataRow("query string required", "-f")]
    [DataRow("query string required", "--query")]
    [DataRow("nth expression required", "-n")]
    [DataRow("invalid sort criterion: bogus", "-f", "x", "--tiebreak=bogus")]
    [DataRow("invalid sort criterion: -f", "--tiebreak", "-f", "a")]
    [DataRow("duplicate sort criteria: index", "--tiebreak=index,index")]
    [DataRow("index should be the last criterion", "--tiebreak=index,length")]
    [DataRow("invalid format: abc", "-f", "x", "-n", "abc")]
    [DataRow("invalid scoring scheme: bad (expected: default|path|history)", "-f", "x", "--scheme=bad")]
    [DataRow("scoring scheme required (default|path|history)", "--scheme")]
    [DataRow("invalid algorithm (expected: v1 or v2)", "-f", "main", "--algo=v3")]
    [DataRow("invalid algorithm (expected: v1 or v2)", "--algo=V1")]
    [DataRow("invalid algorithm (expected: v1 or v2)", "--algo=")]
    [DataRow("invalid algorithm (expected: v1 or v2)", "--algo", "-f", "main")]
    [DataRow("algorithm required (v1|v2)", "--algo")]
    [DataRow("bind action not specified: bad", "-f", "main", "--bind=bad")]
    [DataRow("bind expression required", "--bind")]
    [DataRow("not a valid integer: abc", "-f", "main", "--height=abc")]
    [DataRow("not a valid integer: ", "--height=")]
    [DataRow("height (without %) must be a non-negative integer", "--height=5.5")]
    [DataRow("height required: [~][-]HEIGHT[%]", "--height")]
    [DataRow("unexpected value for --tac: 1", "--tac=1")]
    [DataRow("unexpected value for --tac: ", "--tac=")]
    [DataRow("not a valid integer: =3", "-m=3")]
    [DataRow("not a valid integer: x", "-mx")]
    [DataRow("not a valid integer: x", "--multi=x")]
    [DataRow("number of items to keep required", "--tail=abc")]
    [DataRow("number of items to keep must be a positive integer", "--tail=0")]
    [DataRow("header lines must be a non-negative integer", "--header-lines", "-1")]
    [DataRow("number of header lines required", "--header-lines=")]
    [DataRow("template should include at least 1 placeholder: zz", "--with-nth=zz")]
    [DataRow("template should include at least 1 placeholder: {x}", "--accept-nth={x}")]
    [DataRow("template should include at least 1 placeholder: x{", "--accept-nth=x{")]
    [DataRow("key names required", "--expect=")]
    [DataRow("minimum height must be a non-negative integer", "--min-height=zz")]
    [DataRow("minimum height must be a non-negative integer", "--min-height=-1")]
    [DataRow("invalid layout (expected: default / reverse / reverse-list)", "--layout=REVERSE")]
    [DataRow("invalid wrap mode: xx (expected: char or word)", "--wrap", "xx")]
    [DataRow("not a valid integer: zz", "--border-label-pos=3:zz")]
    [DataRow("input label position required (positive or negative integer or 'center')", "--input-label-pos")]
    [DataRow("number of fields to freeze must be a non-negative integer", "--freeze-left=-1")]
    [DataRow("number of fields required", "--freeze-right=zz")]
    [DataRow("tab stop must be a positive integer", "--tabstop=0")]
    [DataRow("history max must be a positive integer", "--history-size=0")]
    [DataRow("hscroll offset required", "--hscroll-off")]
    [DataRow("invalid format: zz", "--id-nth=zz")]
    [DataRow("no directory specified", "--walker-root", "-f", "a")]
    [DataRow("preview label required", "--preview-label")]
    public void Parse_InvalidArguments_GivesFzfMessage(string message, params string[] arguments)
    {
        FzfOptionsParseResult result = Parse(arguments);

        Assert.IsNull(result.Options);
        Assert.AreEqual(message, result.ErrorMessage);
    }

    [TestMethod]
    public void Parse_SearchOptions_LandInTypedFields()
    {
        FzfOptions options = ParseOptions("-e", "+x", "-i", "--scheme=PATH", "-n1..2,-1", "--with-nth", "2..", "--accept-nth={1}x", "-d/", "+s", "--tiebreak=Begin,index", "--literal", "--tail", "3", "--phony");

        Assert.IsTrue(options.Exact);
        Assert.IsFalse(options.Extended);
        Assert.AreEqual(FzfCaseMode.Ignore, options.CaseMode);
        Assert.AreEqual(FzfScheme.Path, options.Scheme);
        CollectionAssert.AreEqual(new[] { new FzfFieldRange(1, 2), new FzfFieldRange(-1, -1) }, options.Nth.ToArray());
        CollectionAssert.AreEqual(new[] { new FzfFieldRange(2, null) }, options.WithNth!.Ranges!.ToArray());
        Assert.AreEqual("{1}x", options.AcceptNth!.Expression);
        Assert.IsNull(options.AcceptNth.Ranges);
        Assert.AreEqual("/", options.Delimiter);
        Assert.IsFalse(options.Sort);
        CollectionAssert.AreEqual(new[] { FzfTiebreak.Begin, FzfTiebreak.Index }, options.Tiebreak.ToArray());
        Assert.IsTrue(options.Literal);
        Assert.AreEqual(3, options.Tail);
        Assert.IsTrue(options.Disabled);
    }

    [TestMethod]
    public void Parse_ScriptingAndOutputOptions_LandInTypedFields()
    {
        FzfOptions options = ParseOptions("-q", "-x", "-fmain", "--read0", "--print0", "--ansi", "--sync", "--print-query", "-1", "-0", "--expect=ctrl-a,alt-b", "--tac", "-m5", "--header-lines", "2");

        Assert.AreEqual("-x", options.Query);
        Assert.AreEqual("main", options.Filter);
        Assert.IsTrue(options.Read0 && options.Print0 && options.Ansi && options.Sync && options.PrintQuery);
        Assert.IsTrue(options.Select1 && options.Exit0 && options.Tac);
        CollectionAssert.AreEqual(new[] { "ctrl-a", "alt-b" }, options.Expect.ToArray());
        Assert.AreEqual(5, options.Multi);
        Assert.AreEqual(2, options.HeaderLines);
    }

    [TestMethod]
    public void Parse_NegatingForms_UndoTheirOptions()
    {
        FzfOptions options = ParseOptions("-e", "+e", "-i", "+i", "-m", "+m", "-1", "+1", "-0", "+0", "--tail=2", "--no-tail", "--expect=a", "--no-expect", "--header-lines=1", "--no-header-lines", "--literal", "--no-literal", "--disabled", "--enabled", "+s", "--sort");

        Assert.IsFalse(options.Exact);
        Assert.AreEqual(FzfCaseMode.Respect, options.CaseMode);
        Assert.IsNull(options.Multi);
        Assert.IsFalse(options.Select1 || options.Exit0 || options.Literal || options.Disabled);
        Assert.IsNull(options.Tail);
        Assert.IsEmpty(options.Expect);
        Assert.AreEqual(0, options.HeaderLines);
        Assert.IsTrue(options.Sort);
    }

    [TestMethod]
    public void Parse_OptionalValues_TakeTheNextArgumentOnlyWhenItFits()
    {
        FzfOptions options = ParseOptions("--multi", "3", "--gap", "2", "--border", "rounded", "--wrap", "-f", "a", "--sort", "4", "--color", "+x");

        Assert.AreEqual(3, options.Multi);
        Assert.AreEqual("2", options.InteractiveSettings["gap"]);
        Assert.AreEqual("rounded", options.InteractiveSettings["border"]);
        Assert.IsNull(options.InteractiveSettings["wrap"]);
        Assert.IsNull(options.InteractiveSettings["color"]);
        Assert.IsFalse(options.Extended);
        Assert.AreEqual("a", options.Filter);
    }

    [TestMethod]
    public void Parse_MultiWithoutValue_HasNoLimit()
    {
        FzfOptions options = ParseOptions("-m", "+x", "--", "--gap=-1");

        Assert.AreEqual(int.MaxValue, options.Multi);
        Assert.AreEqual("-1", options.InteractiveSettings["gap"]);
    }

    [TestMethod]
    public void Parse_InteractiveOptions_AreKeptAsGiven()
    {
        FzfOptions options = ParseOptions("--height=~-5%", "--min-height=3+", "--layout", "reverse", "--bind", "ctrl-a:accept", "--border-label-pos=center:bottom", "--wrap=word", "+2", "+c", "--no-mouse", "--prompt=> ", "--tabstop=4", "--walker-root", "a", "b");

        Assert.AreEqual("~-5%", options.InteractiveSettings["height"]);
        Assert.AreEqual("3+", options.InteractiveSettings["min-height"]);
        Assert.AreEqual("reverse", options.InteractiveSettings["layout"]);
        Assert.AreEqual("ctrl-a:accept", options.InteractiveSettings["bind"]);
        Assert.AreEqual("center:bottom", options.InteractiveSettings["border-label-pos"]);
        Assert.AreEqual("a\nb", options.InteractiveSettings["walker-root"]);
        Assert.AreEqual("word", options.InteractiveSettings["wrap"]);
        Assert.IsTrue(options.InteractiveSettings.ContainsKey("+2"));
        Assert.IsTrue(options.InteractiveSettings.ContainsKey("no-color"));
        Assert.IsTrue(options.InteractiveSettings.ContainsKey("no-mouse"));
        Assert.AreEqual("> ", options.InteractiveSettings["prompt"]);
        Assert.AreEqual("4", options.InteractiveSettings["tabstop"]);
    }

    /// <remarks>Measured on the pinned fzf 0.76.0 with <c>--filter a</c>: each form exits 0, and with <c>=1</c> fails with this message, exit 2.</remarks>
    [TestMethod]
    [DataRow("bold")]
    [DataRow("no-bold")]
    [DataRow("black")]
    [DataRow("no-black")]
    public void Parse_BoldAndBlackForms_AreFlags(string name)
    {
        Assert.IsTrue(ParseOptions($"--{name}", "--filter", "a").InteractiveSettings.ContainsKey(name));
        Assert.AreEqual($"unexpected value for --{name}: 1", Parse($"--{name}=1", "--filter", "a").ErrorMessage);
    }

    [TestMethod]
    public void Parse_BoldAndBlackForms_AreOrderedAmongTheOtherInteractiveOptions()
    {
        FzfOptions options = ParseOptions("--no-bold", "--black", "--color=bw", "--bold", "--no-black", "--bold");

        CollectionAssert.AreEqual(
            new[] { "no-bold", "black", "color", "bold", "no-black", "bold" },
            options.InteractiveOrder.Select(option => option.Key).ToArray());
    }

    [TestMethod]
    [DataRow(new string[0], FzfAlgorithm.V2)]
    [DataRow(new[] { "--algo=v1" }, FzfAlgorithm.V1)]
    [DataRow(new[] { "--algo", "v2" }, FzfAlgorithm.V2)]
    [DataRow(new[] { "--algo=v2", "--algo", "v1" }, FzfAlgorithm.V1)]
    [DataRow(new[] { "--algo=v1", "--algo=v2" }, FzfAlgorithm.V2)]
    public void Parse_Algo_SetsTheFuzzyAlgorithmAndTheLastWins(string[] arguments, FzfAlgorithm expected) =>
        Assert.AreEqual(expected, ParseOptions(arguments).Algorithm);

    [TestMethod]
    [DataRow("--scheme=path", new[] { FzfTiebreak.Pathname, FzfTiebreak.Length })]
    [DataRow("--scheme=history", new[] { FzfTiebreak.Index })]
    [DataRow("--scheme=default", new[] { FzfTiebreak.Length })]
    public void Parse_Scheme_ResetsAnEarlierTiebreak(string scheme, FzfTiebreak[] expected)
    {
        FzfOptions options = ParseOptions("--tiebreak=begin", scheme);

        CollectionAssert.AreEqual(expected, options.Tiebreak.ToArray());
    }

    [TestMethod]
    public void Parse_TiebreakAfterScheme_Wins()
    {
        FzfOptions options = ParseOptions("--scheme=history", "--tiebreak=length");

        CollectionAssert.AreEqual(new[] { FzfTiebreak.Length }, options.Tiebreak.ToArray());
    }

    [TestMethod]
    public void Parse_ShowRequests_TheLastWins()
    {
        FzfOptions[] parsed = [ParseOptions("--version", "--help"), ParseOptions("--help", "--version"), ParseOptions("--bash", "--man"), ParseOptions("--man", "--zsh")];

        Assert.IsTrue(parsed[0] is { ShowHelp: true, ShowVersion: false });
        Assert.IsTrue(parsed[1] is { ShowVersion: true, ShowHelp: false });
        Assert.IsTrue(parsed[2] is { ShowManual: true, ShellIntegration: FzfShellIntegration.None });
        Assert.IsTrue(parsed[3] is { ShowManual: false, ShellIntegration: FzfShellIntegration.Zsh });
    }

    [TestMethod]
    [DataRow("--version")]
    [DataRow("-h")]
    [DataRow("--help")]
    [DataRow("--man")]
    public void Parse_HelpAndVersion_AreFlagged(string argument)
    {
        FzfOptions options = ParseOptions(argument);

        Assert.IsTrue(options.ShowVersion || options.ShowHelp || options.ShowManual);
    }

    [TestMethod]
    [DataRow("--bash", FzfShellIntegration.Bash)]
    [DataRow("--zsh", FzfShellIntegration.Zsh)]
    [DataRow("--fish", FzfShellIntegration.Fish)]
    [DataRow("--nushell", FzfShellIntegration.Nushell)]
    public void Parse_ShellIntegration_NamesTheShell(string argument, FzfShellIntegration shell) =>
        Assert.AreEqual(shell, ParseOptions(argument).ShellIntegration);

    [TestMethod]
    public void Parse_EveryLongOption_IsRecognisedWithAValidValue()
    {
        Dictionary<string, string> samples = new() { ["scheme"] = "path", ["algo"] = "v1", ["tiebreak"] = "begin", ["layout"] = "reverse", ["bind"] = "a:accept", ["wrap"] = "char", ["color"] = "fg:1", ["style"] = "full", ["info"] = "default", ["walker"] = "file", ["marker-multi-line"] = "abc", ["bench"] = "1s" };
        foreach (string border in new[] { "border", "list-border", "input-border", "preview-border", "header-border", "header-lines-border", "footer-border" })
        {
            samples[border] = "rounded";
        }

        foreach (KeyValuePair<string, FzfOptionSpec> option in FzfOptionTable.Long)
        {
            string argument = option.Value.Kind == FzfValueKind.Flag ? $"--{option.Key}" : $"--{option.Key}={samples.GetValueOrDefault(option.Key, "1")}";

            FzfOptionsParseResult result = Parse(argument);

            Assert.IsNull(result.ErrorMessage, argument);
        }
    }

    [TestMethod]
    public void Parse_EveryHelpOption_IsInTheTable()
    {
        string[] help =
        [
            "exact", "no-extended", "ignore-case", "no-ignore-case", "smart-case", "scheme", "nth", "with-nth", "accept-nth", "delimiter", "no-sort", "literal", "tail", "disabled", "tiebreak",
            "read0", "print0", "ansi", "sync", "style", "color", "no-color", "no-bold", "height", "min-height", "popup", "tmux", "layout", "margin", "padding", "border", "border-label", "border-label-pos",
            "multi", "highlight-line", "cycle", "wrap", "wrap-sign", "no-multi-line", "raw", "track", "id-nth", "tac", "gap", "gap-line", "freeze-left", "freeze-right", "keep-right", "scroll-off",
            "no-hscroll", "hscroll-off", "jump-labels", "gutter", "gutter-raw", "pointer", "marker", "marker-multi-line", "ellipsis", "tabstop", "scrollbar", "no-scrollbar", "list-border", "list-label",
            "list-label-pos", "no-input", "prompt", "info", "info-command", "spinner", "no-spinner", "separator", "no-separator", "ghost", "filepath-word", "input-border", "input-label", "input-label-pos",
            "preview", "preview-window", "preview-border", "preview-label", "preview-label-pos", "preview-wrap-sign", "header", "header-lines", "header-first", "header-border", "header-lines-border",
            "header-label", "header-label-pos", "footer", "footer-border", "footer-label", "footer-label-pos", "query", "select-1", "exit-0", "filter", "print-query", "expect", "bind", "with-shell",
            "listen", "listen-unsafe", "walker", "walker-root", "walker-skip", "history", "history-size", "bash", "zsh", "fish", "nushell", "version", "help", "man",
        ];

        foreach (string name in help)
        {
            Assert.IsTrue(FzfOptionTable.Long.ContainsKey(name), name);
        }
    }

    [TestMethod]
    public void Parse_DefaultOptionsVariable_IsReadBeforeTheCommandLine()
    {
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsVariable] = "--tac -q 'a b' -d \"x\\\"y\"" };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, [], "--no-tac");

        Assert.IsFalse(result.Options!.Tac);
        Assert.AreEqual("a b", result.Options.Query);
        Assert.AreEqual("x\"y", result.Options.Delimiter);
    }

    [TestMethod]
    [DataRow("--nope", "$FZF_DEFAULT_OPTS: unknown option: --nope")]
    [DataRow("--tiebreak=bad", "$FZF_DEFAULT_OPTS: invalid sort criterion: bad")]
    [DataRow("-f", "$FZF_DEFAULT_OPTS: query string required")]
    [DataRow("-f \"unterminated", "$FZF_DEFAULT_OPTS: invalid command line string")]
    public void Parse_ErrorInDefaultOptionsVariable_GetsItsPrefix(string value, string message)
    {
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsVariable] = value };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, [], "-f", "a");

        Assert.AreEqual(message, result.ErrorMessage);
    }

    [TestMethod]
    public void Parse_DefaultOptionsFile_IsReadFirstAndSkipsCommentLines()
    {
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsFileVariable] = "o.txt", [FzfOptionsParser.DefaultOptionsVariable] = "--no-tac" };
        Dictionary<string, FzfDefaultOptionsFile> files = new() { ["o.txt"] = new FzfDefaultOptionsFile("--tac --ansi\n  # c --nope\n--sync", null) };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, files);

        Assert.IsFalse(result.Options!.Tac);
        Assert.IsTrue(result.Options.Ansi && result.Options.Sync);
    }

    [TestMethod]
    public void Parse_DefaultOptionsFile_SkipsTrailingCommentsButKeepsAQuotedHash()
    {
        // Measured with fzf 0.76.0 on Windows and Linux: this file makes fzf print the query "a\n#b".
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsFileVariable] = "o.txt" };
        Dictionary<string, FzfDefaultOptionsFile> files = new() { ["o.txt"] = new FzfDefaultOptionsFile("# --nope\n--print-query  # c (\n-f \"a\n#b\"\n", null) };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, files);

        Assert.IsNull(result.ErrorMessage);
        Assert.IsTrue(result.Options!.PrintQuery);
        Assert.AreEqual("a\n#b", result.Options.Filter);
    }

    [TestMethod]
    public void Parse_ErrorInDefaultOptionsFile_IsPrefixedWithItsPath()
    {
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsFileVariable] = "o.txt", [FzfOptionsParser.DefaultOptionsVariable] = "--nope3" };
        Dictionary<string, FzfDefaultOptionsFile> files = new() { ["o.txt"] = new FzfDefaultOptionsFile("--tac\n--nope", null) };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, files);

        Assert.AreEqual("o.txt: unknown option: --nope", result.ErrorMessage);
    }

    [TestMethod]
    public void Parse_UnreadableDefaultOptionsFile_ReportsTheOpenError()
    {
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsFileVariable] = "missing.txt" };
        Dictionary<string, FzfDefaultOptionsFile> files = new() { ["missing.txt"] = new FzfDefaultOptionsFile(null, "no such file") };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, files);

        Assert.AreEqual("$FZF_DEFAULT_OPTS_FILE: open missing.txt: no such file", result.ErrorMessage);
    }

    [TestMethod]
    public void Parse_EmptyDefaultOptionsFileVariable_IsIgnored()
    {
        Dictionary<string, string> environment = new() { [FzfOptionsParser.DefaultOptionsFileVariable] = string.Empty };

        FzfOptionsParseResult result = ParseWithEnvironment(environment, [], "--tac");

        Assert.IsTrue(result.Options!.Tac);
    }

    [TestMethod]
    public void Parse_NullArguments_Throws()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfOptionsParser.Parse(null!, _ => null, _ => new FzfDefaultOptionsFile(null, null)));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfOptionsParser.Parse([], null!, _ => new FzfDefaultOptionsFile(null, null)));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfOptionsParser.Parse([], _ => null, null!));
        Assert.ThrowsExactly<ArgumentNullException>(() => FzfOptionsParser.Parse([], _ => null, _ => new FzfDefaultOptionsFile(null, null), null!));
    }
}
