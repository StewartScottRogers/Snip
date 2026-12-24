using Snip.Miller.Formats.Abstractions;

namespace Snip.Miller.Formats.TopLevelLists;

/// <summary>
/// A reader of a format whose input may hold a top-level list of records, as JSON's and YAML's may. mlr 6.24.0 reads such a list whole before it
/// gives the first record of it, so it never stops within one.
/// </summary>
public interface IListReadingRecordReader : IRecordReader
{
    /// <summary>Gets a value indicating whether the reader has met a top-level list, set before a record of the list is given.</summary>
    bool HasReadList { get; }
}
