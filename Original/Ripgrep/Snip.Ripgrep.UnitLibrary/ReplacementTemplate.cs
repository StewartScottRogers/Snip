using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep;

/// <summary>
/// The <c>-r</c> value, read as the regex crate reads it: <c>$name</c> and <c>${name}</c> are capture groups, <c>$$</c> is a
/// dollar sign, and any other <c>$</c> is itself. Only group 0, the whole match, is ported: the matcher tells no others.
/// </summary>
/// <param name="template">The <c>-r</c> value.</param>
internal sealed class ReplacementTemplate(string template)
{
    private static readonly Regex Reference = new(
        @"\$(?:(?<dollar>\$)|(?<name>[0-9A-Za-z_]+)|\{(?<name>[^}]*)\})", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    /// <summary>Whether <paramref name="template"/> names no group but 0.</summary>
    /// <param name="template">The <c>-r</c> value.</param>
    public static bool IsSupported(string template) =>
        Reference.Matches(template).All(reference => reference.Groups["dollar"].Success || IsWholeMatch(reference.Groups["name"].Value));

    /// <summary>The bytes that replace one match.</summary>
    /// <param name="matched">The match's bytes.</param>
    public byte[] Expand(ReadOnlySpan<byte> matched)
    {
        List<byte> expanded = [];
        int copiedTo = 0;
        foreach (Match reference in Reference.Matches(template))
        {
            expanded.AddRange(Encoding.UTF8.GetBytes(template[copiedTo..reference.Index]));
            expanded.AddRange(reference.Groups["dollar"].Success ? "$"u8 : matched);
            copiedTo = reference.Index + reference.Length;
        }

        expanded.AddRange(Encoding.UTF8.GetBytes(template[copiedTo..]));
        return [.. expanded];
    }

    // The regex crate reads a name that is a number as one, whatever its leading zeros.
    private static bool IsWholeMatch(string name) => name.Length > 0 && name.All(character => character == '0');
}
