namespace Snip.Miller.Records;

/// <summary>
/// A transformer that can say it has taken all the records it will use, as ungrouped <c>head</c> does, so that the
/// stream may stop reading instead of reading, or generating, input that changes nothing after it.
/// </summary>
public interface IInputLimitingTransformer : IRecordTransformer
{
    /// <summary>Gets a value indicating whether every further record would be dropped without effect.</summary>
    bool IgnoresFurtherRecords { get; }
}
