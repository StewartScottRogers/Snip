using System.Globalization;

namespace Snip.Gdu.Scanner.Annex;

/// <summary>
/// Reads the size git-annex writes in a file's key, <c>BACKEND[-sSIZE][-mMTIME]...--NAME</c>, which is the last name in the text
/// of the symbolic link standing for the file. A text only is read, never the file it names.
/// </summary>
internal static class AnnexedFileKey
{
    // gdu looks for this text with forward slashes on Windows too.
    private const string ObjectStore = ".git/annex/objects";

    /// <summary>Whether a symbolic link's text leads into a git-annex object store.</summary>
    /// <param name="linkText">The link's text.</param>
    public static bool IsNamedBy(string linkText) => linkText.Contains(ObjectStore, StringComparison.Ordinal);

    /// <summary>Reads the size from the key a symbolic link's text ends in, as gdu's <c>SizeFromKey</c> does.</summary>
    /// <param name="linkText">The link's text.</param>
    /// <param name="windows">Whether a backslash separates names too.</param>
    /// <returns>The size, or 0 when the key has none, or one that is not a number of at most 64 bits.</returns>
    public static long SizeIn(string linkText, bool windows)
    {
        string key = LastNameOf(linkText, windows ? ['/', '\\'] : ['/']);
        int name = key.IndexOf("--", StringComparison.Ordinal);
        string[] backendAndFields = (name < 0 ? key : key[..name]).Split('-');

        // gdu reads the first field starting with an s, and looks no further when it is not a number.
        string? size = backendAndFields.Skip(1).FirstOrDefault(field => field.StartsWith('s'));
        return size is not null && long.TryParse(size.AsSpan(1), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long bytes) ? bytes : 0;
    }

    private static string LastNameOf(string path, char[] separators)
    {
        string trimmed = path.TrimEnd(separators);
        return trimmed[(trimmed.LastIndexOfAny(separators) + 1)..];
    }
}
