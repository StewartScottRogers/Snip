using System.Collections.Frozen;
using S = Snip.Fzf.Options.FzfOptionSetters;

namespace Snip.Fzf.Options;

/// <summary>Every option fzf 0.76.0 takes, long and short, with how it takes its value and what it sets.</summary>
internal static class FzfOptionTable
{
    private const string LabelRequired = "label required";
    private const string LabelPositionRequired = "label position required (positive or negative integer or 'center')";

    private static readonly string[] InteractiveFlags =
    [
        "no-color", "bold", "no-bold", "black", "no-black", "highlight-line", "no-highlight-line", "cycle", "no-cycle", "multi-line", "no-multi-line",
        "raw", "no-raw", "track", "no-track", "keep-right", "no-keep-right", "hscroll", "no-hscroll", "no-scrollbar", "no-input",
        "no-spinner", "no-separator", "filepath-word", "no-filepath-word", "header-first", "no-header-first", "no-height",
        "no-mouse", "no-header", "no-preview", "no-border", "no-info", "no-wrap", "wrap-word", "no-wrap-word", "no-gap", "no-gap-line", "unicode", "no-unicode",
        "reverse", "no-reverse", "inline-info", "no-inline-info", "no-tmux", "no-popup", "no-footer", "no-preview-border",
        "no-list-border", "no-input-border", "no-header-border", "no-footer-border", "no-header-lines-border", "no-padding",
        "no-margin", "no-history", "no-listen", "clear", "no-clear", "no-id-nth",
    ];

    private static readonly (string Name, Func<string?, string?> Check)[] InteractiveOptionalValues =
    [
        ("color", FzfColorChecks.CheckColor), ("popup", FzfLayoutChecks.CheckPopup), ("tmux", FzfLayoutChecks.CheckPopup),
        ("border", FzfValueChecks.CheckOptionalBorder), ("gap-line", value => value), ("scrollbar", value => value),
        ("list-border", FzfValueChecks.CheckListBorder), ("input-border", FzfValueChecks.CheckOptionalBorder),
        ("preview-border", FzfValueChecks.CheckOptionalBorder), ("header-border", FzfValueChecks.CheckOptionalBorder),
        ("header-lines-border", FzfValueChecks.CheckOptionalBorder), ("footer-border", FzfValueChecks.CheckOptionalBorder),
        ("listen", FzfValueChecks.CheckListenAddress), ("listen-unsafe", FzfValueChecks.CheckListenAddress),
    ];

    private static readonly (string Name, string Missing, Func<string, string> Check)[] CheckedInteractiveValues =
    [
        ("margin", "margin required (TRBL / TB,RL / T,RL,B / T,R,B,L)", value => FzfLayoutChecks.CheckMargin(value, "margin")),
        ("padding", "padding required (TRBL / TB,RL / T,RL,B / T,R,B,L)", value => FzfLayoutChecks.CheckMargin(value, "padding")),
        ("marker-multi-line", "marker sign for multi-line entries required", FzfValueChecks.CheckMultiLineMarker),
        ("info", "info style required", FzfValueChecks.CheckInfoStyle),
        ("preview-window", "preview window layout required: [up|down|left|right|next][,SIZE[%]][,border-STYLE][,wrap][,cycle][,hidden][,+SCROLL[OFFSETS][/DENOM]][,~HEADER_LINES][,default]", FzfPreviewWindowChecks.CheckPreviewWindow),
        ("walker", "walker options required [file][,dir][,follow][,hidden]", FzfValueChecks.CheckWalker),
    ];

    private static readonly (string Name, string Missing)[] InteractiveValues =
    [
        ("border-label", LabelRequired),
        ("wrap-sign", "wrap sign required"),
        ("jump-labels", "label characters required"),
        ("gutter", "gutter character required"),
        ("gutter-raw", "gutter character for raw mode required"),
        ("pointer", "pointer sign required"),
        ("marker", "marker sign required"),
        ("ellipsis", "ellipsis string required"),
        ("list-label", LabelRequired),
        ("prompt", "prompt string required"),
        ("info-command", "info command required"),
        ("spinner", "spinner characters required"),
        ("separator", "separator character required"),
        ("ghost", "ghost text required"),
        ("input-label", "input label required"),
        ("preview", "preview command required"),
        ("preview-label", "preview label required"),
        ("preview-wrap-sign", "preview wrap sign required"),
        ("header", "header string required"),
        ("header-label", "header label required"),
        ("footer", "footer string required"),
        ("footer-label", "footer label required"),
        ("with-shell", "shell command and flags required"),
        ("walker-skip", "directory names to ignore required"),
        ("history", "history file path required"),
    ];

    private static readonly (string Name, string Missing)[] LabelPositions =
    [
        ("border-label-pos", LabelPositionRequired),
        ("list-label-pos", LabelPositionRequired),
        ("input-label-pos", "input " + LabelPositionRequired),
        ("preview-label-pos", "preview " + LabelPositionRequired),
        ("header-label-pos", "header " + LabelPositionRequired),
        ("footer-label-pos", "footer " + LabelPositionRequired),
    ];

    private static readonly (string Name, int Minimum, string Missing, string Range)[] BoundedIntegers =
    [
        ("freeze-left", 0, "number of fields required", "number of fields to freeze must be a non-negative integer"),
        ("freeze-right", 0, "number of fields required", "number of fields to freeze must be a non-negative integer"),
        ("scroll-off", 0, "scroll offset required", "scroll offset must be a non-negative integer"),
        ("hscroll-off", 0, "hscroll offset required", "hscroll offset must be a non-negative integer"),
        ("tabstop", 1, "tab stop required", "tab stop must be a positive integer"),
        ("history-size", 1, "history max size required", "history max must be a positive integer"),
    ];

    private static readonly (string On, string? Off, Func<FzfOptions, bool, FzfOptions> Set)[] Switches =
    [
        ("exact", "no-exact", S.Exact), ("extended", "no-extended", S.Extended), ("literal", "no-literal", S.Literal),
        ("disabled", "enabled", S.Disabled), ("phony", "no-phony", S.Disabled), ("read0", "no-read0", S.Read0),
        ("print0", "no-print0", S.Print0), ("ansi", "no-ansi", S.Ansi), ("sync", "no-sync", S.Sync),
        ("print-query", "no-print-query", S.PrintQuery), ("select-1", "no-select-1", S.Select1),
        ("exit-0", "no-exit-0", S.Exit0), ("tac", "no-tac", S.Tac), ("version", null, S.ShowVersion),
        ("help", null, S.ShowHelp), ("man", null, S.ShowManual), ("no-sort", null, S.NoSort),
        ("no-tail", null, S.NoTail), ("no-multi", null, S.NoMulti), ("no-expect", null, S.NoExpect),
        ("no-header-lines", null, S.NoHeaderLines),
        ("ambidouble", "no-ambidouble", S.Ambidouble), ("no-tty-default", null, S.NoTtyDefault),
    ];

    private static readonly (string Name, FzfValueKind Kind, string Missing, Func<FzfOptions, string?, FzfOptions> Apply)[] TypedValues =
    [
        ("scheme", FzfValueKind.Required, "scoring scheme required (default|path|history)", S.Scheme),
        ("algo", FzfValueKind.Required, "algorithm required (v1|v2)", S.Algorithm),
        ("nth", FzfValueKind.Required, "nth expression required", S.Nth),
        ("with-nth", FzfValueKind.Required, "nth expression required", S.WithNth),
        ("accept-nth", FzfValueKind.Required, "nth expression required", S.AcceptNth),
        ("delimiter", FzfValueKind.Required, "delimiter required", S.Delimiter),
        ("tiebreak", FzfValueKind.Required, "sort criterion required", S.Tiebreak),
        ("tail", FzfValueKind.Required, "number of items to keep required", S.Tail),
        ("query", FzfValueKind.Required, "query string required", S.Query),
        ("filter", FzfValueKind.Required, "query string required", S.Filter),
        ("expect", FzfValueKind.Required, "key names required", S.Expect),
        ("header-lines", FzfValueKind.Required, "number of header lines required", S.HeaderLines),
        ("threads", FzfValueKind.Required, FzfValueChecks.ThreadsRequired, S.Threads),
        ("bench", FzfValueKind.Required, "duration required (e.g. 3s, 500ms)", S.Bench),
        ("tty-default", FzfValueKind.Required, "tty device name required", S.TtyDefault),
        ("sort", FzfValueKind.OptionalInteger, string.Empty, S.SortThreshold),
        ("multi", FzfValueKind.OptionalInteger, string.Empty, S.Multi),
    ];

    private static readonly (string Name, string Missing, Func<string, string> Check)[] CheckedValues =
    [
        ("height", "height required: [~][-]HEIGHT[%]", value => FzfLayoutChecks.Check(value, FzfLayoutChecks.ParseHeight)),
        ("min-height", "minimum height required: HEIGHT[+]", value => FzfLayoutChecks.Check(value, FzfLayoutChecks.ParseMinimumHeight)),
        ("layout", "layout required (default / reverse / reverse-list)", value => FzfLayoutChecks.Check(value, FzfLayoutChecks.ParseLayout)),
        ("bind", "bind expression required", FzfBindingChecks.CheckBinding),
        ("id-nth", "nth expression required", FzfValueChecks.CheckRanges),
    ];

    private static readonly (string Name, FzfCaseMode Mode)[] CaseModes =
    [
        ("ignore-case", FzfCaseMode.Ignore), ("no-ignore-case", FzfCaseMode.Respect), ("smart-case", FzfCaseMode.Smart),
    ];

    private static readonly (string Name, FzfShellIntegration Shell)[] Shells =
    [
        ("bash", FzfShellIntegration.Bash), ("zsh", FzfShellIntegration.Zsh), ("fish", FzfShellIntegration.Fish), ("nushell", FzfShellIntegration.Nushell),
    ];

    private static readonly (string Short, string Long)[] ShortForms =
    [
        ("-e", "exact"), ("+e", "no-exact"), ("-x", "extended"), ("+x", "no-extended"), ("-i", "ignore-case"),
        ("+i", "no-ignore-case"), ("+s", "no-sort"), ("-1", "select-1"), ("+1", "no-select-1"), ("-0", "exit-0"),
        ("+0", "no-exit-0"), ("-m", "multi"), ("+m", "no-multi"), ("-q", "query"), ("-f", "filter"), ("-n", "nth"),
        ("-d", "delimiter"), ("-h", "help"), ("+c", "no-color"), ("+2", "no-256"),
    ];

    /// <summary>The long options by name, without the leading <c>--</c>.</summary>
    public static FrozenDictionary<string, FzfOptionSpec> Long { get; } = BuildLong();

    /// <summary>The short options (<c>-e</c>, <c>+x</c>, ...) by their two characters.</summary>
    public static FrozenDictionary<string, FzfOptionSpec> Short { get; } =
        ShortForms.ToFrozenDictionary(form => form.Short, form => Long[form.Long], StringComparer.Ordinal);

    private static FrozenDictionary<string, FzfOptionSpec> BuildLong()
    {
        IEnumerable<KeyValuePair<string, FzfOptionSpec>> entries = Switches.SelectMany(SwitchEntries)
            .Concat(TypedValues.Select(v => Entry(v.Name, new FzfOptionSpec(v.Kind, v.Missing, v.Apply))))
            .Concat(CheckedValues.Select(v => Entry(v.Name, Stored(v.Name, v.Missing, v.Check))))
            .Concat(CaseModes.Select(c => Entry(c.Name, Flag((o, _) => S.CaseMode(o, c.Mode)))))
            .Concat(Shells.Select(s => Entry(s.Name, Flag((o, _) => S.ShellIntegration(o, s.Shell)))))
            .Concat(InteractiveEntries());
        return entries.ToFrozenDictionary(StringComparer.Ordinal);
    }

    private static IEnumerable<KeyValuePair<string, FzfOptionSpec>> InteractiveEntries() =>
        InteractiveFlags.Select(name => Entry(name, Flag((o, _) => S.Store(o, name, null))))
            .Concat(InteractiveValueEntries())
            .Concat(LabelPositions.Select(v => Entry(v.Name, Stored(v.Name, v.Missing, FzfValueChecks.CheckLabelPosition))))
            .Concat(BoundedIntegers.Select(v => Entry(v.Name, Stored(v.Name, v.Missing, value => FzfValueChecks.CheckBoundedInteger(value, v.Minimum, v.Missing, v.Range)))))
            .Concat(SpecialEntries());

    private static IEnumerable<KeyValuePair<string, FzfOptionSpec>> InteractiveValueEntries() =>
        InteractiveOptionalValues.Select(v => Entry(v.Name, new FzfOptionSpec(FzfValueKind.OptionalString, string.Empty, (o, value) => S.Store(o, v.Name, v.Check(value)))))
            .Concat(InteractiveValues.Select(v => Entry(v.Name, Stored(v.Name, v.Missing, value => value))))
            .Concat(CheckedInteractiveValues.Select(v => Entry(v.Name, Stored(v.Name, v.Missing, v.Check))));

    private static IEnumerable<KeyValuePair<string, FzfOptionSpec>> SpecialEntries() =>
    [
        Entry("no-256", Flag((o, _) => S.Store(o, "+2", null))),
        Entry("wrap", new FzfOptionSpec(FzfValueKind.OptionalString, string.Empty, (o, v) => S.Store(o, "wrap", FzfValueChecks.CheckWrapMode(v)))),
        Entry("gap", new FzfOptionSpec(FzfValueKind.OptionalInteger, string.Empty, (o, v) => S.Store(o, "gap", v))),
        Entry("walker-root", new FzfOptionSpec(FzfValueKind.ValueList, "no directory specified", (o, v) => S.Store(o, "walker-root", v))),
        Entry("style", new FzfOptionSpec(FzfValueKind.Required, "preset name required: [default|minimal|full[:BORDER_STYLE]]", (o, v) => StoreStyle(o, v!))),
    ];

    /// <summary>Stores <c>--style</c>; as fzf's <c>minimal</c> preset does, it also sets the gutter to a space.</summary>
    private static FzfOptions StoreStyle(FzfOptions options, string preset)
    {
        FzfOptions styled = S.Store(options, "style", FzfValueChecks.CheckStyle(preset));
        return preset.Equals("minimal", StringComparison.OrdinalIgnoreCase) ? S.Store(styled, "gutter", " ") : styled;
    }

    private static IEnumerable<KeyValuePair<string, FzfOptionSpec>> SwitchEntries((string On, string? Off, Func<FzfOptions, bool, FzfOptions> Set) entry)
    {
        yield return Entry(entry.On, Flag((o, _) => entry.Set(o, true)));
        if (entry.Off is not null)
        {
            yield return Entry(entry.Off, Flag((o, _) => entry.Set(o, false)));
        }
    }

    private static FzfOptionSpec Flag(Func<FzfOptions, string?, FzfOptions> apply) => new(FzfValueKind.Flag, string.Empty, apply);

    private static KeyValuePair<string, FzfOptionSpec> Entry(string name, FzfOptionSpec spec) => new(name, spec);

    private static FzfOptionSpec Stored(string name, string missing, Func<string, string> check) =>
        new(FzfValueKind.Required, missing, (o, v) => S.Store(o, name, check(v!)));
}
