namespace Snip.Jq.Evaluator.Engine;

/// <summary>
/// Finds text in text, for the builtins that look for a string. One long search for a long text that nearly matches everywhere can take
/// minutes, so a run that can be cancelled searches a part at a time and looks at its cancellation between the parts.
/// </summary>
public static class JqTextSearch
{
    /// <summary>The most characters that are compared between two looks at the cancellation, as a product of places and length.</summary>
    private const long LargestPart = 1L << 26;

    /// <summary>Finds the first place of a text at or after a position, comparing UTF-16 code units.</summary>
    /// <param name="text">The text searched.</param>
    /// <param name="wanted">The text to find.</param>
    /// <param name="start">Where to begin.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The place, or -1.</returns>
    public static int IndexOf(string text, string wanted, int start, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(wanted);
        if (!cancellation.CanBeCanceled)
        {
            return text.IndexOf(wanted, start, StringComparison.Ordinal);
        }

        int places = (int)Math.Max(1, LargestPart / Math.Max(1, wanted.Length));
        for (; start <= text.Length - wanted.Length; start += places)
        {
            cancellation.ThrowIfCancellationRequested();
            int length = (int)Math.Min(text.Length - start, places - 1L + wanted.Length);
            int found = text.IndexOf(wanted, start, length, StringComparison.Ordinal);
            if (found >= 0)
            {
                return found;
            }
        }

        return -1;
    }

    /// <summary>Splits a text as jq's <c>split/1</c> and <c>/</c> do: an empty text into nothing, and by an empty separator into its characters.</summary>
    /// <param name="text">The text.</param>
    /// <param name="separator">The separator.</param>
    /// <param name="cancellation">The cancellation of the run.</param>
    /// <returns>The parts, made as they are asked for.</returns>
    public static IEnumerable<string> Split(string text, string separator, CancellationToken cancellation)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(separator);
        if (text.Length == 0)
        {
            return [];
        }

        return separator.Length == 0 ? text.EnumerateRunes().Select(rune => rune.ToString())
            : cancellation.CanBeCanceled ? Parts(text, separator, cancellation)
            : text.Split(separator);
    }

    private static IEnumerable<string> Parts(string text, string separator, CancellationToken cancellation)
    {
        int start = 0;
        for (int found = IndexOf(text, separator, 0, cancellation); found >= 0; found = IndexOf(text, separator, start, cancellation))
        {
            yield return text[start..found];
            start = found + separator.Length;
        }

        yield return text[start..];
    }
}
