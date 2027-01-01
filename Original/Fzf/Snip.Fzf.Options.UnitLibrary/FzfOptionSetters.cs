using System.Collections.Frozen;
using System.Collections.Immutable;

namespace Snip.Fzf.Options;

/// <summary>Sets one typed field of <see cref="FzfOptions"/>; each member is one option's effect.</summary>
internal static class FzfOptionSetters
{
    public static FzfOptions Exact(FzfOptions o, bool on) => o with { Exact = on };

    public static FzfOptions Extended(FzfOptions o, bool on) => o with { Extended = on };

    public static FzfOptions Literal(FzfOptions o, bool on) => o with { Literal = on };

    public static FzfOptions Disabled(FzfOptions o, bool on) => o with { Disabled = on };

    public static FzfOptions Read0(FzfOptions o, bool on) => o with { Read0 = on };

    public static FzfOptions Print0(FzfOptions o, bool on) => o with { Print0 = on };

    public static FzfOptions Ansi(FzfOptions o, bool on) => o with { Ansi = on };

    public static FzfOptions Sync(FzfOptions o, bool on) => o with { Sync = on };

    public static FzfOptions PrintQuery(FzfOptions o, bool on) => o with { PrintQuery = on };

    public static FzfOptions Select1(FzfOptions o, bool on) => o with { Select1 = on };

    public static FzfOptions Exit0(FzfOptions o, bool on) => o with { Exit0 = on };

    public static FzfOptions Tac(FzfOptions o, bool on) => o with { Tac = on };

    /// <summary>Sets <c>--version</c>; like fzf, the last of <c>--version</c>, <c>--help</c>, <c>--man</c> and the shell scripts wins.</summary>
    public static FzfOptions ShowVersion(FzfOptions o, bool on) => WithoutShowRequests(o) with { ShowVersion = on };

    /// <summary>Sets <c>--help</c>; the last show request wins.</summary>
    public static FzfOptions ShowHelp(FzfOptions o, bool on) => WithoutShowRequests(o) with { ShowHelp = on };

    /// <summary>Sets <c>--man</c>; the last show request wins.</summary>
    public static FzfOptions ShowManual(FzfOptions o, bool on) => WithoutShowRequests(o) with { ShowManual = on };

    public static FzfOptions CaseMode(FzfOptions o, FzfCaseMode mode) => o with { CaseMode = mode };

    /// <summary>Sets <c>--bash</c>, <c>--zsh</c>, <c>--fish</c> or <c>--nushell</c>; the last show request wins.</summary>
    public static FzfOptions ShellIntegration(FzfOptions o, FzfShellIntegration shell) => WithoutShowRequests(o) with { ShellIntegration = shell };

    public static FzfOptions Ambidouble(FzfOptions o, bool on) => o with { Ambidouble = on };

    public static FzfOptions NoTtyDefault(FzfOptions o, bool on) => o with { TtyDefault = string.Empty };

    public static FzfOptions TtyDefault(FzfOptions o, string? v) => o with { TtyDefault = v! };

    public static FzfOptions Threads(FzfOptions o, string? v) => o with { Threads = FzfValueChecks.ParseThreads(v!) };

    public static FzfOptions Bench(FzfOptions o, string? v) =>
        o with { Bench = FzfDuration.Parse(v!) ?? throw new FzfOptionsException($"invalid duration for --bench: {v}") };

    public static FzfOptions NoSort(FzfOptions o, bool on) => o with { Sort = !on };

    public static FzfOptions NoTail(FzfOptions o, bool on) => o with { Tail = null };

    public static FzfOptions NoMulti(FzfOptions o, bool on) => o with { Multi = null };

    public static FzfOptions NoExpect(FzfOptions o, bool on) =>
        o with { Expect = [], InteractiveOccurrences = o.InteractiveOccurrences.Remove("expect") };

    public static FzfOptions NoHeaderLines(FzfOptions o, bool on) => o with { HeaderLines = 0 };

    /// <summary>Sets <c>--scheme</c> and, as fzf does, resets the tiebreak to the scheme's own; a later <c>--tiebreak</c> still wins.</summary>
    public static FzfOptions Scheme(FzfOptions o, string? v)
    {
        FzfScheme scheme = FzfValueChecks.ParseScheme(v!);
        return o with { Scheme = scheme, Tiebreak = SchemeTiebreak(scheme) };
    }

    /// <summary>Sets <c>--algo</c>; as in fzf, only the lower-case names <c>v1</c> and <c>v2</c> are accepted.</summary>
    public static FzfOptions Algorithm(FzfOptions o, string? v) => o with
    {
        Algorithm = v switch
        {
            "v1" => FzfAlgorithm.V1,
            "v2" => FzfAlgorithm.V2,
            _ => throw new FzfOptionsException("invalid algorithm (expected: v1 or v2)"),
        },
    };

    public static FzfOptions Nth(FzfOptions o, string? v) => o with { Nth = FzfFieldExpressions.ParseRanges(v!) };

    public static FzfOptions WithNth(FzfOptions o, string? v) => o with { WithNth = FzfFieldExpressions.ParseSelection(v!) };

    public static FzfOptions AcceptNth(FzfOptions o, string? v) => o with { AcceptNth = FzfFieldExpressions.ParseSelection(v!) };

    public static FzfOptions Delimiter(FzfOptions o, string? v) => o with { Delimiter = v };

    public static FzfOptions Tiebreak(FzfOptions o, string? v) => o with { Tiebreak = FzfValueChecks.ParseTiebreak(v!) };

    public static FzfOptions SortThreshold(FzfOptions o, string? v) => o with { Sort = true };

    public static FzfOptions Tail(FzfOptions o, string? v) =>
        o with { Tail = FzfValueChecks.ParseBoundedInteger(v!, 1, "number of items to keep required", "number of items to keep must be a positive integer") };

    public static FzfOptions Query(FzfOptions o, string? v) => o with { Query = v };

    public static FzfOptions Filter(FzfOptions o, string? v) => o with { Filter = v };

    /// <summary>Sets <c>--expect</c>; as in fzf, each occurrence adds its keys to those already expected.</summary>
    public static FzfOptions Expect(FzfOptions o, string? v) => Occur(
        o with { Expect = [.. o.Expect.Union(FzfValueChecks.ParseKeyNames(v!), StringComparer.Ordinal)] }, "expect", v);

    public static FzfOptions Multi(FzfOptions o, string? v) => o with { Multi = v is null ? int.MaxValue : FzfValueChecks.ParseInteger(v) };

    public static FzfOptions HeaderLines(FzfOptions o, string? v) =>
        o with { HeaderLines = FzfValueChecks.ParseBoundedInteger(v!, 0, "number of header lines required", "header lines must be a non-negative integer") };

    /// <summary>
    /// Stores an interactive option's value as its last one and, for an option fzf combines across occurrences
    /// (<see cref="FzfOptions.InteractiveOccurrences"/>), also appends it to its occurrences; every stored option
    /// is appended to <see cref="FzfOptions.InteractiveOrder"/>.
    /// </summary>
    public static FzfOptions Store(FzfOptions o, string name, string? value)
    {
        FzfOptions stored = o with
        {
            InteractiveSettings = o.InteractiveSettings.SetItem(name, value),
            InteractiveOrder = o.InteractiveOrder.Add(KeyValuePair.Create(name, value)),
        };
        return RepeatableInteractiveOptions.Contains(name) ? Occur(stored, name, value) : stored;
    }

    /// <summary>The interactive options stored through <see cref="Store"/> whose every occurrence is kept; <c>expect</c> is typed and kept by <see cref="Expect"/>.</summary>
    private static readonly FrozenSet<string> RepeatableInteractiveOptions =
        FrozenSet.Create(StringComparer.Ordinal, "bind", "color", "preview-window", "walker-skip");

    /// <summary>Appends one occurrence of <paramref name="name"/> to <see cref="FzfOptions.InteractiveOccurrences"/>.</summary>
    private static FzfOptions Occur(FzfOptions o, string name, string? value) => o with
    {
        InteractiveOccurrences = o.InteractiveOccurrences.SetItem(
            name, o.InteractiveOccurrences.GetValueOrDefault(name, ImmutableList<string?>.Empty).Add(value)),
    };

    /// <summary>The tiebreak fzf gives each scheme: <c>length</c>, <c>pathname,length</c> for <c>path</c>, and input order for <c>history</c>.</summary>
    private static IReadOnlyList<FzfTiebreak> SchemeTiebreak(FzfScheme scheme) => scheme switch
    {
        FzfScheme.Path => [FzfTiebreak.Pathname, FzfTiebreak.Length],
        FzfScheme.History => [FzfTiebreak.Index],
        _ => [FzfTiebreak.Length],
    };

    private static FzfOptions WithoutShowRequests(FzfOptions o) =>
        o with { ShowVersion = false, ShowHelp = false, ShowManual = false, ShellIntegration = FzfShellIntegration.None };
}
