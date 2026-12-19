namespace Snip.Eza.Listing;

/// <summary>
/// The paths eza 0.23.5 lists when no FILE is given, measured from the pinned binary: <c>.</c> when standard input is a
/// terminal; otherwise (or with <c>--stdin</c>) the names read from standard input, split on <c>EZA_STDIN_SEPARATOR</c>
/// (a line feed by default), empty names skipped and nothing else trimmed (<c>a.txt\r</c> stays <c>a.txt\r</c>).
/// </summary>
internal static class EzaStandardInputNames
{
    /// <summary>Returns the paths to list.</summary>
    /// <param name="readsInput">Whether the names come from standard input.</param>
    /// <param name="input">Standard input.</param>
    /// <param name="separator">The separator between names.</param>
    /// <returns>The paths.</returns>
    public static IReadOnlyList<string> Read(bool readsInput, TextReader input, string separator) =>
        readsInput ? input.ReadToEnd().Split(separator, StringSplitOptions.RemoveEmptyEntries) : ["."];
}
