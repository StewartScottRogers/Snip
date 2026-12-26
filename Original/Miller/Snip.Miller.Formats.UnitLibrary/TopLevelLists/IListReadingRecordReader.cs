using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.TopLevelLists;

/// <summary>
/// A reader of a format whose input may hold a top-level list of records, as JSON's and YAML's may. mlr 6.24.0 reads such a list whole before it
/// gives the first record of it, so it never stops within one. It gives the records of these formats a whole batch at a time and loses the batch in hand at an error.
/// </summary>
public interface IListReadingRecordReader : IRecordReader
{
    /// <summary>Gets a value indicating whether the reader has met a top-level list, set before a record of the list is given.</summary>
    bool HasReadList { get; }

    /// <summary>Gets how many records had been read and not given when the input ended in an error: mlr loses them, but counts them in <c>NR</c> and <c>FNR</c>.</summary>
    int LostRecordCount { get; }
}
