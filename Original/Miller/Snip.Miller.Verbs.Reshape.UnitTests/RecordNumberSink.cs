using Snip.Miller.Records;

namespace Snip.Miller.Verbs.Reshape;

/// <summary>Notes the <c>NR</c> the next verb sees with each emitted record: that of the record's own context, or else of <see cref="Current"/>.</summary>
internal sealed class RecordNumberSink : IRecordSink
{
    private readonly List<long> numbers = [];

    /// <summary>Gets or sets the context the verb is being given.</summary>
    public required RecordContext Current { get; set; }

    /// <summary>Gets the numbers so far, separated by commas.</summary>
    public string Numbers => string.Join(',', this.numbers);

    /// <inheritdoc/>
    public void Emit(MillerMap record) => this.Emit(record, this.Current);

    /// <inheritdoc/>
    public void Emit(MillerMap record, RecordContext context) => this.numbers.Add(context.RecordNumber);
}
