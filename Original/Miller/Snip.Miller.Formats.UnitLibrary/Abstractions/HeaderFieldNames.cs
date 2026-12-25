using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>
/// The names of the last header line of an input, as mlr 6.24.0 hands them on with each record: a repeated name has the suffix it has in the
/// records. A header like the one before it gives the same list again, so an input that repeats its header before each record keeps one list.
/// </summary>
/// <param name="settings">Whether repeated names get a suffix.</param>
internal sealed class HeaderFieldNames(ReaderSettings settings)
{
    private IReadOnlyList<string> line = [];

    /// <summary>Gets the names, or <see langword="null"/> before the first header.</summary>
    public IReadOnlyList<string>? Current { get; private set; }

    /// <summary>Takes a new header.</summary>
    /// <param name="names">The names as the line has them. The list must not change afterwards.</param>
    public void Take(IReadOnlyList<string> names)
    {
        if (this.Current is not null && names.SequenceEqual(this.line, StringComparer.Ordinal))
        {
            return;
        }

        this.line = names;
        this.Current = this.AsInRecords(names);
    }

    private IReadOnlyList<string> AsInRecords(IReadOnlyList<string> names)
    {
        if (names.Distinct(StringComparer.Ordinal).Count() == names.Count)
        {
            return names;
        }

        MillerMap record = new();
        foreach (string name in names)
        {
            settings.PutField(record, name, MillerValue.Empty);
        }

        return [.. record.Names];
    }
}
