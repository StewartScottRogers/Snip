using Snip.Bat.Options;

namespace Snip.Bat.Pager;

/// <summary>What the options say about paging.</summary>
/// <param name="Mode">When bat pages.</param>
/// <param name="PagerOption">The <c>--pager</c> value (<c>BAT_PAGER</c> arrives as one), or <see langword="null"/>.</param>
/// <param name="ChopsLongLines">Whether <c>-S</c> or <c>--wrap=never</c> asks less to cut long lines (<c>-S</c>).</param>
internal sealed record BatPaging(BatPagingMode Mode, string? PagerOption, bool ChopsLongLines)
{
    /// <summary>The paging of the inputs and listings, as <c>App::config</c> decides it: <c>--paging=always</c> pages unless
    /// a second <c>-p</c> comes after it, and without <c>--paging</c> a terminal is paged unless <c>-pp</c> or <c>-P</c> is given.</summary>
    /// <param name="options">The parsed options.</param>
    /// <param name="terminal">The terminal the run writes to and reads from.</param>
    /// <returns>The paging.</returns>
    public static BatPaging ForInputs(BatOptions options, TerminalState terminal) =>
        new(ModeForInputs(options, terminal), options.Pager, options.ChopLongLines || options.Wrap == BatWrapMode.Never);

    private static BatPagingMode ModeForInputs(BatOptions options, TerminalState terminal) => options.Paging switch
    {
        BatWhen.Always => IsTurnedOffLater(options) ? BatPagingMode.Never : BatPagingMode.Always,
        BatWhen.Never => BatPagingMode.Never,
        _ => PagesByItself(options, terminal) ? BatPagingMode.QuitIfOneScreen : BatPagingMode.Never,
    };

    private static bool IsTurnedOffLater(BatOptions options) => options.PlainCount > 1 && options.PlainGivenAfterPaging;

    private static bool PagesByItself(BatOptions options, TerminalState terminal)
    {
        bool turnedOff = options.PlainCount > 1 || options.NoPaging;
        return terminal.IsOutput && !turnedOff && !(terminal.IsInput && ReadsStandardInput(options));
    }

    // Typed input is not paged, because the pager would want the keys. As in bat, no FILE counts as standard input even under
    // -L, which reads none; only --list-themes is set apart.
    private static bool ReadsStandardInput(BatOptions options) =>
        !options.ListThemes && (options.Files.Count == 0 || options.Files.Contains("-"));

    /// <summary>The paging of bat's help, which is paged even when piped, unless <c>--paging=never</c> or <c>-P</c> is given.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The paging.</returns>
    public static BatPaging ForHelp(BatOptions options)
    {
        bool never = options.Paging == BatWhen.Never || options.NoPaging;
        return new BatPaging(never ? BatPagingMode.Never : BatPagingMode.QuitIfOneScreen, options.Pager, false);
    }
}
