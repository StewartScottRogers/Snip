using System.Text;
using Snip.Miller.Records;

namespace Snip.Miller;

/// <summary>
/// The text a <c>--prepipe</c> command writes, as UTF-8 with a byte order mark kept as data. Such a command may write for ever, so
/// its records stop once the verbs ignore every further one, at the end of a batch, where mlr's readers look (measured: <c>yes a=1</c>).
/// </summary>
/// <param name="output">What the command writes.</param>
/// <param name="recordsPerBatch">The number of records in a batch.</param>
/// <param name="ignoresFurtherRecords">Tells whether the verbs ignore every further record.</param>
internal sealed class PrepipeText(Stream output, long recordsPerBatch, Func<bool> ignoresFurtherRecords)
    : StreamReader(output, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false), detectEncodingFromByteOrderMarks: false)
{
    /// <summary>Gives the records until a batch ends and no verb wants more.</summary>
    /// <param name="records">The records read from this text.</param>
    /// <returns>The records.</returns>
    public IEnumerable<MillerMap> StopWhenIgnored(IEnumerable<MillerMap> records)
    {
        long count = 0;
        foreach (MillerMap record in records)
        {
            yield return record;
            count++;
            if (count % recordsPerBatch == 0 && ignoresFurtherRecords())
            {
                yield break;
            }
        }
    }
}
