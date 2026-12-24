using Snip.Miller.Records;

namespace Snip.Miller.Formats.Abstractions;

/// <summary>Reads one input format's records from text, as Miller's record readers do.</summary>
public interface IRecordReader
{
    /// <summary>Reads the records of one input, lazily, in input order.</summary>
    /// <param name="input">The input text. The caller decodes the bytes; a byte order mark it leaves in is data.</param>
    /// <param name="commentOutput">Where comment lines go under <see cref="CommentHandling.Pass"/>, as they are read: after the records given before them.</param>
    /// <returns>The records.</returns>
    /// <exception cref="MillerFormatException">The input breaks the format's rules.</exception>
    IEnumerable<MillerMap> ReadRecords(TextReader input, TextWriter commentOutput);
}
