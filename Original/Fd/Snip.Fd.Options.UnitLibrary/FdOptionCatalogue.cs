using Snip.Fd.Filters;

namespace Snip.Fd.Options;

/// <summary>
/// fd 10.5.2's options: the ported slice with what each sets, and every other long and short
/// name fd knows, in the order clap's key map holds them, for its suggestions and for
/// telling an unported option from an unknown one.
/// </summary>
internal static class FdOptionCatalogue
{
    private const string TypeUsage = "--type <filetype>";
    private const string FollowUsage = "--follow";
    private const string NoIgnoreVcsUsage = "--no-ignore-vcs";
    private const string NoRequireGitUsage = "--no-require-git";
    private const string NoIgnoreParentUsage = "--no-ignore-parent";
    private const string DepthUsage = "--max-depth <depth>";
    private const string MinDepthUsage = "--min-depth <depth>";
    private const string ExactDepthUsage = "--exact-depth <depth>";
    private const string PruneUsage = "--prune";
    private const string ExcludeUsage = "--exclude <glob>";
    private const string IgnoreFileUsage = "--ignore-file <path>";
    private const string IgnoreContainUsage = "--ignore-contain <name>";
    private const string ChangedWithinUsage = "--changed-within <date|dur>";
    private const string ChangedBeforeUsage = "--changed-before <date|dur>";

    /// <summary>The usage token of <c>-x</c>/<c>--exec</c>.</summary>
    public const string ExecUsage = "--exec <cmd>...";

    /// <summary>The usage token of <c>--search-path</c>.</summary>
    public const string SearchPathUsage = "--search-path <search-path>";

    /// <summary>The usage token of <c>-X</c>/<c>--exec-batch</c>.</summary>
    public const string ExecBatchUsage = "--exec-batch <cmd>...";

    /// <summary>The usage token of <c>--batch-size</c>.</summary>
    public const string BatchSizeUsage = "--batch-size <size>";

    /// <summary>The usage token of <c>--strip-cwd-prefix</c>.</summary>
    public const string StripCwdPrefixUsage = "--strip-cwd-prefix[=<when>]";

    private const string CaseSensitiveUsage = "--case-sensitive";
    private const string IgnoreCaseUsage = "--ignore-case";
    private const string GlobUsage = "--glob";
    private const string RegexUsage = "--regex";
    private const string FixedStringsUsage = "--fixed-strings";
    private const string ExactUsage = "--exact";
    private const string AndUsage = "--and <pattern>";
    private const string FullPathUsage = "--full-path";
    private const string FormatUsage = "--format <fmt>";
    private const string PathSeparatorUsage = "--path-separator <separator>";
    private const string ThreadsUsage = "--threads <num>";
    private const string HelpUsage = "--help";
    private const string BaseDirectoryUsage = "--base-directory <path>";
    private const string AbsolutePathUsage = "--absolute-path";
    private const string ListDetailsUsage = "--list-details";
    private const string MaxBufferTimeUsage = "--max-buffer-time <MAX_BUFFER_TIME>";
    private const string HyperlinkUsage = "--hyperlink[=<when>]";
    private const string Print0Usage = "--print0";

    /// <summary>The usage token of <c>-q</c>/<c>--quiet</c>.</summary>
    public const string QuietUsage = "--quiet";

    /// <summary>The usage token of <c>--max-results</c>.</summary>
    public const string MaxResultsUsage = "--max-results <count>";

    /// <summary>The usage token of <c>-1</c>.</summary>
    public const string OneResultUsage = "-1";

    /// <summary>The usage tokens of the options that limit what is found: fd runs no command beside one and needs none for <c>--batch-size</c>.</summary>
    public static IReadOnlyList<string> LimitUsages { get; } = [QuietUsage, MaxResultsUsage, OneResultUsage];

    /// <summary>The pairs of arguments fd refuses together, by usage token.</summary>
    public static IReadOnlyList<(string One, string Another)> Conflicts { get; } =
    [
        (ExecUsage, ExecBatchUsage),
        (StripCwdPrefixUsage, FdUsedArguments.PathsToken),
        (SearchPathUsage, FdUsedArguments.PathsToken),
        (SearchPathUsage, StripCwdPrefixUsage),
        (GlobUsage, FixedStringsUsage),
        (DepthUsage, ExactDepthUsage),
        (MinDepthUsage, ExactDepthUsage),
        (PruneUsage, ExactDepthUsage),
        (PruneUsage, SizeValueParser.SizeUsage),
        (GlobUsage, ExactUsage),
        (FixedStringsUsage, ExactUsage),
        (QuietUsage, MaxResultsUsage),
        (ExecUsage, QuietUsage),
        (ExecUsage, MaxResultsUsage),
        (ExecUsage, OneResultUsage),
        (ExecBatchUsage, QuietUsage),
        (ExecBatchUsage, MaxResultsUsage),
        (ExecBatchUsage, OneResultUsage),
        (ListDetailsUsage, AbsolutePathUsage),
        (ListDetailsUsage, Print0Usage),
        (ListDetailsUsage, FormatUsage),
        (ListDetailsUsage, ExecUsage),
        (ListDetailsUsage, ExecBatchUsage),
        (ListDetailsUsage, QuietUsage),
        (ListDetailsUsage, MaxResultsUsage),
        (ListDetailsUsage, OneResultUsage),
    ];

    /// <summary>
    /// What clap lists for an argument that conflicts with a limiting option: for <c>-x</c>, <c>-X</c> or <c>-l</c> all three of them,
    /// the given one first (measured); for any other, itself.
    /// </summary>
    /// <param name="usageToken">The conflicting argument's usage token.</param>
    /// <returns>The usage tokens to list.</returns>
    public static IReadOnlyList<string> ListedBesideALimit(string usageToken) => usageToken switch
    {
        ExecUsage => [ExecUsage, ExecBatchUsage, ListDetailsUsage],
        ExecBatchUsage => [ExecBatchUsage, ExecUsage, ListDetailsUsage],
        ListDetailsUsage => [ListDetailsUsage, ExecUsage, ExecBatchUsage],
        _ => [usageToken],
    };

    /// <summary>The ported options.</summary>
    public static IReadOnlyList<FdOptionSpec> Slice { get; } =
    [
        new("hidden", 'H', FdOptionKind.Flag, "--hidden", (o, _, _) => o with { HiddenGiven = true }),
        new("no-hidden", '\0', FdOptionKind.Flag, "--no-hidden", (o, _, _) => o with { HiddenGiven = false }) { Undoes = "--hidden" },
        new("no-ignore", 'I', FdOptionKind.Flag, "--no-ignore", (o, _, _) => o with { NoIgnoreGiven = true }),
        new("ignore", '\0', FdOptionKind.Flag, "--ignore", (o, _, _) => o with { NoIgnoreGiven = false }) { Undoes = "--no-ignore" },
        new("no-ignore-vcs", '\0', FdOptionKind.Flag, NoIgnoreVcsUsage, (o, _, _) => o with { NoIgnoreVcs = true }),
        new("ignore-vcs", '\0', FdOptionKind.Flag, "--ignore-vcs", (o, _, _) => o with { NoIgnoreVcs = false }) { Undoes = NoIgnoreVcsUsage },
        new("no-require-git", '\0', FdOptionKind.Flag, NoRequireGitUsage, (o, _, _) => o with { NoRequireGit = true }),
        new("require-git", '\0', FdOptionKind.Flag, "--require-git", (o, _, _) => o with { NoRequireGit = false }) { Undoes = NoRequireGitUsage },
        new("no-ignore-parent", '\0', FdOptionKind.Flag, NoIgnoreParentUsage, (o, _, _) => o with { NoIgnoreParent = true }),
        new("ignore-parent", '\0', FdOptionKind.Flag, "--ignore-parent", (o, _, _) => o with { NoIgnoreParent = false }) { Undoes = NoIgnoreParentUsage },
        new("no-global-ignore-file", '\0', FdOptionKind.Flag, "--no-global-ignore-file", (o, _, _) => o with { NoGlobalIgnoreFile = true }) { LeftOutOfUsage = true },
        new("unrestricted", 'u', FdOptionKind.Flag, "--unrestricted", (o, _, _) => o with { Unrestricted = true }),
        new("case-sensitive", 's', FdOptionKind.Flag, CaseSensitiveUsage, (o, _, _) => o with { CaseMode = CaseMode.Sensitive }) { Replaces = IgnoreCaseUsage },
        new("ignore-case", 'i', FdOptionKind.Flag, IgnoreCaseUsage, (o, _, _) => o with { CaseMode = CaseMode.Insensitive }) { Replaces = CaseSensitiveUsage },
        new("glob", 'g', FdOptionKind.Flag, GlobUsage, (o, _, _) => o with { Glob = true }) { Replaces = RegexUsage },
        new("regex", '\0', FdOptionKind.Flag, RegexUsage, (o, _, _) => o with { Glob = false }) { Replaces = GlobUsage },
        new("fixed-strings", 'F', FdOptionKind.Flag, FixedStringsUsage, (o, _, _) => o with { FixedStrings = true }),
        new("exact", '\0', FdOptionKind.Flag, ExactUsage, (o, _, _) => o with { Exact = true }),
        new("and", '\0', FdOptionKind.AppendedValue, AndUsage, (o, v, _) => o with { AndPatterns = o.AndPatterns.Add(v[0]) }) { TakesValueStartingWithDash = true },
        new("full-path", 'p', FdOptionKind.Flag, FullPathUsage, (o, _, _) => o with { FullPath = true }),
        new("follow", 'L', FdOptionKind.Flag, FollowUsage, (o, _, _) => o with { Follow = true }),
        new("no-follow", '\0', FdOptionKind.Flag, "--no-follow", (o, _, _) => o with { Follow = false }) { Undoes = FollowUsage },
        new("absolute-path", 'a', FdOptionKind.Flag, AbsolutePathUsage, (o, _, _) => o with { AbsolutePath = true }),
        new("relative-path", '\0', FdOptionKind.Flag, "--relative-path", (o, _, _) => o with { AbsolutePath = false }) { Undoes = AbsolutePathUsage },
        new("base-directory", 'C', FdOptionKind.SingleValue, BaseDirectoryUsage, (o, v, _) => o with { BaseDirectory = RequirePath(v[0], BaseDirectoryUsage) }),
        new("search-path", '\0', FdOptionKind.AppendedValue, SearchPathUsage, (o, v, _) => o with { SearchPaths = [.. o.SearchPaths, RequirePath(v[0], SearchPathUsage)] }),
        new("print0", '0', FdOptionKind.Flag, Print0Usage, (o, _, _) => o with { NullSeparator = true }),
        new("list-details", 'l', FdOptionKind.Flag, ListDetailsUsage, (o, _, _) => o with { ListDetails = true }),
        new("hyperlink", '\0', FdOptionKind.OptionalAttachedValue, HyperlinkUsage, (o, v, _) => o with { Hyperlink = v.Count == 0 ? FdWhen.Auto : WhenValueParser.Parse(v[0], HyperlinkUsage) }),
        new("show-errors", '\0', FdOptionKind.Flag, "--show-errors", (o, _, _) => o with { ShowErrors = true }),
        new("one-file-system", '\0', FdOptionKind.Flag, "--one-file-system", (o, _, _) => o with { OneFileSystem = true }),
        new("quiet", 'q', FdOptionKind.Flag, QuietUsage, (o, _, _) => o with { Quiet = true }),
        new("max-results", '\0', FdOptionKind.SingleValue, MaxResultsUsage, (o, v, _) => o with { MaxResults = UnsignedValueParser.Parse(v[0], MaxResultsUsage) }) { Replaces = OneResultUsage },
        // -1 has no long name; it is --max-results 1, and the last of the two given wins.
        new("", '1', FdOptionKind.Flag, OneResultUsage, (o, _, _) => o with { MaxResults = 1 }) { Replaces = MaxResultsUsage },
        // Snip prints each result as it finds it, so the time fd would hold results back is checked and not used.
        new("max-buffer-time", '\0', FdOptionKind.SingleValue, MaxBufferTimeUsage, CheckBufferTime) { LeftOutOfUsage = true },
        new("max-depth", 'd', FdOptionKind.SingleValue, DepthUsage, (o, v, _) => o with { MaxDepth = UnsignedValueParser.Parse(v[0], DepthUsage) }),
        new("min-depth", '\0', FdOptionKind.SingleValue, MinDepthUsage, (o, v, _) => o with { MinDepth = UnsignedValueParser.Parse(v[0], MinDepthUsage) }),
        new("exact-depth", '\0', FdOptionKind.SingleValue, ExactDepthUsage, (o, v, _) => o with { ExactDepth = UnsignedValueParser.Parse(v[0], ExactDepthUsage) }),
        new("prune", '\0', FdOptionKind.Flag, PruneUsage, (o, _, _) => o with { Prune = true }),
        new("exclude", 'E', FdOptionKind.AppendedValue, ExcludeUsage, (o, v, _) => o with { Excludes = [.. o.Excludes, v[0]] }),
        new("ignore-file", '\0', FdOptionKind.AppendedValue, IgnoreFileUsage, AddIgnoreFile),
        new("ignore-contain", '\0', FdOptionKind.AppendedValue, IgnoreContainUsage, (o, v, _) => o with { IgnoreContain = [.. o.IgnoreContain, v[0]] }),
        new("type", 't', FdOptionKind.AppendedValue, TypeUsage, (o, v, _) => o with { FileTypes = [.. o.FileTypes, FileTypeValueParser.Parse(v[0])] }),
        new("extension", 'e', FdOptionKind.AppendedValue, "--extension <ext>", (o, v, _) => o with { Extensions = [.. o.Extensions, v[0]] }),
        new("size", 'S', FdOptionKind.AppendedValue, SizeValueParser.SizeUsage, (o, v, _) => o with { Sizes = [.. o.Sizes, SizeValueParser.Parse(v[0])] }) { TakesValueStartingWithDash = true },
        new("exec", 'x', FdOptionKind.Command, ExecUsage, (o, v, _) => o with { ExecCommands = [.. o.ExecCommands, v] }),
        new("exec-batch", 'X', FdOptionKind.Command, ExecBatchUsage, (o, v, _) => o with { ExecBatchCommands = [.. o.ExecBatchCommands, v] }),
        new("batch-size", '\0', FdOptionKind.SingleValue, BatchSizeUsage, (o, v, _) => o with { BatchSize = UnsignedValueParser.Parse(v[0], BatchSizeUsage) }),
        new("threads", 'j', FdOptionKind.SingleValue, ThreadsUsage, (o, v, _) => o with { Threads = UnsignedValueParser.ParseNonZero(v[0], ThreadsUsage) }),
        new("changed-within", '\0', FdOptionKind.SingleValue, ChangedWithinUsage, (o, v, _) => o with { ChangedWithin = [.. o.ChangedWithin, v[0]] }),
        new("changed-before", '\0', FdOptionKind.SingleValue, ChangedBeforeUsage, (o, v, _) => o with { ChangedBefore = [.. o.ChangedBefore, v[0]] }),
        new("owner", UnixOnlyShortName, FdOptionKind.SingleValue, OwnerValueParser.OwnerUsage, (o, v, accounts) => o with { Owner = OwnerValueParser.Parse(v[0], accounts) }),
        new("color", 'c', FdOptionKind.SingleValue, ColorValueParser.ColorUsage, (o, v, _) => o with { Color = ColorValueParser.Parse(v[0]) }),
        new("format", '\0', FdOptionKind.SingleValue, FormatUsage, (o, v, _) => o with { Format = v[0] }) { TakesValueStartingWithDash = true },
        new("path-separator", '\0', FdOptionKind.SingleValue, PathSeparatorUsage, (o, v, _) => o with { PathSeparator = v[0] }),
        new("strip-cwd-prefix", '\0', FdOptionKind.OptionalAttachedValue, StripCwdPrefixUsage, (o, v, _) => o with { StripCwdPrefix = v.Count == 0 ? FdWhen.Always : WhenValueParser.Parse(v[0], StripCwdPrefixUsage) }),
        // -h and --help print different texts, so each is its own entry; the one with no short name stands first, where FindLong finds it.
        new("help", '\0', FdOptionKind.Flag, HelpUsage, (o, _, _) => o with { Information = FdInformation.LongHelp }),
        new("help", 'h', FdOptionKind.Flag, HelpUsage, (o, _, _) => o with { Information = FdInformation.ShortHelp }),
        new("version", 'V', FdOptionKind.Flag, "--version", (o, _, _) => o with { Information = FdInformation.Version }),
    ];

    /// <summary>
    /// Every long name and alias fd 10.5.2 accepts on Linux and macOS, in clap's key map order,
    /// with the usage token of the option it names, or <see langword="null"/> for a hidden option.
    /// </summary>
    public static IReadOnlyList<KeyValuePair<string, string?>> UpstreamLongNames { get; } =
    [
        new("hidden", "--hidden"), new("no-hidden", null), new("no-ignore", "--no-ignore"), new("ignore", null),
        new("no-ignore-vcs", "--no-ignore-vcs"), new("ignore-vcs", null), new("no-require-git", "--no-require-git"),
        new("require-git", null), new("no-ignore-parent", "--no-ignore-parent"), new("ignore-parent", null),
        new("no-global-ignore-file", null), new("unrestricted", "--unrestricted"), new("case-sensitive", CaseSensitiveUsage),
        new("ignore-case", IgnoreCaseUsage), new("glob", GlobUsage), new("regex", RegexUsage),
        new("fixed-strings", FixedStringsUsage), new("literal", FixedStringsUsage), new("exact", ExactUsage),
        new("and", AndUsage), new("absolute-path", AbsolutePathUsage), new("relative-path", null),
        new("list-details", ListDetailsUsage), new("follow", FollowUsage), new("dereference", FollowUsage),
        new("no-follow", null), new("full-path", FullPathUsage), new("print0", Print0Usage),
        new("max-depth", DepthUsage), new("maxdepth", DepthUsage), new("min-depth", MinDepthUsage),
        new("mindepth", MinDepthUsage), new("exact-depth", ExactDepthUsage),
        new("exclude", ExcludeUsage), new("prune", PruneUsage), new("type", TypeUsage),
        new("extension", "--extension <ext>"), new("size", SizeValueParser.SizeUsage),
        new("changed-within", ChangedWithinUsage), new("change-newer-than", ChangedWithinUsage),
        new("newer", ChangedWithinUsage), new("changed-after", ChangedWithinUsage),
        new("changed-before", ChangedBeforeUsage), new("change-older-than", ChangedBeforeUsage),
        new("older", ChangedBeforeUsage), new("owner", OwnerValueParser.OwnerUsage), new("format", FormatUsage),
        new("exec", ExecUsage), new("exec-batch", ExecBatchUsage), new("batch-size", BatchSizeUsage),
        new("ignore-file", IgnoreFileUsage), new("color", ColorValueParser.ColorUsage), new("hyperlink", HyperlinkUsage),
        new("hyper", HyperlinkUsage), new("ignore-contain", IgnoreContainUsage),
        new("threads", ThreadsUsage), new("max-buffer-time", null), new("max-results", MaxResultsUsage),
        new("quiet", QuietUsage), new("has-results", QuietUsage), new("show-errors", "--show-errors"),
        new("base-directory", BaseDirectoryUsage), new("path-separator", PathSeparatorUsage),
        new("search-path", SearchPathUsage), new("strip-cwd-prefix", StripCwdPrefixUsage),
        new("one-file-system", "--one-file-system"), new("mount", "--one-file-system"), new("xdev", "--one-file-system"),
        new("gen-completions", null), new("help", HelpUsage), new("version", "--version"),
    ];

    /// <summary>Every short name fd 10.5.2 accepts on Linux and macOS.</summary>
    public const string UpstreamShortNames = "HIusigFalLp0dEtecSoxXcj1qChV";

    /// <summary>The long name fd builds only on Unix; Windows builds of fd do not know it.</summary>
    public const string UnixOnlyLongName = "owner";

    /// <summary>The short name fd builds only on Unix.</summary>
    public const char UnixOnlyShortName = 'o';

    private static FdOptions CheckBufferTime(FdOptions options, IReadOnlyList<string> values, IAccountLookup accounts)
    {
        _ = UnsignedValueParser.Parse(values[0], MaxBufferTimeUsage);
        return options;
    }

    private static FdOptions AddIgnoreFile(FdOptions options, IReadOnlyList<string> values, IAccountLookup accounts) =>
        options with { IgnoreFiles = [.. options.IgnoreFiles, RequirePath(values[0], IgnoreFileUsage)] };

    // clap takes no empty path, and says so as it does of an option given nothing.
    private static string RequirePath(string path, string usageToken) => path.Length > 0
        ? path
        : throw FdUsageErrors.Plain($"a value is required for '{usageToken}' but none was supplied");

    /// <summary>Finds a ported option by long name or by an alias, a name fd gives the same usage token.</summary>
    /// <param name="name">The long name without <c>--</c>.</param>
    /// <param name="unix">Whether fd was built for Unix; otherwise <c>--owner</c> is not found.</param>
    /// <returns>The option, or <see langword="null"/>.</returns>
    public static FdOptionSpec? FindLong(string name, bool unix)
    {
        string? usage = LongNamesFor(unix).FirstOrDefault(pair => pair.Key == name).Value;
        return Slice.FirstOrDefault(spec => ((spec.Long.Length > 0 && spec.Long == name) || spec.UsageToken == usage) && (unix || spec.Long != UnixOnlyLongName));
    }

    /// <summary>Finds a ported option by short name.</summary>
    /// <param name="name">The short name.</param>
    /// <param name="unix">Whether fd was built for Unix; otherwise <c>-o</c> is not found.</param>
    /// <returns>The option, or <see langword="null"/>.</returns>
    public static FdOptionSpec? FindShort(char name, bool unix) =>
        Slice.FirstOrDefault(spec => spec.Short == name && (unix || name != UnixOnlyShortName));

    /// <summary>The long names fd knows on the platform named.</summary>
    /// <param name="unix">Whether fd was built for Unix.</param>
    /// <returns>The names with their usage tokens, in key map order.</returns>
    public static IEnumerable<KeyValuePair<string, string?>> LongNamesFor(bool unix) =>
        UpstreamLongNames.Where(pair => unix || pair.Key != UnixOnlyLongName);

}
