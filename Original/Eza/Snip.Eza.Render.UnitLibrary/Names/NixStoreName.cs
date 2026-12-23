using System.Text.RegularExpressions;

namespace Snip.Eza.Render.Names;

/// <summary>Finds the Nix store hashes <c>--short-nix</c> abbreviates in a name or path.</summary>
/// <remarks>
/// Measured on eza 0.23.5 (Linux and Windows): a hash is 32 of the digits and lower-case letters Nix uses (every letter but
/// <c>e</c>, <c>o</c>, <c>t</c> and <c>u</c>) at the start of the text or after a <c>/</c>, with a <c>-</c> after it, whatever
/// the directory. It is printed as its first eight characters and an ellipsis: <c>3n4gpgvp…-hello-1.0</c>. A <c>\</c> starts
/// no name, so a Windows absolute path stays whole.
/// </remarks>
public static class NixStoreName
{
    private const int ShownHashLength = 8;

    // Not a generated one: its code would count against the coverage and complexity gates.
    private static readonly Regex Hash = new("(?<=^|/)[0-9a-df-np-sv-z]{32}(?=-)", RegexOptions.CultureInvariant);

    /// <summary>Abbreviates every hash in the text.</summary>
    /// <param name="text">The name or path.</param>
    /// <returns>The text with each hash abbreviated.</returns>
    public static string Shorten(string text) => string.Concat(Split(text).Select(part => part.Text));

    /// <summary>Splits the text around its hashes, each abbreviated.</summary>
    /// <param name="text">The name or path.</param>
    /// <returns>The parts in order, none of them empty unless the text is.</returns>
    internal static IReadOnlyList<(string Text, bool IsHash)> Split(string text)
    {
        ArgumentNullException.ThrowIfNull(text);
        List<(string Text, bool IsHash)> parts = [];
        int start = 0;
        foreach (Match hash in Hash.Matches(text))
        {
            if (hash.Index > start)
            {
                parts.Add((text[start..hash.Index], false));
            }

            parts.Add((hash.Value[..ShownHashLength] + "…", true));
            start = hash.Index + hash.Length;
        }

        // A hash is never last: a hyphen follows it.
        parts.Add((text[start..], false));
        return parts;
    }
}
