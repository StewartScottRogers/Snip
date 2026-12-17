namespace Snip.Bat.Decorations.Style;

/// <summary>
/// Turns <c>--wrap</c> and <c>-S</c> (<c>--chop-long-lines</c>) into bat's wrapping mode.
/// </summary>
public static class WrappingModeResolver
{
    /// <summary>
    /// Resolves the wrapping mode: <c>-S</c> wins over any <c>--wrap</c>, wherever it stands.
    /// </summary>
    /// <param name="wrap">The <c>--wrap</c> value (<c>auto</c>, <c>never</c>, <c>character</c>, <c>word</c>), already checked by the command line.</param>
    /// <param name="chopLongLines">Whether <c>-S</c> was given.</param>
    /// <returns>The wrapping mode.</returns>
    public static WrappingMode Resolve(string wrap, bool chopLongLines)
    {
        ArgumentNullException.ThrowIfNull(wrap);
        if (chopLongLines)
        {
            return WrappingMode.Never;
        }

        return wrap switch
        {
            "never" => WrappingMode.Never,
            "word" => WrappingMode.Word,
            _ => WrappingMode.Character,
        };
    }
}
