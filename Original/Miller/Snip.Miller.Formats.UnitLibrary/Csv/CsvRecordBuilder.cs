using Snip.Miller.Formats.Abstractions;
using Snip.Miller.Records;

namespace Snip.Miller.Formats.Csv;

/// <summary>Pairs a data line's values with the header's names, checking their counts as Miller's CSV and CSV-lite readers do.</summary>
/// <param name="settings">The resolved reader settings, for type inference and repeated names.</param>
/// <param name="allowRagged">Whether the counts may differ (<c>--allow-ragged-csv-input</c>).</param>
/// <param name="fillShortWithEmpty">Whether a ragged line's missing fields get empty values (CSV-lite) rather than being left out (CSV).</param>
/// <param name="positionWord">The word before the position in the mismatch error: <c>row</c> for CSV, <c>line</c> for CSV-lite.</param>
internal sealed class CsvRecordBuilder(ReaderSettings settings, bool allowRagged, bool fillShortWithEmpty, string positionWord)
{
    /// <summary>Gives the names 1, 2, 3... of an implicit header.</summary>
    /// <param name="count">The number of fields.</param>
    /// <returns>The names.</returns>
    public static List<string> PositionalHeader(int count)
    {
        List<string> names = new(count);
        for (int index = 0; index < count; index++)
        {
            names.Add(ReaderSettings.PositionalName(index));
        }

        return names;
    }

    /// <summary>Builds one record; a field past the header's end is named by its position from 1.</summary>
    /// <param name="header">The header's names.</param>
    /// <param name="values">The data line's values.</param>
    /// <param name="fileName">The input's name, for the error.</param>
    /// <param name="position">The row (CSV) or line (CSV-lite) number, for the error.</param>
    /// <returns>The record.</returns>
    /// <exception cref="MillerFormatException">The counts differ and ragged input is not allowed.</exception>
    public MillerMap Build(IReadOnlyList<string> header, List<string> values, string fileName, long position)
    {
        if (header.Count != values.Count && !allowRagged)
        {
            throw new MillerFormatException($"mlr: CSV header/data length mismatch {header.Count} != {values.Count} at filename {fileName} {positionWord} {position}");
        }

        MillerMap record = new();
        for (int index = 0; index < values.Count; index++)
        {
            string name = index < header.Count ? header[index] : ReaderSettings.PositionalName(index);
            settings.PutField(record, name, settings.InferValue(values[index]));
        }

        if (fillShortWithEmpty)
        {
            this.FillMissing(record, header, values.Count);
        }

        return record;
    }

    private void FillMissing(MillerMap record, IReadOnlyList<string> header, int valueCount)
    {
        for (int index = valueCount; index < header.Count; index++)
        {
            settings.PutField(record, header[index], settings.InferValue(string.Empty));
        }
    }
}
