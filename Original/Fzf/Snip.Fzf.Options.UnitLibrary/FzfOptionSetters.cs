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

    public static FzfOptions ShowVersion(FzfOptions o, bool on) => o with { ShowVersion = on };

    public static FzfOptions ShowHelp(FzfOptions o, bool on) => o with { ShowHelp = on };

    public static FzfOptions ShowManual(FzfOptions o, bool on) => o with { ShowManual = on };

    public static FzfOptions CaseMode(FzfOptions o, FzfCaseMode mode) => o with { CaseMode = mode };

    public static FzfOptions ShellIntegration(FzfOptions o, FzfShellIntegration shell) => o with { ShellIntegration = shell };

    public static FzfOptions NoSort(FzfOptions o, bool on) => o with { Sort = !on };

    public static FzfOptions NoTail(FzfOptions o, bool on) => o with { Tail = null };

    public static FzfOptions NoMulti(FzfOptions o, bool on) => o with { Multi = null };

    public static FzfOptions NoExpect(FzfOptions o, bool on) => o with { Expect = [] };

    public static FzfOptions NoHeaderLines(FzfOptions o, bool on) => o with { HeaderLines = 0 };

    public static FzfOptions Scheme(FzfOptions o, string? v) => o with { Scheme = FzfValueChecks.ParseScheme(v!) };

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

    public static FzfOptions Expect(FzfOptions o, string? v) => o with { Expect = FzfValueChecks.ParseKeyNames(v!) };

    public static FzfOptions Multi(FzfOptions o, string? v) => o with { Multi = v is null ? int.MaxValue : FzfValueChecks.ParseInteger(v) };

    public static FzfOptions HeaderLines(FzfOptions o, string? v) =>
        o with { HeaderLines = FzfValueChecks.ParseBoundedInteger(v!, 0, "number of header lines required", "header lines must be a non-negative integer") };

    public static FzfOptions Store(FzfOptions o, string name, string? value) =>
        o with { InteractiveSettings = o.InteractiveSettings.SetItem(name, value) };
}
