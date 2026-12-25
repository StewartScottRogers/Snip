using System.Text;

namespace Snip.Eza.Listing;

/// <summary>
/// The paths eza 0.23.5 lists when no FILE is given, measured from the pinned binary: <c>.</c> when standard input is a
/// terminal; otherwise (or with <c>--stdin</c>) the names read from standard input, split on <c>EZA_STDIN_SEPARATOR</c>
/// (a line feed by default), empty names skipped and nothing else trimmed (<c>a.txt\r</c> stays <c>a.txt\r</c>).
/// </summary>
internal static class EzaStandardInputNames
{
    /// <summary>What <c>snip list</c> writes for input that is not UTF-8, on which eza itself crashes; the text is Snip's own (ADR-0388).</summary>
    public const string NotUtf8Text = "snip list: the names on standard input are not valid UTF-8, so nothing is listed\n";

    private static readonly UTF8Encoding StrictUtf8 = new(encoderShouldEmitUTF8Identifier: false, throwOnInvalidBytes: true);

    /// <summary>Returns the paths to list.</summary>
    /// <param name="readsInput">Whether the names come from standard input.</param>
    /// <param name="input">Standard input. The bytes under a <see cref="StreamReader"/> are checked; any other text is taken as it is.</param>
    /// <param name="separator">The separator between names.</param>
    /// <returns>The paths, or <see langword="null"/> when standard input is not valid UTF-8.</returns>
    public static IReadOnlyList<string>? Read(bool readsInput, TextReader input, string separator)
    {
        if (!readsInput)
        {
            return ["."];
        }

        try
        {
            string text = input is StreamReader reader ? StrictText(reader.BaseStream) : input.ReadToEnd();
            return text.Split(separator, StringSplitOptions.RemoveEmptyEntries);
        }
        catch (DecoderFallbackException)
        {
            return null;
        }
    }

    private static string StrictText(Stream input)
    {
        using MemoryStream bytes = new();
        input.CopyTo(bytes);
        return StrictUtf8.GetString(bytes.GetBuffer(), 0, (int)bytes.Length);
    }
}
