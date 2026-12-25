using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.FixedWidth;

/// <summary>
/// The columns of fixed-width PPRINT input (<c>--fixed</c>, <c>--fw</c>): where each ends, worked out from the
/// specification and the first line of a block, and kept until an empty line. Miller keeps them from one input file to
/// the next too, so give the readers of all of a run's inputs the same instance.
/// </summary>
/// <param name="specification">The <c>--fixed</c> value: <c>widths:</c> and a comma-separated list, <c>left-align</c>, <c>left-align-multi-word</c> (what <c>--fw</c> means), <c>right-align</c> or <c>right-align-multi-word</c>.</param>
public sealed class FixedWidthColumns(string specification)
{
    private List<long>? boundaries;

    /// <summary>Forgets the columns, so that the next line split sets them anew.</summary>
    internal void Forget() => this.boundaries = null;

    /// <summary>Splits a line into its trimmed columns; a line that ends early has fewer. Boundaries count UTF-8 bytes, as Miller's do.</summary>
    /// <param name="line">The line, not empty.</param>
    /// <returns>The columns.</returns>
    /// <exception cref="MillerFormatException">The specification is not one Miller knows, or a width in it is not a positive number.</exception>
    internal List<string> Split(string line)
    {
        byte[] bytes = MillerTextEncoding.Instance.GetBytes(line);
        this.boundaries ??= FixedWidthSpecification.FindBoundaries(specification, bytes);
        List<string> fields = [];
        int start = 0;
        foreach (long boundary in this.boundaries)
        {
            if (boundary > bytes.Length)
            {
                break;
            }

            fields.Add(Column(bytes.AsSpan(start, (int)boundary - start)));
            start = (int)boundary;
        }

        if (start < bytes.Length)
        {
            fields.Add(Column(bytes.AsSpan(start)));
        }

        return fields;
    }

    private static string Column(ReadOnlySpan<byte> bytes) => MillerTextEncoding.Instance.GetString(bytes).Trim();
}
