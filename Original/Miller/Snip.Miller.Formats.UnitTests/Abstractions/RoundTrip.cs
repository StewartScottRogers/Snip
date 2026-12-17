using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Reads text with a reader and writes every record with a writer, the way <c>mlr cat</c> does.</summary>
internal static class RoundTrip
{
    /// <summary>Gets the text the writer wrote and the comment lines the reader passed.</summary>
    /// <param name="reader">The reader.</param>
    /// <param name="writer">The writer.</param>
    /// <param name="input">The input text.</param>
    /// <returns>The records' text and the passed comments' text.</returns>
    public static (string Records, string Comments) Run(IRecordReader reader, IRecordWriter writer, string input)
    {
        using StringReader text = new(input);
        using StringWriter output = new();
        using StringWriter comments = new();
        foreach (MillerMap record in reader.ReadRecords(text, comments))
        {
            writer.WriteRecord(record, output);
        }

        writer.EndOfStream(output);
        return (output.ToString(), comments.ToString());
    }
}
