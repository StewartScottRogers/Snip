namespace Snip.Fzf.Options;

/// <summary>
/// fzf 0.76.0's checks of the signs' display widths, made once every option is read (its <c>validateOptions</c>),
/// so only the last value of each sign counts.
/// </summary>
internal static class FzfSignChecks
{
    /// <summary>Checks the pointer, marker and gutter signs fzf would draw, and gives the options back unchanged.</summary>
    public static FzfOptions Check(FzfOptions options)
    {
        CheckWidthUpTo(options, "pointer", 2);
        CheckWidthUpTo(options, "marker", 2);
        if (HasWidthOtherThanOne(options, "gutter") || HasWidthOtherThanOne(options, "gutter-raw"))
        {
            throw new FzfOptionsException("gutter display width should be 1");
        }

        return options;
    }

    private static void CheckWidthUpTo(FzfOptions options, string sign, int maximumWidth)
    {
        if (SignWidth(options, sign) > maximumWidth)
        {
            throw new FzfOptionsException($"{sign} display width should be up to {maximumWidth}");
        }
    }

    private static bool HasWidthOtherThanOne(FzfOptions options, string sign) => SignWidth(options, sign) is not (null or 1);

    private static int? SignWidth(FzfOptions options, string sign) =>
        options.InteractiveSettings.TryGetValue(sign, out string? value) ? FzfDisplayWidth.Of(FzfValueChecks.FirstLine(value!)) : null;
}
