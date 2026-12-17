using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Writes records in one output format, as Miller's record writers do.</summary>
public interface IRecordWriter
{
    /// <summary>Writes one record, or holds it when the format must see later records first.</summary>
    /// <param name="record">The record.</param>
    /// <param name="output">Where the text goes.</param>
    void WriteRecord(MillerMap record, TextWriter output);

    /// <summary>Writes whatever the format still holds or closes at the end of the record stream.</summary>
    /// <param name="output">Where the text goes.</param>
    void EndOfStream(TextWriter output);
}
