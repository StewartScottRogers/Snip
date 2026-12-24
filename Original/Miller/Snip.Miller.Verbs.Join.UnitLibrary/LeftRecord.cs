using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>A left record and its number in the left file, all it takes to make its context when it comes out unpaired.</summary>
/// <param name="Record">The record.</param>
/// <param name="Number">Its number in the left file, from 1.</param>
internal readonly record struct LeftRecord(MillerMap Record, long Number)
{
    /// <summary>
    /// Makes the context mlr 6.24.0 gives an unpaired left record: its number in the left file as both <c>NR</c> and <c>FNR</c>,
    /// the left file's name, and 2 as <c>FILENUM</c> however many main files there are.
    /// </summary>
    /// <param name="leftFileName">The left file's name.</param>
    /// <returns>The context.</returns>
    internal RecordContext ContextIn(string leftFileName) =>
        new() { RecordNumber = this.Number, FileRecordNumber = this.Number, FileName = leftFileName, FileNumber = 2 };
}
