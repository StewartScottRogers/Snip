namespace Snip.Miller.Verbs.Fields;

/// <summary>
/// Changes the text of fields' names, of their values, or of both, for <c>unspace</c> and <c>case</c>. Only a string value
/// changes, and what it changes to is a string even when it looks like a number. A field whose new name another field already
/// has replaces that field's value in its place.
/// </summary>
/// <param name="change">Gives the new text.</param>
/// <param name="part">What to change.</param>
/// <param name="names">The fields to change, or <see langword="null"/> for all of them.</param>
internal sealed class FieldTextTransformer(Func<string, string> change, FieldPart part, IReadOnlySet<string>? names) : IRecordTransformer
{
    /// <inheritdoc/>
    public void TransformRecord(MillerMap record, RecordContext context, IRecordSink sink)
    {
        ArgumentNullException.ThrowIfNull(record);
        ArgumentNullException.ThrowIfNull(sink);
        MillerMap changed = new();
        foreach ((string name, MillerValue value) in record)
        {
            if (names is null || names.Contains(name))
            {
                changed.Put(part == FieldPart.Values ? name : change(name), part == FieldPart.Names ? value : this.ChangeValue(value));
            }
            else
            {
                changed.Put(name, value);
            }
        }

        sink.Emit(changed);
    }

    /// <inheritdoc/>
    public void EndOfStream(RecordContext context, IRecordSink sink)
    {
    }

    private MillerValue ChangeValue(MillerValue value) =>
        value.Kind == MillerValueKind.String ? MillerValue.FromString(change(value.OutputText)) : value;
}
