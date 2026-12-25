using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Join;

/// <summary>A left record, its number in the left file and its header, all it takes to make its context when it comes out unpaired.</summary>
/// <param name="Record">The record.</param>
/// <param name="Number">Its number in the left file, from 1.</param>
/// <param name="HeaderFieldNames">The header it was read under, or <see langword="null"/> for a format without one.</param>
internal readonly record struct LeftRecord(MillerMap Record, long Number, IReadOnlyList<string>? HeaderFieldNames)
{
    /// <summary>
    /// Makes the context mlr 6.24.0 gives an unpaired left record: its number in the left file as both <c>NR</c> and <c>FNR</c>,
    /// the left file's name and header, and 2 as <c>FILENUM</c> however many main files there are.
    /// </summary>
    /// <param name="leftFileName">The left file's name.</param>
    /// <returns>The context.</returns>
    internal RecordContext ContextIn(string leftFileName) =>
        new() { RecordNumber = this.Number, FileRecordNumber = this.Number, FileName = leftFileName, FileNumber = 2, HeaderFieldNames = this.HeaderFieldNames };
}
