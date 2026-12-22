using System.Text;
using System.Text.RegularExpressions;

namespace Snip.Ripgrep;

/// <summary>
/// The <c>-r</c> value, read as ripgrep reads it: <c>$name</c> and <c>${name}</c> are capture groups, whose names and
/// numbers take as many of <c>[0-9A-Za-z_]</c> as they can, <c>$$</c> is a dollar sign, and any other <c>$</c> is itself.
/// </summary>
/// <param name="template">The <c>-r</c> value.</param>
internal sealed class ReplacementTemplate(string template)
{
    private static readonly Regex Reference = new(
        @"\$(?:(?<dollar>\$)|(?<name>[0-9A-Za-z_]+)|\{(?<name>[0-9A-Za-z_]+)\})", RegexOptions.CultureInvariant | RegexOptions.ExplicitCapture);

    /// <summary>The bytes that replace one match.</summary>
    /// <param name="readGroup">Gives the bytes a group matched, by its name or number; none when there is no such group.</param>
    public byte[] Expand(Func<string, byte[]> readGroup)
    {
        List<byte> expanded = [];
        int copiedTo = 0;
        foreach (Match reference in Reference.Matches(template))
        {
            expanded.AddRange(Encoding.UTF8.GetBytes(template[copiedTo..reference.Index]));
            expanded.AddRange(reference.Groups["dollar"].Success ? [(byte)'$'] : readGroup(reference.Groups["name"].Value));
            copiedTo = reference.Index + reference.Length;
        }

        expanded.AddRange(Encoding.UTF8.GetBytes(template[copiedTo..]));
        return [.. expanded];
    }
}
