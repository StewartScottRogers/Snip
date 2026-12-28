using System.Globalization;
using System.Text;

namespace Snip.Fzf.Options;

/// <summary>
/// fzf 0.76.0's checks of the spinner, pointer, marker, gutter and scrollbar signs, made once every option is read
/// (its <c>validateOptions</c>), so only the last value of each sign counts.
/// </summary>
internal static class FzfSignChecks
{
    private static readonly Dictionary<int, string> GoShortEscapes = new()
    {
        ['\a'] = @"\a",
        ['\b'] = @"\b",
        ['\t'] = @"\t",
        ['\n'] = @"\n",
        ['\v'] = @"\v",
        ['\f'] = @"\f",
        ['\r'] = @"\r",
    };

    /// <summary>Checks the signs fzf would draw, in fzf's order, and fails with its message for the first bad one.</summary>
    public static void Check(FzfOptions options)
    {
        CheckSpinner(options);
        CheckWidthUpTo(options, "pointer", 2);
        CheckWidthUpTo(options, "marker", 2);
        if (HasWidthOtherThanOne(options, "gutter") || HasWidthOtherThanOne(options, "gutter-raw"))
        {
            throw new FzfOptionsException("gutter display width should be 1");
        }

        CheckScrollbar(options);
    }

    /// <summary>Each frame of the spinner's first line must take a column; <c>--no-spinner</c> after it drops it.</summary>
    private static void CheckSpinner(FzfOptions options)
    {
        KeyValuePair<string, string?> last = options.InteractiveOrder.LastOrDefault(option => option.Key is "spinner" or "no-spinner");
        if (last.Key != "spinner")
        {
            return;
        }

        string? invisible = FzfDisplayWidth.Graphemes(FzfValueChecks.FirstLine(last.Value!)).FirstOrDefault(frame => FzfDisplayWidth.OfGrapheme(frame) == 0);
        if (invisible is not null)
        {
            throw new FzfOptionsException($"invalid spinner character: {GoQuoteOfZeroWidth(invisible)}");
        }
    }

    /// <summary>
    /// The scrollbar is one or two characters of one column each. <c>--scrollbar</c> without a value,
    /// <c>--no-scrollbar</c> and <c>--style</c> each drop an earlier value.
    /// </summary>
    private static void CheckScrollbar(FzfOptions options)
    {
        Rune[] characters = [.. LastScrollbar(options).EnumerateRunes()];
        if (characters.Length > 2)
        {
            throw new FzfOptionsException("--scrollbar should be given one or two characters");
        }

        if (characters.Any(character => FzfDisplayWidth.Of(character.ToString()) != 1))
        {
            throw new FzfOptionsException("scrollbar display width should be 1");
        }
    }

    /// <summary>The scrollbar value still in effect, or empty when none was given or a later option dropped it.</summary>
    private static string LastScrollbar(FzfOptions options)
    {
        KeyValuePair<string, string?> last = options.InteractiveOrder.LastOrDefault(option => option.Key is "scrollbar" or "no-scrollbar" or "style");
        return last.Key == "scrollbar" ? last.Value ?? string.Empty : string.Empty;
    }

    /// <summary>
    /// Quotes a frame that takes no column as Go's <c>%q</c> does: such a frame holds only marks, which Go
    /// prints as they are, and control, format and separator characters, which it escapes.
    /// </summary>
    private static string GoQuoteOfZeroWidth(string frame) => $"\"{string.Concat(frame.EnumerateRunes().Select(GoEscape))}\"";

    private static string GoEscape(Rune rune)
    {
        if (Rune.GetUnicodeCategory(rune) is UnicodeCategory.NonSpacingMark or UnicodeCategory.EnclosingMark)
        {
            return rune.ToString();
        }

        return GoShortEscapes.TryGetValue(rune.Value, out string? escape) ? escape : GoNumericEscape(rune.Value);
    }

    private static string GoNumericEscape(int value) => value switch
    {
        < ' ' or 0x7F => $@"\x{value:x2}",
        <= 0xFFFF => $@"\u{value:x4}",
        _ => $@"\U{value:x8}",
    };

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
