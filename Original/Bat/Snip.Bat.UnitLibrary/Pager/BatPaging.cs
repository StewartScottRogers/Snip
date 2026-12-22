using Snip.Bat.Options;

namespace Snip.Bat.Pager;

/// <summary>What the options say about paging.</summary>
/// <param name="Mode">When bat pages.</param>
/// <param name="PagerOption">The <c>--pager</c> value (<c>BAT_PAGER</c> arrives as one), or <see langword="null"/>.</param>
/// <param name="ChopsLongLines">Whether <c>-S</c> or <c>--wrap=never</c> asks less to cut long lines (<c>-S</c>).</param>
internal sealed record BatPaging(BatPagingMode Mode, string? PagerOption, bool ChopsLongLines)
{
    /// <summary>The paging of the inputs and listings, as <c>App::config</c> decides it with standard output not a
    /// terminal: only <c>--paging=always</c> pages, unless a second <c>-p</c> comes after it.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The paging.</returns>
    public static BatPaging ForInputs(BatOptions options)
    {
        bool turnedOffByPlain = options.PlainCount > 1 && options.PlainGivenAfterPaging;
        BatPagingMode mode = options.Paging == BatWhen.Always && !turnedOffByPlain ? BatPagingMode.Always : BatPagingMode.Never;
        return new BatPaging(mode, options.Pager, options.ChopLongLines || options.Wrap == BatWrapMode.Never);
    }

    /// <summary>The paging of bat's help, which is paged even when piped, unless <c>--paging=never</c> or <c>-P</c> is given.</summary>
    /// <param name="options">The parsed options.</param>
    /// <returns>The paging.</returns>
    public static BatPaging ForHelp(BatOptions options)
    {
        bool never = options.Paging == BatWhen.Never || options.NoPaging;
        return new BatPaging(never ? BatPagingMode.Never : BatPagingMode.QuitIfOneScreen, options.Pager, false);
    }
}
