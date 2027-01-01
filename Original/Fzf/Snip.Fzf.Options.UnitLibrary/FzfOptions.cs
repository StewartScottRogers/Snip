using System.Collections.Immutable;

namespace Snip.Fzf.Options;

/// <summary>
/// fzf 0.76.0's options after <c>FZF_DEFAULT_OPTS_FILE</c>, <c>FZF_DEFAULT_OPTS</c> and the command
/// line, with fzf's defaults. The options that change what <c>--filter</c> prints are typed; the
/// interactive finder's options are kept as given in <see cref="InteractiveSettings"/>.
/// </summary>
public sealed record FzfOptions
{
    /// <summary>The default options, as fzf has them before any option is read.</summary>
    public static FzfOptions Default { get; } = new();

    /// <summary>The initial query (<c>-q</c>, <c>--query</c>), or <see langword="null"/>.</summary>
    public string? Query { get; init; }

    /// <summary>The filter query (<c>-f</c>, <c>--filter</c>), or <see langword="null"/> when fzf is interactive.</summary>
    public string? Filter { get; init; }

    /// <summary>Whether terms match exactly instead of fuzzily (<c>-e</c>, <c>--exact</c>; <c>+e</c>, <c>--no-exact</c>).</summary>
    public bool Exact { get; init; }

    /// <summary>Whether extended search syntax is on (<c>-x</c>, <c>--extended</c>; <c>+x</c>, <c>--no-extended</c>).</summary>
    public bool Extended { get; init; } = true;

    /// <summary>How letter case is compared.</summary>
    public FzfCaseMode CaseMode { get; init; } = FzfCaseMode.Smart;

    /// <summary>The scoring scheme (<c>--scheme</c>).</summary>
    public FzfScheme Scheme { get; init; } = FzfScheme.Default;

    /// <summary>The fuzzy matching algorithm (<c>--algo</c>).</summary>
    public FzfAlgorithm Algorithm { get; init; } = FzfAlgorithm.V2;

    /// <summary>The fields the search is limited to (<c>-n</c>, <c>--nth</c>); empty means the whole line.</summary>
    public IReadOnlyList<FzfFieldRange> Nth { get; init; } = [];

    /// <summary>How each line is presented (<c>--with-nth</c>), or <see langword="null"/>.</summary>
    public FzfFieldSelection? WithNth { get; init; }

    /// <summary>Which fields are printed (<c>--accept-nth</c>), or <see langword="null"/>.</summary>
    public FzfFieldSelection? AcceptNth { get; init; }

    /// <summary>The field delimiter regular expression (<c>-d</c>, <c>--delimiter</c>), or <see langword="null"/> for AWK-style fields.</summary>
    public string? Delimiter { get; init; }

    /// <summary>Whether matches are sorted by score (<c>+s</c>, <c>--no-sort</c> turn it off).</summary>
    public bool Sort { get; init; } = true;

    /// <summary>The sort criteria after the score (<c>--tiebreak</c>).</summary>
    public IReadOnlyList<FzfTiebreak> Tiebreak { get; init; } = [FzfTiebreak.Length];

    /// <summary>Whether Latin letters are left unnormalised (<c>--literal</c>).</summary>
    public bool Literal { get; init; }

    /// <summary>How many of the last input lines are kept (<c>--tail</c>), or <see langword="null"/> for all.</summary>
    public int? Tail { get; init; }

    /// <summary>Whether search is off (<c>--disabled</c>, <c>--phony</c>; <c>--enabled</c>, <c>--no-phony</c>).</summary>
    public bool Disabled { get; init; }

    /// <summary>Whether input lines end in NUL (<c>--read0</c>).</summary>
    public bool Read0 { get; init; }

    /// <summary>Whether output lines end in NUL (<c>--print0</c>).</summary>
    public bool Print0 { get; init; }

    /// <summary>Whether ANSI colour codes in the input are processed (<c>--ansi</c>).</summary>
    public bool Ansi { get; init; }

    /// <summary>Whether the search is synchronous (<c>--sync</c>).</summary>
    public bool Sync { get; init; }

    /// <summary>Whether the query is printed first (<c>--print-query</c>).</summary>
    public bool PrintQuery { get; init; }

    /// <summary>Whether the only match is selected at once (<c>-1</c>, <c>--select-1</c>).</summary>
    public bool Select1 { get; init; }

    /// <summary>Whether fzf exits at once when nothing matches (<c>-0</c>, <c>--exit-0</c>).</summary>
    public bool Exit0 { get; init; }

    /// <summary>The keys that complete the selection and are printed first (<c>--expect</c>).</summary>
    public IReadOnlyList<string> Expect { get; init; } = [];

    /// <summary>Whether the input order is reversed (<c>--tac</c>).</summary>
    public bool Tac { get; init; }

    /// <summary>The multi-select limit (<c>-m</c>, <c>--multi</c>), or <see langword="null"/> when multi-select is off.</summary>
    public int? Multi { get; init; }

    /// <summary>How many first input lines are a header, not candidates (<c>--header-lines</c>).</summary>
    public int HeaderLines { get; init; }

    /// <summary>The most threads that match at once (<c>--threads</c>), or 0 when it is not given.</summary>
    public int Threads { get; init; }

    /// <summary>How long <c>--filter</c> repeats its search to time it (<c>--bench</c>); zero when it does not. fzf takes a negative one too.</summary>
    public TimeSpan Bench { get; init; }

    /// <summary>
    /// Whether characters of ambiguous East Asian width take two columns (<c>--ambidouble</c>, <c>--no-ambidouble</c>; on by
    /// default when <c>RUNEWIDTH_EASTASIAN</c> is <c>1</c>).
    /// </summary>
    public bool Ambidouble { get; init; }

    /// <summary>The terminal device the finder opens off Windows (<c>--tty-default</c>); empty after <c>--no-tty-default</c>.</summary>
    public string TtyDefault { get; init; } = DefaultTtyDevice;

    /// <summary>fzf's terminal device when none is named.</summary>
    public const string DefaultTtyDevice = "/dev/tty";

    /// <summary>Whether <c>--version</c> was given.</summary>
    public bool ShowVersion { get; init; }

    /// <summary>Whether <c>-h</c> or <c>--help</c> was given.</summary>
    public bool ShowHelp { get; init; }

    /// <summary>Whether <c>--man</c> was given.</summary>
    public bool ShowManual { get; init; }

    /// <summary>The shell integration script asked for, if any.</summary>
    public FzfShellIntegration ShellIntegration { get; init; }

    /// <summary>
    /// The interactive finder's options, by long name without dashes, each with its last value
    /// (<see langword="null"/> for a flag or an optional value left out). They have no effect under <c>--filter</c>.
    /// </summary>
    public ImmutableDictionary<string, string?> InteractiveSettings { get; init; } = ImmutableDictionary<string, string?>.Empty;

    /// <summary>
    /// Every value given to an option fzf combines across occurrences, by long name without dashes, in the
    /// order read (<c>FZF_DEFAULT_OPTS_FILE</c>, then <c>FZF_DEFAULT_OPTS</c>, then the command line), so the
    /// finder's parts can rebuild fzf's final state; <see cref="InteractiveSettings"/> keeps only the last.
    /// </summary>
    /// <remarks>
    /// <para>The options kept here, as fzf 0.76.0's <c>src/options.go</c> applies them:</para>
    /// <list type="bullet">
    /// <item><c>bind</c>: each occurrence adds bindings to the keymap; a later binding for the same key or event wins.</item>
    /// <item><c>color</c>: each occurrence merges onto the theme so far; one without a value (a <see langword="null"/> entry) resets it to the empty theme.</item>
    /// <item><c>preview-window</c>: each occurrence layers onto the layout so far; its <c>default</c> keyword resets it.</item>
    /// <item><c>expect</c>: each occurrence adds keys; <c>--no-expect</c> clears them, and so empties this list.</item>
    /// <item><c>walker-skip</c>: fzf replaces the skipped names with each occurrence, so the last entry is the one in effect;
    /// every entry is kept so the walker reads all its option values in one place.</item>
    /// </list>
    /// <para>Every other option replaces its earlier value and is not kept here.</para>
    /// </remarks>
    public ImmutableDictionary<string, ImmutableList<string?>> InteractiveOccurrences { get; init; } = ImmutableDictionary<string, ImmutableList<string?>>.Empty;

    /// <summary>
    /// Every interactive option kept in <see cref="InteractiveSettings"/>, by long name without dashes with its
    /// value, in the order read (<c>FZF_DEFAULT_OPTS_FILE</c>, then <c>FZF_DEFAULT_OPTS</c>, then the command line).
    /// fzf applies <c>--color</c>, <c>--no-color</c>, <c>+2</c>, <c>--style</c>, the border options and the
    /// <c>--info</c> options one after another, so a later one can undo part of an earlier one; the typed values
    /// (<c>FzfTheme</c>, <c>FzfBorderStyles</c>, <c>FzfInfoStyle</c>) fold over this list to rebuild fzf's state.
    /// </summary>
    public ImmutableList<KeyValuePair<string, string?>> InteractiveOrder { get; init; } = ImmutableList<KeyValuePair<string, string?>>.Empty;
}
