namespace Snip.Miller.Options;

[TestClass]
public sealed class MillerFlagTableTests
{
    private static MillerOptions Parse(params string[] arguments)
    {
        MillerOptions options = new();
        int index = 0;
        while (index < arguments.Length)
        {
            MillerFlagResult result = MillerFlagTable.TryParse(new MillerFlagInput(arguments, index, options, new FakeMillerSeams().ReadFile))!;
            Assert.IsNull(result.ErrorMessage, result.ErrorMessage);
            index = result.NextIndex;
        }

        return options;
    }

    private static string? ErrorOf(params string[] arguments)
        => MillerFlagTable.TryParse(new MillerFlagInput(arguments, 0, new MillerOptions(), new FakeMillerSeams().ReadFile))!.ErrorMessage;

    [TestMethod]
    public void TryParse_EveryFlagAndAlias_IsRecognised()
    {
        string[] values = ["1", "--"];
        foreach (MillerFlag flag in MillerFlagTable.Flags)
        {
            foreach (string name in flag.AltNames.Prepend(flag.Name))
            {
                MillerFlagResult? result = MillerFlagTable.TryParse(new MillerFlagInput([name, .. values], 0, new MillerOptions(), new FakeMillerSeams().ReadFile));

                Assert.IsNotNull(result, name);
            }
        }
    }

    [TestMethod]
    [DataRow("(", "mlr: error parsing regexp: missing closing ): `(`")]
    [DataRow("a**", "mlr: error parsing regexp: invalid nested repetition operator: `**`")]
    public void TryParse_SeparatorRegexGoRefuses_GivesMillersMessage(string pattern, string message)
    {
        Assert.AreEqual(message, ErrorOf("--ifs-regex", pattern));
        Assert.AreEqual(message, ErrorOf("--ips-regex", pattern));
    }

    [TestMethod]
    public void TryParse_SeparatorRegexGoAcceptsAndDotNetRefuses_IsTaken()
    {
        MillerOptions options = Parse("--ifs-regex", @"\p{Greek}", "--ips-regex", @"\p{Greek}");

        Assert.AreEqual(@"\p{Greek}", options.Reader.IfsRegex);
        Assert.AreEqual(@"\p{Greek}", options.Reader.IpsRegex);
    }

    [TestMethod]
    public void TryParse_UnknownFlag_GivesNull()
    {
        MillerFlagResult? result = MillerFlagTable.TryParse(new MillerFlagInput(["--nosuchflag"], 0, new MillerOptions(), new FakeMillerSeams().ReadFile));

        Assert.IsNull(result);
    }

    [TestMethod]
    public void TryParse_ValuedFlagLast_GivesMissingArgument()
    {
        Assert.AreEqual("mlr: option \"--ifs\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", ErrorOf("--ifs"));
        Assert.AreEqual("mlr: option \"--mfrom\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", ErrorOf("--mfrom"));
        Assert.AreEqual("mlr: option \"--files\" missing argument(s).\nPlease run \"mlr --help\" for detailed usage information.", ErrorOf("--files"));
    }

    [TestMethod]
    public void TryParse_SeparatorFlags_SetSeparatorsAndNames()
    {
        MillerOptions options = Parse("--ifs", "semicolon", "--ips", ":", "--irs", "crlf", "--ofs", "tab", "--ops", "pipe", "--ors", "lf", "--repifs");
        MillerOptions both = Parse("--fs", "comma", "--ps", "equals", "--rs", "cr", "--ifs-regex", "spaces", "--ips-regex", "x+");
        MillerOptions auto = Parse("--fs", "auto", "--ifs", "auto", "--irs", "auto", "--ors", "auto", "--rs", "auto", "--ifs-regex", "auto");

        Assert.AreEqual(";", options.Reader.Ifs);
        Assert.AreEqual(":", options.Reader.Ips);
        Assert.AreEqual("\\r\\n", options.Reader.Irs);
        Assert.AreEqual("\\t", options.Writer.Ofs);
        Assert.AreEqual("|", options.Writer.Ops);
        Assert.AreEqual("\\n", options.Writer.Ors);
        Assert.IsTrue(options.Reader.AllowRepeatIfs && options.Reader.AllowRepeatIfsWasSpecified);
        Assert.IsTrue(options.Reader.IfsWasSpecified && options.Reader.IpsWasSpecified && options.Reader.IrsWasSpecified);
        Assert.IsTrue(options.Writer.OfsWasSpecified && options.Writer.OpsWasSpecified && options.Writer.OrsWasSpecified);
        Assert.AreEqual(",", both.Writer.Ofs);
        Assert.AreEqual("=", both.Writer.Ops);
        Assert.AreEqual("\\r", both.Writer.Ors);
        Assert.AreEqual("( )+", both.Reader.IfsRegex);
        Assert.AreEqual("x+", both.Reader.IpsRegex);
        Assert.IsFalse(auto.Reader.IfsWasSpecified || auto.Reader.IrsWasSpecified || auto.Writer.OfsWasSpecified || auto.Writer.OrsWasSpecified);
        Assert.IsNull(auto.Reader.IfsRegex);
    }

    [TestMethod]
    public void TryParse_FileFormatFlags_SetFormats()
    {
        Assert.AreEqual("csv", Parse("--icsv").Reader.InputFileFormat);
        Assert.AreEqual("markdown", Parse("-i", "md").Reader.InputFileFormat);
        Assert.AreEqual("markdown", Parse("-o", "md").Writer.OutputFileFormat);
        Assert.AreEqual("xtab", Parse("-o", "xtab").Writer.OutputFileFormat);
        Assert.AreEqual("json", Parse("--ijsonl").Reader.InputFileFormat);
        Assert.AreEqual("jsonl", Parse("--ojsonl").Writer.OutputFileFormat);
        MillerOptions csv = Parse("-c");
        Assert.AreEqual("csv", csv.Reader.InputFileFormat);
        Assert.AreEqual("csv", csv.Writer.OutputFileFormat);
        MillerOptions tsvlite = Parse("--tsvlite");
        Assert.AreEqual("csvlite", tsvlite.Writer.OutputFileFormat);
        Assert.AreEqual("\t", tsvlite.Reader.Ifs);
        Assert.AreEqual("\t", tsvlite.Writer.Ofs);
        MillerOptions usv = Parse("--usvlite");
        Assert.AreEqual("\\xe2\\x90\\x9f", usv.Writer.Ofs);
        Assert.AreEqual("\\xe2\\x90\\x9e", usv.Reader.Irs);
        MillerOptions pprint = Parse("--p2p");
        Assert.AreEqual(" ", pprint.Reader.Ifs);
        Assert.AreEqual("pprint", pprint.Writer.OutputFileFormat);
        MillerOptions json = Parse("--no-jvstack", "--ojson");
        Assert.IsTrue(json.Writer.JsonOutputMultiline);
        MillerOptions io = Parse("--io", "tsv");
        Assert.AreEqual("tsv", io.Reader.InputFileFormat);
        Assert.AreEqual("tsv", io.Writer.OutputFileFormat);
        Assert.AreEqual("mlr: unrecognized I/O format \"nosuch\".", ErrorOf("--io", "nosuch"));
    }

    [TestMethod]
    public void TryParse_GeneratorFlags_SetGenInput()
    {
        MillerOptions options = Parse("--gen-field-name", "k", "--gen-start", "2", "--gen-step", "3", "--gen-stop", "9");

        Assert.AreEqual("gen", options.Reader.InputFileFormat);
        Assert.AreEqual("k|2|3|9", string.Join('|', options.Reader.GeneratorFieldName, options.Reader.GeneratorStart, options.Reader.GeneratorStep, options.Reader.GeneratorStop));
    }

    [TestMethod]
    [DataRow("--c2j", "csv", "json", true)]
    [DataRow("--c2l", "csv", "json", false)]
    [DataRow("--y2l", "yaml", "jsonl", true)]
    [DataRow("--l2j", "json", "json", true)]
    [DataRow("--u2m", "box", "markdown", true)]
    [DataRow("--m2p", "markdown", "pprint", true)]
    public void TryParse_KeystrokeSaver_SetsBothFormats(string flag, string input, string output, bool wrap)
    {
        MillerOptions options = Parse(flag);

        Assert.AreEqual(input, options.Reader.InputFileFormat);
        Assert.AreEqual(output, options.Writer.OutputFileFormat);
        Assert.AreEqual(wrap, options.Writer.WrapJsonOutputInOuterList);
    }

    [TestMethod]
    public void TryParse_KeystrokeSaverSpecialCases_FollowUpstream()
    {
        MillerOptions t2n = Parse("--t2n");
        MillerOptions d2t = Parse("--d2t");
        MillerOptions c2b = Parse("--c2b");
        MillerOptions p2c = Parse("--p2c");
        MillerOptions x2y = Parse("--no-yarray", "--x2y");
        MillerOptions dashP = Parse("-p");
        MillerOptions dashT = Parse("-T");

        Assert.AreEqual(" ", t2n.Writer.Ofs);
        Assert.IsTrue(t2n.Reader.CsvLazyQuotes);
        Assert.AreEqual("\t", d2t.Writer.Ofs);
        Assert.IsTrue(c2b.Writer.BarredPprintOutput);
        Assert.AreEqual(" ", p2c.Reader.Ifs);
        Assert.IsTrue(x2y.Writer.WrapYamlOutputInOuterList);
        Assert.AreEqual("nidx", dashP.Reader.InputFileFormat);
        Assert.IsTrue(dashP.Reader.AllowRepeatIfs);
        Assert.AreEqual("\t", dashT.Writer.Ofs);
        Assert.IsFalse(dashT.Reader.AllowRepeatIfs);
    }

    [TestMethod]
    public void TryParse_FormatOnlyFlags_SetSwitches()
    {
        MillerOptions options = Parse("--ragged", "--hi", "--ho", "--lazy-quotes", "--csv-trim-leading-space", "--quote-all", "--no-auto-unsparsify",
            "--jvquoteall", "--no-jlistwrap", "--ya", "--right", "--right-align-numeric", "--barred-unicode", "--barred-input", "--fixed", "3,4");

        Assert.IsTrue(options.Reader.AllowRaggedCsvInput && options.Reader.UseImplicitHeader && options.Writer.HeaderlessOutput);
        Assert.IsTrue(options.Reader.CsvLazyQuotes && options.Reader.CsvTrimLeadingSpace && options.Writer.CsvQuoteAll && options.Writer.NoAutoUnsparsify);
        Assert.IsTrue(options.Writer.JvQuoteAll && options.Writer.WrapYamlOutputInOuterList);
        Assert.IsFalse(options.Writer.WrapJsonOutputInOuterList);
        Assert.IsTrue(options.Writer.RightAlignedPprintOutput && options.Writer.RightAlignNumericOutput && options.Writer.BarredUseUnicode);
        Assert.IsTrue(options.Reader.BarredPprintInput);
        Assert.AreEqual("|", options.Reader.Ifs);
        Assert.AreEqual("3,4", options.Reader.FixedWidthSpec);
        Assert.IsFalse(Parse("-N", "--no-implicit-tsv-header").Reader.UseImplicitHeader);
        Assert.AreEqual("left-align-multi-word", Parse("--fw").Reader.FixedWidthSpec);
        Assert.IsTrue(Parse("--incr-key").Writer.BarredPprintOutput);
    }

    [TestMethod]
    public void TryParse_MarkdownAligned_SetsMarkdownBothWays()
    {
        MillerOptions options = Parse("--omd", "--md-aligned");
        MillerOptions outputOnly = Parse("--icsv", "--omarkdown-aligned");

        Assert.AreEqual("markdown", options.Reader.InputFileFormat);
        Assert.IsTrue(options.Writer.MarkdownAlignedOutput);
        Assert.AreEqual("csv", outputOnly.Reader.InputFileFormat);
        Assert.AreEqual("markdown", outputOnly.Writer.OutputFileFormat);
    }

    [TestMethod]
    public void TryParse_MarkdownAlignedAfterOtherFormat_GivesUpstreamError()
    {
        MillerOptions options = new();
        MillerFlagTable.TryParse(new MillerFlagInput(["--icsv"], 0, options, new FakeMillerSeams().ReadFile));
        MillerFlagResult input = MillerFlagTable.TryParse(new MillerFlagInput(["--md-aligned"], 0, options, new FakeMillerSeams().ReadFile))!;
        MillerOptions output = new();
        MillerFlagTable.TryParse(new MillerFlagInput(["--ojson"], 0, output, new FakeMillerSeams().ReadFile));
        MillerFlagResult outputResult = MillerFlagTable.TryParse(new MillerFlagInput(["--markdown-aligned"], 0, output, new FakeMillerSeams().ReadFile))!;

        Assert.AreEqual("mlr: --md-aligned would override the input format already set by --icsv (\"csv\"); use --omd-aligned for aligned markdown output only, or drop one of these flags", input.ErrorMessage);
        Assert.AreEqual("mlr: --md-aligned would override the output format already set by --ojson (\"json\"); use --imd for markdown input only, or drop one of these flags", outputResult.ErrorMessage);
    }

    [TestMethod]
    public void TryParse_InputHandlingFlags_SetPrepipeEncodingAndComments()
    {
        MillerOptions raw = Parse("--prepipex", "xz -cd", "--zstdin", "--pass-comments-with", "%");
        MillerOptions named = Parse("--prepipe-bz2", "--gzin", "--skip-comments");

        Assert.AreEqual("xz -cd", raw.Reader.Prepipe);
        Assert.IsTrue(raw.Reader.PrepipeIsRaw);
        Assert.AreEqual(MillerFileInputEncoding.Zstd, raw.Reader.FileInputEncoding);
        Assert.AreEqual(MillerCommentHandling.PassComments, raw.Reader.CommentHandling);
        Assert.AreEqual("%", raw.Reader.CommentString);
        Assert.AreEqual("bz2", named.Reader.Prepipe);
        Assert.IsFalse(named.Reader.PrepipeIsRaw);
        Assert.AreEqual(MillerFileInputEncoding.Gzip, named.Reader.FileInputEncoding);
        Assert.AreEqual(MillerCommentHandling.SkipComments, named.Reader.CommentHandling);
        Assert.AreEqual("#", named.Reader.CommentString);
    }

    [TestMethod]
    public void TryParse_ColorFlags_SetColoursAndRejectUnknownNames()
    {
        MillerOptions options = Parse("-C", "--key-color", "red-bold", "--value-color", "170", "--pass-color", "plain", "--fail-color", "+5", "--help-color", "bold-170", "--pass-terminal-escapes");
        MillerFlagResult list = MillerFlagTable.TryParse(new MillerFlagInput(["--list-color-names"], 0, new MillerOptions(), new FakeMillerSeams().ReadFile))!;

        Assert.AreEqual(MillerColorization.Always, options.Colorization);
        Assert.AreEqual("red-bold|170|plain|+5|bold-170", string.Join('|', options.KeyColor, options.ValueColor, options.PassColor, options.FailColor, options.HelpColor));
        Assert.IsTrue(options.PassTerminalEscapes);
        Assert.AreEqual(MillerColorization.Never, Parse("-M").Colorization);
        Assert.AreEqual("mlr: --key-color argument unrecognized; got \"nosuch\".", ErrorOf("--key-color", "nosuch"));
        Assert.AreEqual("--list-color-names", list.InformationRequest);
    }

    [TestMethod]
    public void TryParse_MiscFlags_SetOptions()
    {
        MillerOptions options = Parse("--jflatsep", "colon", "--no-auto-flatten", "--no-auto-unflatten", "--time", "--errors-json", "--no-shell", "-x",
            "--ofmte", "3", "--tz", "Asia/Tokyo", "--nr-progress-mod", "0x10", "--seed", "-5", "--records-per-batch", "7", "--no-dedupe-field-names",
            "--no-hash-records", "-S", "--no-fflush", "--load", "a.mlr", "--mload", "b.mlr", "c.mlr", "--", "-I", "-n");

        Assert.AreEqual(":", options.Writer.FlattenSeparator);
        Assert.IsFalse(options.Writer.AutoFlatten || options.Writer.AutoUnflatten || options.Reader.DedupeFieldNames || options.Writer.FlushOnEveryRecord);
        Assert.IsTrue(options.PrintElapsedTime && options.ErrorsJson && options.NoShell && options.Writer.FailOnDataError && options.Writer.FlushOnEveryRecordWasSpecified);
        Assert.AreEqual("%.3e", options.Writer.FloatOutputFormat);
        Assert.AreEqual("Asia/Tokyo", options.TimeZone);
        Assert.AreEqual(16, options.NrProgressMod);
        Assert.AreEqual(-5, options.RandomSeed);
        Assert.AreEqual(7, options.Reader.RecordsPerBatch);
        Assert.IsFalse(options.HashRecords);
        Assert.AreEqual(MillerTypeInference.StringOnly, options.TypeInference);
        CollectionAssert.AreEqual(new[] { "a.mlr", "b.mlr", "c.mlr" }, options.DslPreloadFileNames);
        Assert.IsTrue(options.DoInPlace && options.NoInput);
        Assert.AreEqual("%.2f", Parse("--ofmtf", "2").Writer.FloatOutputFormat);
        Assert.AreEqual("%.4g", Parse("--ofmtg", "4").Writer.FloatOutputFormat);
        Assert.AreEqual("%.5lf", Parse("--ofmt", "%.5lf").Writer.FloatOutputFormat);
        Assert.AreEqual(MillerTypeInference.IntAsFloat, Parse("-A").TypeInference);
        Assert.AreEqual(MillerTypeInference.OctalAsInt, Parse("-O").TypeInference);
        Assert.IsTrue(Parse("--hash-records").HashRecords);
        Assert.IsTrue(Parse("--fflush").Writer.FlushOnEveryRecord);
    }

    [TestMethod]
    public void TryParse_BadIntegerValues_GiveUpstreamMessages()
    {
        Assert.AreEqual("mlr: --nr-progress-mod argument must be a positive integer; got \"x\".", ErrorOf("--nr-progress-mod", "x"));
        Assert.AreEqual("mlr: --records-per-batch argument must be a positive integer; got \"0\".", ErrorOf("--records-per-batch", "0"));
        Assert.AreEqual("mlr: --seed argument must be a decimal or hexadecimal integer; got \"x\".\nPlease run \"mlr --help\" for detailed usage information.", ErrorOf("--seed", "x"));
    }

    [TestMethod]
    public void TryParse_MfromWithoutDoubleDash_GivesUpstreamError()
    {
        Assert.AreEqual("mlr: \"--mfrom\" must be terminated by \"--\".", ErrorOf("--mfrom", "a", "b"));
    }

    [TestMethod]
    public void TryParse_SkippingFlags_AdvancePastTheirArguments()
    {
        MillerOptions options = new();

        MillerFlagResult cpuProfile = MillerFlagTable.TryParse(new MillerFlagInput(["--cpuprofile"], 0, options, new FakeMillerSeams().ReadFile))!;
        MillerFlagResult legacy = MillerFlagTable.TryParse(new MillerFlagInput(["--quote-original"], 0, options, new FakeMillerSeams().ReadFile))!;

        Assert.AreEqual(2, cpuProfile.NextIndex);
        Assert.AreEqual(1, legacy.NextIndex);
    }

    [TestMethod]
    public void TryParse_Files_AddsCompleteLinesAndReportsUnreadableFile()
    {
        FakeMillerSeams seams = new();
        seams.Files["list"] = "a.csv\nb.csv\r\nc.csv";
        MillerOptions options = new();

        MillerFlagResult read = MillerFlagTable.TryParse(new MillerFlagInput(["--files", "list"], 0, options, seams.ReadFile))!;
        MillerFlagResult missing = MillerFlagTable.TryParse(new MillerFlagInput(["--files", "nosuch"], 0, options, seams.ReadFile))!;

        Assert.AreEqual(2, read.NextIndex);
        CollectionAssert.AreEqual(new[] { "a.csv", "b.csv\r" }, options.FileNames);
        Assert.AreEqual("mlr: open nosuch: no such file or directory", missing.ErrorMessage);
    }

    // Each section of `mlr help flags` (mlr 6.24.0) as measured: a group is a flag and its aliases, joined by '|'.
    private static readonly string[][] MeasuredSections =
    [
        ["COMMENTS-IN-DATA FLAGS", "--pass-comments --pass-comments-with --skip-comments --skip-comments-with"],
        ["COMPRESSED-DATA FLAGS", "--bz2in --gzin --prepipe --prepipe-bz2 --prepipe-gunzip --prepipe-zcat --prepipe-zstdcat --prepipex --zin --zstdin"],
        ["CSV/TSV-ONLY FLAGS", "--allow-ragged-csv-input|--ragged|--allow-ragged-tsv-input --csv-trim-leading-space --headerless-csv-output|--ho|--headerless-tsv-output --implicit-csv-header|--headerless-csv-input|--hi|--implicit-tsv-header --lazy-quotes --no-auto-unsparsify --no-implicit-csv-header|--no-implicit-tsv-header --quote-all -N"],
        ["DKVP-ONLY FLAGS", "--incr-key"],
        ["FILE-FORMAT FLAGS", "--asv|--asvlite --box --csv|-c|--c2c --csvlite --dcf --dkvp|--d2d --dkvpx --gen-field-name --gen-start --gen-step --gen-stop --iasv|--iasvlite --ibox --icsv --icsvlite --idcf --idkvp --igen --ijson --ijsonl --imd|--imarkdown --inidx --io --ipprint --irecutils --itsv --itsvlite --iusv|--iusvlite --ixtab --iyaml --json|-j|--j2j --jsonl|--l2l --md|--markdown --nidx|--n2n --oasv|--oasvlite --obox --ocsv --ocsvlite --odcf --odkvp --ojson --ojsonl --omd|--omarkdown --onidx --opprint --orecutils --otsv --otsvlite --ousv|--ousvlite --oxtab --oyaml --pprint|--p2p --recutils --recutils-arrays --tsv|-t|--t2t --tsvlite --usv|--usvlite --xtab|--x2x --xvright --yaml|--y2y -i -o"],
        ["FLATTEN-UNFLATTEN FLAGS", "--flatsep|--jflatsep --no-auto-flatten --no-auto-unflatten"],
        ["FORMAT-CONVERSION KEYSTROKE-SAVER FLAGS", "-p -T"],
        ["JSON-ONLY FLAGS", "--jlistwrap|--jl --jvquoteall --jvstack --no-jlistwrap --no-jvstack --no-yarray --yarray|--ya"],
        ["LEGACY FLAGS", "--jknquoteint --jquoteall --json-fatal-arrays-on-input --json-map-arrays-on-input --json-skip-arrays-on-input --jsonx --mmap --no-mmap --ojsonx --quote-minimal --quote-none --quote-numeric --quote-original --vflatsep"],
        ["MARKDOWN-ONLY FLAGS", "--md-aligned|--markdown-aligned --omd-aligned|--omarkdown-aligned"],
        ["MISCELLANEOUS FLAGS", "--errors-json --fflush --files --from --hash-records --infer-int-as-float|-A --infer-none|-S --infer-octal|-O --load --mfrom --mload --no-dedupe-field-names --no-fflush --no-hash-records --no-shell --norc --nr-progress-mod --ofmt --ofmte --ofmtf --ofmtg --profile|-P --records-per-batch --s-no-comment-strip --seed --tz -I -n -s -x"],
        ["OUTPUT-COLORIZATION FLAGS", "--always-color|-C --fail-color --help-color --key-color --list-color-codes --list-color-names --no-color|-M --pass-color --pass-terminal-escapes --value-color"],
        ["PPRINT-ONLY FLAGS", "--barred|--barred-output --barred-input --barred-unicode --fixed --fw --right --right-align-numeric"],
        ["PROFILING FLAGS", "--cpuprofile --time --traceprofile"],
        ["SEPARATOR FLAGS", "--fs --ifs --ifs-regex --ips --ips-regex --irs --ofs --ops --ors --ps --repifs --rs"],
    ];

    // The --X2Y savers mlr 6.24.0 accepts besides the --c2c-style aliases above, and those it rejects (measured).
    private const string MeasuredSavers =
        "c2b c2d c2j c2l c2m c2n c2p c2t c2u c2x c2y d2b d2c d2j d2l d2m d2n d2p d2t d2u d2x d2y j2b j2c j2d j2l j2m j2n j2p j2t j2u j2x j2y "
        + "l2b l2c l2d l2j l2m l2n l2p l2t l2u l2x l2y m2c m2d m2j m2l m2n m2p m2t m2u m2x m2y n2b n2c n2d n2j n2l n2m n2p n2t n2u n2x n2y "
        + "p2c p2d p2j p2l p2m p2n p2t p2u p2x p2y t2b t2c t2d t2j t2l t2m t2n t2p t2u t2x t2y u2c u2d u2j u2l u2m u2n u2p u2t u2x u2y "
        + "x2b x2c x2d x2j x2l x2m x2n x2p x2t x2u x2y y2c y2d y2j y2l y2m y2n y2p y2t y2u y2x";

    private const string MeasuredRejectedSavers = "b2b b2c b2d b2j b2l b2m b2n b2p b2t b2u b2x b2y m2b m2m p2b u2b u2u y2b";

    public static IEnumerable<object[]> Sections => MeasuredSections;

    private static IEnumerable<string[]> Groups(string groups) => groups.Split(' ').Select(group => group.Split('|'));

    [TestMethod]
    [DynamicData(nameof(Sections))]
    public void Flags_MlrHelpFlagsSection_HasMeasuredNamesAndAliases(string section, string groups)
    {
        foreach (string[] group in Groups(groups))
        {
            MillerFlag? flag = MillerFlagTable.Flags.SingleOrDefault(f => f.Name == group[0]);

            Assert.IsNotNull(flag, $"{section}: {group[0]}");
            CollectionAssert.AreEquivalent(group[1..], flag.AltNames.ToArray(), $"{section}: {group[0]}");
        }
    }

    [TestMethod]
    public void Flags_EveryName_IsInMlrHelpFlagsOrAMeasuredSaver()
    {
        HashSet<string> measured = [.. MeasuredSections.SelectMany(s => Groups(s[1])).SelectMany(g => g), .. MeasuredSavers.Split(' ').Select(s => "--" + s)];
        string[] names = [.. MillerFlagTable.Flags.SelectMany(f => f.AltNames.Prepend(f.Name))];

        Assert.HasCount(measured.Count, names);
        CollectionAssert.AreEquivalent(measured.ToArray(), names);
    }

    [TestMethod]
    public void TryParse_RejectedSavers_GiveNull()
    {
        foreach (string saver in MeasuredRejectedSavers.Split(' '))
        {
            Assert.IsNull(MillerFlagTable.TryParse(new MillerFlagInput(["--" + saver], 0, new MillerOptions(), new FakeMillerSeams().ReadFile)), saver);
        }
    }

    [TestMethod]
    public void TryParse_EverySaver_SetsMeasuredFormats()
    {
        // Measured: each saver reads its input letter's format and writes its output letter's,
        // b as ASCII-barred PPRINT, u as Unicode box, l as one JSON record per line.
        Dictionary<char, string> formats = new()
        {
            ['c'] = "csv",
            ['t'] = "tsv",
            ['j'] = "json",
            ['l'] = "json",
            ['d'] = "dkvp",
            ['n'] = "nidx",
            ['x'] = "xtab",
            ['p'] = "pprint",
            ['m'] = "markdown",
            ['y'] = "yaml",
            ['u'] = "box",
            ['b'] = "pprint",
        };

        foreach (string saver in MeasuredSavers.Split(' '))
        {
            MillerOptions options = Parse("--" + saver);
            string output = saver == "y2l" ? "jsonl" : formats[saver[2]];

            Assert.AreEqual(formats[saver[0]], options.Reader.InputFileFormat, saver);
            Assert.AreEqual(output, options.Writer.OutputFileFormat, saver);
            Assert.AreEqual(saver[2] == 'b', options.Writer.BarredPprintOutput, saver);
            Assert.AreEqual(saver[2] != 'l' || saver == "y2l", options.Writer.JsonOutputMultiline && options.Writer.WrapJsonOutputInOuterList, saver);
        }
    }

    [TestMethod]
    public void TryParse_LegacyFlags_AreNoOpsTakingNoArgument()
    {
        foreach (string[] group in Groups(MeasuredSections.Single(s => s[0] == "LEGACY FLAGS")[1]))
        {
            MillerOptions options = new();

            MillerFlagResult result = MillerFlagTable.TryParse(new MillerFlagInput([group[0], ":"], 0, options, new FakeMillerSeams().ReadFile))!;

            Assert.AreEqual(1, result.NextIndex, group[0]);
            Assert.AreEqual("dkvp|dkvp|.|True|True", string.Join('|', options.Reader.InputFileFormat, options.Writer.OutputFileFormat,
                options.Writer.FlattenSeparator, options.Writer.WrapJsonOutputInOuterList, options.Writer.JsonOutputMultiline), group[0]);
        }
    }

    [TestMethod]
    public void TryParse_CompressedDataFlags_SetMeasuredDecompression()
    {
        Assert.AreEqual("gunzip", Parse("--prepipe-gunzip").Reader.Prepipe);
        Assert.AreEqual("zcat", Parse("--prepipe-zcat").Reader.Prepipe);
        Assert.AreEqual("zstdcat", Parse("--prepipe-zstdcat").Reader.Prepipe);
        Assert.AreEqual("gunzip -c", Parse("--prepipe", "gunzip -c").Reader.Prepipe);
        Assert.AreEqual(MillerFileInputEncoding.Zlib, Parse("--zin").Reader.FileInputEncoding);
        Assert.AreEqual(MillerFileInputEncoding.Bzip2, Parse("--bz2in").Reader.FileInputEncoding);
        Assert.AreEqual("//", Parse("--skip-comments-with", "//").Reader.CommentString);
        Assert.AreEqual(MillerCommentHandling.PassComments, Parse("--pass-comments").Reader.CommentHandling);
    }

    [TestMethod]
    public void TryParse_JsonOnlyFlags_LastFlagWins()
    {
        MillerOptions restacked = Parse("--ojson", "--no-jvstack", "--jvstack", "--no-jlistwrap", "--jl");
        MillerOptions flat = Parse("--ojson", "--no-jvstack", "--no-jlistwrap");
        MillerOptions yaml = Parse("--oyaml", "--no-yarray");

        Assert.IsTrue(restacked.Writer.JsonOutputMultiline && restacked.Writer.WrapJsonOutputInOuterList);
        Assert.IsFalse(flat.Writer.JsonOutputMultiline || flat.Writer.WrapJsonOutputInOuterList);
        Assert.IsFalse(yaml.Writer.WrapYamlOutputInOuterList);
        Assert.IsTrue(Parse("--yarray").Writer.WrapYamlOutputInOuterList);
    }

    [TestMethod]
    public void TryParse_ProfilingFlags_TakeMeasuredWidths()
    {
        MillerFlagResult time = MillerFlagTable.TryParse(new MillerFlagInput(["--time", "cat"], 0, new MillerOptions(), new FakeMillerSeams().ReadFile))!;
        MillerFlagResult trace = MillerFlagTable.TryParse(new MillerFlagInput(["--traceprofile", "cat"], 0, new MillerOptions(), new FakeMillerSeams().ReadFile))!;
        MillerFlagResult cpu = MillerFlagTable.TryParse(new MillerFlagInput(["--cpuprofile", "out", "cat"], 0, new MillerOptions(), new FakeMillerSeams().ReadFile))!;

        Assert.AreEqual(1, time.NextIndex);
        Assert.AreEqual(1, trace.NextIndex);
        Assert.AreEqual(2, cpu.NextIndex);
    }

    [TestMethod]
    public void TryParse_MarkdownAlignedAfterAlias_NamesTheCanonicalFlag()
    {
        // Measured: `mlr -c --md-aligned` and `mlr --iusvlite --md-aligned` name --csv and --iusv.
        Assert.AreEqual("--csv", MarkdownAlignedErrorFlagAfter("-c"));
        Assert.AreEqual("--iusv", MarkdownAlignedErrorFlagAfter("--iusvlite"));
        Assert.AreEqual("-i", MarkdownAlignedErrorFlagAfter("-i", "csv"));
        Assert.AreEqual("-p", MarkdownAlignedErrorFlagAfter("-p"));
    }

    private static string MarkdownAlignedErrorFlagAfter(params string[] arguments)
    {
        MillerOptions options = Parse(arguments);
        string message = MillerFlagTable.TryParse(new MillerFlagInput(["--md-aligned"], 0, options, new FakeMillerSeams().ReadFile))!.ErrorMessage!;
        string afterBy = message[(message.IndexOf(" by ", StringComparison.Ordinal) + 4)..];
        return afterBy[..afterBy.IndexOf(' ', StringComparison.Ordinal)];
    }
}
